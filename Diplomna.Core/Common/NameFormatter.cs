namespace Diplomna.Core.Common
{
    public static class NameFormatter
    {
        /// <summary>
        /// "First Last" if any name is set, otherwise the username.
        /// </summary>
        public static string DisplayName(string? firstName, string? lastName, string userName)
        {
            var fullName = $"{firstName} {lastName}".Trim();
            return string.IsNullOrWhiteSpace(fullName) ? userName : fullName;
        }
    }
}
