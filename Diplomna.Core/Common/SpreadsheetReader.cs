using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using ExcelDataReader;

namespace Diplomna.Core.Common
{
    /// <summary>
    /// One non-empty row of a spreadsheet. <see cref="Number"/> is the row number the user sees (1 = first row).
    /// </summary>
    public sealed record SpreadsheetRow(int Number, IReadOnlyList<string> Cells);

    /// <summary>
    /// The rows of the first sheet, plus the names of the other sheets that have something in them
    /// (they are not read, but the user should know that).
    /// </summary>
    public sealed record SpreadsheetContent(List<SpreadsheetRow> Rows, List<string> OtherSheetsWithData);

    /// <summary>
    /// Reads the first sheet of a spreadsheet file as text cells.
    /// CSV/TSV/TXT (separator detected), Excel (.xlsx, .xlsm, .xlsb, .xls) and OpenDocument (.ods).
    /// Empty rows are left out, but the row numbers still match the file.
    /// </summary>
    public static class SpreadsheetReader
    {
        public static readonly IReadOnlyList<string> SupportedExtensions =
            [".csv", ".tsv", ".txt", ".xlsx", ".xlsm", ".xlsb", ".xls", ".ods"];

        // Only the first columns matter (the import uses at most 6).
        private const int MaxColumns = 30;

        // content.xml of an .ods is compressed; don't unpack more than this.
        private const long OdsContentMaxBytes = 50 * 1024 * 1024;

        private const string OdsTableNs = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
        private const string OdsOfficeNs = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
        private const string OdsTextNs = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";

        static SpreadsheetReader()
        {
            // Old .xls files and CSVs in local encodings need the Windows code pages.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public static bool IsSupported(string fileName)
            => SupportedExtensions.Contains(Path.GetExtension(fileName).ToLowerInvariant());

        /// <summary>
        /// Reads at most <paramref name="maxRows"/> non-empty rows (header included).
        /// The stream must be seekable.
        /// </summary>
        public static ServiceResult<SpreadsheetContent> Read(Stream content, string fileName, int maxRows)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            if (!SupportedExtensions.Contains(extension))
            {
                return ServiceResult<SpreadsheetContent>.Invalid(
                    "Use a .csv, .xlsx, .xls or .ods file.", "file");
            }

            try
            {
                var sheets = extension switch
                {
                    ".ods" => ReadOds(content, maxRows),
                    ".csv" or ".tsv" or ".txt" => ReadWithExcelDataReader(
                        ExcelReaderFactory.CreateCsvReader(content, new ExcelReaderConfiguration
                        {
                            FallbackEncoding = Encoding.UTF8,
                            AutodetectSeparators = [',', ';', '\t', '|']
                        }),
                        maxRows),
                    _ => ReadWithExcelDataReader(ExcelReaderFactory.CreateReader(content), maxRows)
                };

                return ServiceResult<SpreadsheetContent>.Success(sheets);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // A broken or mislabeled file (e.g. a .png renamed to .xlsx).
                return ServiceResult<SpreadsheetContent>.Invalid(
                    $"\"{Path.GetFileName(fileName)}\" could not be read as a spreadsheet.", "file");
            }
        }

        private static SpreadsheetContent ReadWithExcelDataReader(IExcelDataReader reader, int maxRows)
        {
            using (reader)
            {
                var rows = new List<SpreadsheetRow>();
                var rowNumber = 0;

                // Only the first sheet is read.
                while (rows.Count < maxRows && reader.Read())
                {
                    rowNumber++;

                    var columnCount = Math.Min(reader.FieldCount, MaxColumns);
                    var cells = new string[columnCount];

                    for (var i = 0; i < columnCount; i++)
                    {
                        cells[i] = CellText(reader.GetValue(i));
                    }

                    AddIfNotEmpty(rows, rowNumber, cells);
                }

                // The other sheets are only checked for content (new workbooks often have empty "Sheet2", "Sheet3").
                var otherSheets = new List<string>();
                var sheetNumber = 1;

                while (reader.NextResult())
                {
                    sheetNumber++;

                    if (SheetHasData(reader))
                    {
                        otherSheets.Add(string.IsNullOrWhiteSpace(reader.Name) ? $"Sheet {sheetNumber}" : reader.Name);
                    }
                }

                return new SpreadsheetContent(rows, otherSheets);
            }
        }

        private static bool SheetHasData(IExcelDataReader reader)
        {
            while (reader.Read())
            {
                for (var i = 0; i < Math.Min(reader.FieldCount, MaxColumns); i++)
                {
                    if (CellText(reader.GetValue(i)).Length > 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static SpreadsheetContent ReadOds(Stream content, int maxRows)
        {
            using var zip = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
            var entry = zip.GetEntry("content.xml") ?? throw new InvalidDataException("content.xml is missing.");

            if (entry.Length > OdsContentMaxBytes)
            {
                throw new InvalidDataException("content.xml is too large.");
            }

            using var stream = entry.Open();
            using var xml = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });

            var rows = new List<SpreadsheetRow>();
            var otherSheets = new List<string>();
            var rowNumber = 0;
            var tablesSeen = 0;

            while (xml.Read())
            {
                if (xml.NodeType != XmlNodeType.Element || xml.NamespaceURI != OdsTableNs)
                {
                    continue;
                }

                if (xml.LocalName == "table")
                {
                    // Only the first sheet is read; the others are only checked for content.
                    if (++tablesSeen > 1)
                    {
                        var name = xml.GetAttribute("name", OdsTableNs);

                        if (!xml.IsEmptyElement && OdsTableHasData(xml))
                        {
                            otherSheets.Add(string.IsNullOrWhiteSpace(name) ? $"Sheet {tablesSeen}" : name);
                        }
                    }

                    continue;
                }

                if (xml.LocalName != "table-row" || tablesSeen != 1 || rows.Count >= maxRows)
                {
                    continue;
                }

                // A run of identical rows is stored once with a repeat count (often thousands of empty rows).
                var repeat = ReadRepeat(xml, "number-rows-repeated");
                var cells = xml.IsEmptyElement ? new List<string>() : ReadOdsCells(xml);

                if (cells.All(string.IsNullOrEmpty))
                {
                    rowNumber += repeat;
                    continue;
                }

                for (var i = 0; i < repeat && rows.Count < maxRows; i++)
                {
                    rowNumber++;
                    rows.Add(new SpreadsheetRow(rowNumber, cells));
                }
            }

            return new SpreadsheetContent(rows, otherSheets);
        }

        private static bool OdsTableHasData(XmlReader table)
        {
            // Disposing the subtree reader leaves the main reader on the table's end tag.
            using var reader = table.ReadSubtree();
            reader.Read();
            reader.Read();

            while (!reader.EOF)
            {
                if (reader.NodeType == XmlNodeType.Element && reader.NamespaceURI == OdsOfficeNs
                    && reader.LocalName == "annotation")
                {
                    reader.Skip();
                    continue;
                }

                if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA && reader.Value.Trim().Length > 0)
                {
                    return true;
                }

                reader.Read();
            }

            return false;
        }

        private static List<string> ReadOdsCells(XmlReader row)
        {
            var cells = new List<string>();

            // Disposing the subtree reader leaves the main reader on the row's end tag.
            using var reader = row.ReadSubtree();
            reader.Read();

            while (cells.Count < MaxColumns && reader.Read())
            {
                if (reader.NodeType != XmlNodeType.Element
                    || reader.NamespaceURI != OdsTableNs
                    || reader.LocalName is not ("table-cell" or "covered-table-cell"))
                {
                    continue;
                }

                var repeat = ReadRepeat(reader, "number-columns-repeated");

                // Numbers, dates and booleans keep their raw value in an attribute; the text is only the formatted look.
                var value = reader.GetAttribute("value", OdsOfficeNs)
                    ?? reader.GetAttribute("date-value", OdsOfficeNs)
                    ?? reader.GetAttribute("boolean-value", OdsOfficeNs);

                var text = reader.IsEmptyElement ? string.Empty : ReadOdsText(reader);
                var cell = (value ?? text).Trim();

                for (var i = 0; i < repeat && cells.Count < MaxColumns; i++)
                {
                    cells.Add(cell);
                }
            }

            return cells;
        }

        private static string ReadOdsText(XmlReader cell)
        {
            var text = new StringBuilder();
            var paragraphs = 0;

            using var reader = cell.ReadSubtree();
            reader.Read();
            reader.Read();

            while (!reader.EOF)
            {
                if (reader.NodeType == XmlNodeType.Element && reader.NamespaceURI == OdsOfficeNs
                    && reader.LocalName == "annotation")
                {
                    // Cell comments are not part of the value.
                    reader.Skip();
                    continue;
                }

                if (reader.NodeType == XmlNodeType.Element && reader.NamespaceURI == OdsTextNs)
                {
                    switch (reader.LocalName)
                    {
                        case "p" when paragraphs++ > 0:
                        case "line-break":
                            text.Append('\n');
                            break;
                        case "s":
                            var spaces = int.TryParse(reader.GetAttribute("c", OdsTextNs), out var c) ? c : 1;
                            text.Append(' ', Math.Clamp(spaces, 1, 100));
                            break;
                        case "tab":
                            text.Append('\t');
                            break;
                    }
                }
                else if (reader.NodeType is XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.CDATA)
                {
                    text.Append(reader.Value);
                }

                reader.Read();
            }

            return text.ToString();
        }

        private static int ReadRepeat(XmlReader reader, string attribute)
            => int.TryParse(reader.GetAttribute(attribute, OdsTableNs), out var repeat) && repeat > 1 ? repeat : 1;

        private static void AddIfNotEmpty(List<SpreadsheetRow> rows, int rowNumber, string[] cells)
        {
            if (cells.Any(c => c.Length > 0))
            {
                rows.Add(new SpreadsheetRow(rowNumber, cells));
            }
        }

        private static string CellText(object? value)
            => (value switch
            {
                null => string.Empty,
                DateTime date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty
            }).Trim();
    }
}
