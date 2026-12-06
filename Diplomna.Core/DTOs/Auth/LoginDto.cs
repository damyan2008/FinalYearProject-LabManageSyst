using System.ComponentModel.DataAnnotations;

namespace Diplomna.Core.DTOs.Auth
{
    public class LoginDto
    {
        /// <summary>
        /// The user's email or username.
        /// </summary>
        [Required]
        public string Login { get; set; } = null!;

        [Required]
        public string Password { get; set; } = null!;

        /// <summary>
        /// Keep the cookie after the browser is closed.
        /// </summary>
        public bool RememberMe { get; set; }
    }
}
