using Microsoft.AspNetCore.Identity;
using System.Text.RegularExpressions;

namespace LibraryMS.Models
{
    /// <summary>
    /// Custom password validator implementing enhanced password policy requirements:
    /// - Minimum 8 characters
    /// - At least 1 uppercase letter (A–Z)
    /// - At least 1 lowercase letter (a–z)
    /// - At least 1 digit (0–9)
    /// - At least 1 special character (!@#$%^&*)
    /// - No more than 3 consecutive identical characters
    /// - Password must not contain user's email or username as substring (case-insensitive)
    /// </summary>
    public class CustomPasswordValidator : IPasswordValidator<ApplicationUser>
    {
        public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
        {
            var errors = new List<IdentityError>();

            if (string.IsNullOrWhiteSpace(password))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequired",
                    Description = "Password is required."
                });
                return Task.FromResult(IdentityResult.Failed(errors.ToArray()));
            }

            // Rule 1: Minimum 8 characters
            if (password.Length < 8)
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordTooShort",
                    Description = "Password must be at least 8 characters long."
                });
            }

            // Rule 2: At least 1 uppercase letter
            if (!Regex.IsMatch(password, @"[A-Z]"))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresUpper",
                    Description = "Password must contain at least one uppercase letter (A–Z)."
                });
            }

            // Rule 3: At least 1 lowercase letter
            if (!Regex.IsMatch(password, @"[a-z]"))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresLower",
                    Description = "Password must contain at least one lowercase letter (a–z)."
                });
            }

            // Rule 4: At least 1 digit
            if (!Regex.IsMatch(password, @"[0-9]"))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresDigit",
                    Description = "Password must contain at least one digit (0–9)."
                });
            }

            // Rule 5: At least 1 special character
            if (!Regex.IsMatch(password, @"[!@#$%^&*\-_=+\[\]{}|;:'""<>,.?/`~\\]"))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordRequiresNonAlphanumeric",
                    Description = "Password must contain at least one special character (e.g., !@#$%^&*)."
                });
            }

            // Rule 6: No more than 3 consecutive identical characters
            if (HasConsecutiveCharacters(password, 4))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordInvalid",
                    Description = "Password cannot contain more than 3 consecutive identical characters."
                });
            }

            // Rule 7: Password must not contain email as substring (case-insensitive)
            if (user?.Email != null && password.Contains(user.Email, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordInvalid",
                    Description = "Password cannot contain your email address."
                });
            }

            // Rule 8: Password must not contain username as substring (case-insensitive)
            if (user?.UserName != null && password.Contains(user.UserName, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(new IdentityError
                {
                    Code = "PasswordInvalid",
                    Description = "Password cannot contain your username."
                });
            }

            return Task.FromResult(errors.Count > 0 ? IdentityResult.Failed(errors.ToArray()) : IdentityResult.Success);
        }

        /// <summary>
        /// Checks if password has the specified number or more of consecutive identical characters.
        /// </summary>
        /// <param name="password">The password to check.</param>
        /// <param name="maxConsecutive">The maximum allowed consecutive characters (exclusive, so 4 means reject if 4+ identical in a row).</param>
        /// <returns>True if violation found, false otherwise.</returns>
        private bool HasConsecutiveCharacters(string password, int maxConsecutive)
        {
            int count = 1;
            for (int i = 1; i < password.Length; i++)
            {
                if (password[i] == password[i - 1])
                {
                    count++;
                    if (count >= maxConsecutive)
                        return true;
                }
                else
                {
                    count = 1;
                }
            }
            return false;
        }
    }
}
