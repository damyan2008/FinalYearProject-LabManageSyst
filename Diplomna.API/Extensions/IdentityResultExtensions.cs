using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Diplomna.API.Extensions
{
    public static class IdentityResultExtensions
    {
        /// <summary>
        /// Copies Identity errors into ModelState, under the field they belong to,
        /// so the frontend can show them next to the right input.
        /// </summary>
        public static void AddToModelState(
            this IdentityResult result,
            ModelStateDictionary modelState,
            string passwordField = "Password")
        {
            foreach (var error in result.Errors)
            {
                modelState.AddModelError(GetField(error.Code, passwordField), error.Description);
            }
        }

        private static string GetField(string code, string passwordField)
            => code switch
            {
                "PasswordMismatch" => "CurrentPassword",
                "DuplicateUserName" or "InvalidUserName" => "UserName",
                "DuplicateEmail" or "InvalidEmail" => "Email",
                _ when code.StartsWith("Password") => passwordField,
                _ => string.Empty
            };
    }
}
