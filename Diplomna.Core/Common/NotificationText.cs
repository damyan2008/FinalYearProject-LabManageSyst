using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Core.Common
{
    /// <summary>
    /// Shared bits for building notification messages.
    /// </summary>
    internal static class NotificationText
    {
        /// <summary>
        /// Cuts the message so it fits the database column.
        /// </summary>
        public static string Fit(string text)
            => text.Length <= NotificationMessageMaxLength
                ? text
                : text[..(NotificationMessageMaxLength - 1)] + "…";

        /// <summary>
        /// "Pipette ×2, Beaker ×1"
        /// </summary>
        public static string Summary(IEnumerable<(string Name, int Quantity)> lines)
            => string.Join(", ", lines.Select(l => $"{l.Name} ×{l.Quantity}"));
    }
}
