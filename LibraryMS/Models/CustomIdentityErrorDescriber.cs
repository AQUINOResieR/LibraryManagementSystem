using Microsoft.AspNetCore.Identity;

namespace LibraryMS.Models
{
    /// <summary>
    /// Custom error describer for Identity operations that provides user-friendly error messages
    /// aligned with the enhanced password policy requirements.
    /// </summary>
    public class CustomIdentityErrorDescriber : IdentityErrorDescriber
    {
        /// <summary>
        /// Error message when password is too short.
        /// </summary>
        public override IdentityError PasswordTooShort(int length)
        {
            return new IdentityError
            {
                Code = nameof(PasswordTooShort),
                Description = $"Password must be at least {length} characters long."
            };
        }

        /// <summary>
        /// Error message when password does not contain a non-alphanumeric character.
        /// </summary>
        public override IdentityError PasswordRequiresNonAlphanumeric()
        {
            return new IdentityError
            {
                Code = nameof(PasswordRequiresNonAlphanumeric),
                Description = "Password must contain at least one special character (e.g., !@#$%^&*)."
            };
        }

        /// <summary>
        /// Error message when password does not contain a digit.
        /// </summary>
        public override IdentityError PasswordRequiresDigit()
        {
            return new IdentityError
            {
                Code = nameof(PasswordRequiresDigit),
                Description = "Password must contain at least one digit (0-9)."
            };
        }

        /// <summary>
        /// Error message when password does not contain a lowercase letter.
        /// </summary>
        public override IdentityError PasswordRequiresLower()
        {
            return new IdentityError
            {
                Code = nameof(PasswordRequiresLower),
                Description = "Password must contain at least one lowercase letter (a-z)."
            };
        }

        /// <summary>
        /// Error message when password does not contain an uppercase letter.
        /// </summary>
        public override IdentityError PasswordRequiresUpper()
        {
            return new IdentityError
            {
                Code = nameof(PasswordRequiresUpper),
                Description = "Password must contain at least one uppercase letter (A-Z)."
            };
        }
    }
}
