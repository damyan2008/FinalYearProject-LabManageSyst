namespace Diplomna.Core.DTOs.ShoppingList
{
    /// <summary>
    /// Outcome of dropping a spreadsheet onto a sector: what was added to the to-buy list and what was not.
    /// </summary>
    public class ImportResultDto
    {
        public int AddedCount { get; set; }

        public string SectorName { get; set; } = null!;

        /// <summary>
        /// Things about the file as a whole: ignored columns, no Price column, other sheets that were not read.
        /// </summary>
        public List<string> Notices { get; set; } = new List<string>();

        /// <summary>
        /// Rows that were not added (no name, bad price, ...).
        /// </summary>
        public List<ImportRowIssueDto> SkippedRows { get; set; } = new List<ImportRowIssueDto>();

        /// <summary>
        /// Rows that were added, but not completely (usually: the image could not be downloaded).
        /// </summary>
        public List<ImportRowIssueDto> Warnings { get; set; } = new List<ImportRowIssueDto>();
    }

    public class ImportRowIssueDto
    {
        /// <summary>
        /// The row number the spreadsheet program shows (1 = the first row).
        /// </summary>
        public int Row { get; set; }

        public string Message { get; set; } = null!;
    }
}
