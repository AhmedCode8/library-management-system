using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators

{
    internal static class MemberValidator
    {
        /// <summary>
        /// Sanitizes and normalizes standard member input fields.
        /// </summary>
        public static void Sanitize(MemberDTO dto)
        {
            if (dto == null) return;

            // Normalize university ID to uppercase and trim whitespace
            dto.UniversityId = dto.UniversityId?.Trim().ToUpperInvariant() ?? string.Empty;

            // Trim full name
            dto.FullName = dto.FullName?.Trim() ?? string.Empty;

            // Normalize email to lowercase to prevent case-sensitive duplicates
            dto.Email = dto.Email?.Trim().ToLowerInvariant() ?? string.Empty;

            // Convert empty or whitespace-only optional fields to explicit null
            dto.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
            dto.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
        }

        /// <summary>
        /// Validates field length limits, email format, and expiry date constraints in memory.
        /// </summary>
        public static Result ValidateForRegistration(MemberDTO dto, DateTime today)
        {
            // 1. Validate UniversityId (required, max 100 characters)
            if (string.IsNullOrWhiteSpace(dto.UniversityId) || dto.UniversityId.Length > 100)
            {
                return Result.Failure("University ID is required and must not exceed 100 characters.", "ERR_INVALID_UNIV_ID");
            }

            // 2. Validate FullName (required, max 255 characters)
            if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Length > 255)
            {
                return Result.Failure("Full name is required and must not exceed 255 characters.", "ERR_INVALID_NAME");
            }

            // 3. Validate Email (required, max 255 characters, valid format)
            if (string.IsNullOrWhiteSpace(dto.Email) || dto.Email.Length > 255 || !IsValidEmail(dto.Email))
            {
                return Result.Failure("Email address is invalid or exceeds 255 characters.", "ERR_INVALID_EMAIL");
            }

            // 4. Validate PhoneNumber (optional, max 50 characters)
            if (dto.PhoneNumber != null && dto.PhoneNumber.Length > 50)
            {
                return Result.Failure("Phone number must not exceed 50 characters.", "ERR_INVALID_PHONE");
            }

            // 5. Validate Address (optional, max 500 characters)
            if (dto.Address != null && dto.Address.Length > 500)
            {
                return Result.Failure("Address must not exceed 500 characters.", "ERR_INVALID_ADDRESS");
            }

            // 6. Pre-validate membership type ID (must be positive before database lookup)
            if (dto.TypeId <= 0)
            {
                return Result.Failure("A valid membership type must be selected.", "ERR_INVALID_TYPE_ID");
            }

            // 7. Expiry date rule: must be strictly in the future relative to today
            if (dto.ExpiryDate.Date <= today.Date)
            {
                return Result.Failure("Expiry date must be in the future (after today).", "ERR_INVALID_EXPIRY_DATE");
            }

            return Result.Success();
        }

        /// <summary>
        /// Performs a fast in-memory format check on an email address.
        /// </summary>
        private static bool IsValidEmail(string email)
        {
            // Quick structural email format validation
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }
    }
}