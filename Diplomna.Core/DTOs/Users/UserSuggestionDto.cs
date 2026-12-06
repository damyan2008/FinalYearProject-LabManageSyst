namespace Diplomna.Core.DTOs.Users
{
    /// <summary>
    /// One entry in the username suggestion list shown while typing.
    /// </summary>
    public class UserSuggestionDto
    {
        public string Id { get; set; } = null!;

        public string UserName { get; set; } = null!;

        public string DisplayName { get; set; } = null!;
    }
}
