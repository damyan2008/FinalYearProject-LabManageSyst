using System.Globalization;
using Diplomna.Core.Common;
using Diplomna.Core.DTOs.ShoppingList;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.Services
{
    /// <summary>
    /// One valid row of an imported spreadsheet, ready to become a to-buy entry.
    /// </summary>
    internal sealed record ImportedRow(
        int Row, string Name, decimal Price, int Quantity, string? Description, string? Brand, Uri? ImageUrl);

    /// <summary>
    /// Turns spreadsheet rows into to-buy entries. The first non-empty row is the header:
    /// Name (required), Price, Description, Brand, ImgURL and an optional Quantity, in any order.
    /// </summary>
    internal static class ToBuyImportRows
    {
        public const string ExpectedColumns = "Name, Price, Description, Brand, ImgURL (and optionally Quantity)";

        private enum Column
        {
            Name,
            Price,
            Description,
            Brand,
            ImageUrl,
            Quantity
        }

        // Header text with everything but letters removed, lower case ("Img URL" -> "imgurl").
        private static readonly Dictionary<string, Column> HeaderNames = new()
        {
            ["name"] = Column.Name,
            ["itemname"] = Column.Name,
            ["item"] = Column.Name,
            ["price"] = Column.Price,
            ["unitprice"] = Column.Price,
            ["priceperpiece"] = Column.Price,
            ["cost"] = Column.Price,
            ["description"] = Column.Description,
            ["desc"] = Column.Description,
            ["brand"] = Column.Brand,
            ["manufacturer"] = Column.Brand,
            ["imgurl"] = Column.ImageUrl,
            ["imageurl"] = Column.ImageUrl,
            ["image"] = Column.ImageUrl,
            ["img"] = Column.ImageUrl,
            ["imagelink"] = Column.ImageUrl,
            ["picture"] = Column.ImageUrl,
            ["quantity"] = Column.Quantity,
            ["qty"] = Column.Quantity,
            ["count"] = Column.Quantity
        };

        /// <summary>
        /// Fails only when the file as a whole is unusable (no Name column, no rows, too many rows).
        /// Bad rows end up in <paramref name="skipped"/>, half-bad ones (a broken image link) in <paramref name="warnings"/>,
        /// and things about the whole file (ignored columns, no Price column) in <paramref name="notices"/>.
        /// </summary>
        public static ServiceResult<List<ImportedRow>> Parse(
            IReadOnlyList<SpreadsheetRow> rows,
            List<ImportRowIssueDto> skipped,
            List<ImportRowIssueDto> warnings,
            List<string> notices)
        {
            if (rows.Count == 0)
            {
                return ServiceResult<List<ImportedRow>>.Invalid("The file is empty.", "file");
            }

            var header = rows[0];
            var columns = MapHeader(header.Cells, notices);

            if (!columns.ContainsKey(Column.Name))
            {
                var found = header.Cells.Where(c => c.Length > 0).Take(8).Select(c => $"\"{Shorten(c)}\"");
                return ServiceResult<List<ImportedRow>>.Invalid(
                    $"No Name column was found. Row {header.Number} is read as the column names and has: " +
                    $"{string.Join(", ", found)}. The first row must be the column names: {ExpectedColumns}.",
                    "file");
            }

            if (!columns.ContainsKey(Column.Price))
            {
                notices.Add("No Price column was found, so every item was added with price 0.");
            }

            var dataRows = rows.Skip(1).ToList();

            if (dataRows.Count == 0)
            {
                return ServiceResult<List<ImportedRow>>.Invalid("The file has column names but no items under them.", "file");
            }

            if (dataRows.Count > SpreadsheetMaxRows)
            {
                return ServiceResult<List<ImportedRow>>.Invalid(
                    $"The file has more than {SpreadsheetMaxRows} items. Split it into smaller files.", "file");
            }

            var parsed = new List<ImportedRow>();

            foreach (var row in dataRows)
            {
                string Cell(Column column)
                    => columns.TryGetValue(column, out var index) && index < row.Cells.Count ? row.Cells[index].Trim() : string.Empty;

                var error = TryParseRow(row.Number, Cell, columns.ContainsKey(Column.Price), warnings, out var item);

                if (error != null)
                {
                    skipped.Add(new ImportRowIssueDto { Row = row.Number, Message = error });
                }
                else
                {
                    parsed.Add(item!);
                }
            }

            return ServiceResult<List<ImportedRow>>.Success(parsed);
        }

        private static string? TryParseRow(
            int rowNumber,
            Func<Column, string> cell,
            bool hasPriceColumn,
            List<ImportRowIssueDto> warnings,
            out ImportedRow? item)
        {
            item = null;

            var name = cell(Column.Name);
            var description = cell(Column.Description);
            var brand = cell(Column.Brand);
            var priceText = cell(Column.Price);
            var quantityText = cell(Column.Quantity);
            var imageText = cell(Column.ImageUrl);

            if (name.Length == 0)
            {
                return "the name is empty.";
            }

            if (name.Length > ItemNameMaxLength)
            {
                return $"the name is longer than {ItemNameMaxLength} characters.";
            }

            if (description.Length > ItemDescriptionMaxLength)
            {
                return $"the description is longer than {ItemDescriptionMaxLength} characters.";
            }

            if (brand.Length > ItemBrandMaxLength)
            {
                return $"the brand is longer than {ItemBrandMaxLength} characters.";
            }

            if (!TryParsePrice(priceText, out var price))
            {
                return $"the price \"{Shorten(priceText)}\" is not a number.";
            }

            if (price < 0 || price > (decimal)ItemPriceMax)
            {
                return string.Create(CultureInfo.InvariantCulture, $"the price must be between 0 and {ItemPriceMax:N0}.");
            }

            // No Quantity column (or an empty cell) means one piece.
            var quantity = 1;

            if (quantityText.Length > 0)
            {
                if (!decimal.TryParse(quantityText, NumberStyles.Float, CultureInfo.InvariantCulture, out var q)
                    || q != decimal.Truncate(q) || q < ItemQuantityMin || q > ItemQuantityMax)
                {
                    return $"the quantity must be a whole number from {ItemQuantityMin} to {ItemQuantityMax}.";
                }

                quantity = (int)q;
            }

            Uri? imageUrl = null;

            if (imageText.Length > 0)
            {
                if (imageText.Length <= ItemImageUrlMaxLength
                    && Uri.TryCreate(imageText, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    imageUrl = uri;
                }
                else
                {
                    // Not worth losing the whole row over: add it without a picture.
                    warnings.Add(new ImportRowIssueDto
                    {
                        Row = rowNumber,
                        Message = "added without an image: the image link must start with http:// or https://."
                    });
                }
            }

            // Only now that the row is accepted (a skipped row gets its one reason, not extra warnings).
            if (priceText.Length == 0 && hasPriceColumn)
            {
                warnings.Add(new ImportRowIssueDto { Row = rowNumber, Message = "added with price 0: the price is empty." });
            }

            item = new ImportedRow(
                rowNumber,
                name,
                decimal.Round(price, 2),
                quantity,
                description.Length > 0 ? description : null,
                brand.Length > 0 ? brand : null,
                imageUrl);

            return null;
        }

        /// <summary>
        /// Accepts "12.50", "12,50", "1,250.00", "1.250,00", "$12.50", "12.50 лв." and an empty cell (= 0).
        /// A single comma is read as the decimal separator.
        /// </summary>
        private static bool TryParsePrice(string text, out decimal price)
        {
            // Plain numbers, including what Excel cells turn into ("12.5", "1E-05").
            if (decimal.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out price))
            {
                return true;
            }

            // Drop currency signs, letters and spaces; keep digits, separators and the minus sign.
            var clean = new string(text.Where(c => char.IsDigit(c) || c is '.' or ',' or '-').ToArray()).Trim('.', ',');

            if (clean.Length == 0)
            {
                // Empty cell = no price yet. A cell with only text ("free", "TBD") is an error.
                return text.Trim().Length == 0;
            }

            var lastDot = clean.LastIndexOf('.');
            var lastComma = clean.LastIndexOf(',');

            if (lastDot >= 0 && lastComma >= 0)
            {
                // Whichever comes last is the decimal separator; the other one groups thousands.
                var thousands = lastDot > lastComma ? "," : ".";
                clean = clean.Replace(thousands, string.Empty).Replace(',', '.');
            }
            else if (lastComma >= 0)
            {
                clean = clean.Count(c => c == ',') == 1 ? clean.Replace(',', '.') : clean.Replace(",", string.Empty);
            }

            return decimal.TryParse(
                clean,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                CultureInfo.InvariantCulture,
                out price);
        }

        private static Dictionary<Column, int> MapHeader(IReadOnlyList<string> header, List<string> notices)
        {
            var columns = new Dictionary<Column, int>();
            var ignored = new List<string>();

            for (var i = 0; i < header.Count; i++)
            {
                if (header[i].Length == 0)
                {
                    continue;
                }

                var key = new string(header[i].Where(char.IsLetter).ToArray()).ToLowerInvariant();

                if (!HeaderNames.TryGetValue(key, out var column))
                {
                    ignored.Add($"\"{Shorten(header[i])}\" ({ColumnLetter(i)})");
                }
                else if (columns.TryGetValue(column, out var first))
                {
                    // The first matching column wins.
                    notices.Add($"Column {ColumnLetter(i)} (\"{Shorten(header[i])}\") is a second {DisplayName(column)} column " +
                        $"and was ignored; column {ColumnLetter(first)} was used.");
                }
                else
                {
                    columns[column] = i;
                }
            }

            if (ignored.Count > 0)
            {
                var word = ignored.Count == 1 ? "column was" : "columns were";
                notices.Add($"{ignored.Count} {word} not recognized and ignored: {string.Join(", ", ignored)}. " +
                    $"Known columns: {ExpectedColumns}.");
            }

            return columns;
        }

        private static string DisplayName(Column column)
            => column == Column.ImageUrl ? "ImgURL" : column.ToString();

        /// <summary>
        /// 0 -> "A", 25 -> "Z", 26 -> "AA", like the column letters in Excel.
        /// </summary>
        private static string ColumnLetter(int index)
        {
            var letters = string.Empty;

            for (index++; index > 0; index = (index - 1) / 26)
            {
                letters = (char)('A' + ((index - 1) % 26)) + letters;
            }

            return letters;
        }

        private static string Shorten(string text)
            => text.Length <= 30 ? text : text[..30] + "...";
    }
}
