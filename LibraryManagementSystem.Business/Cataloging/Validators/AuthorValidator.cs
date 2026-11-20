using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs.Cataloging;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class AuthorValidator
    {
        private const int MaxFullNameLength = 255;
        private const int MaxNationalityLength = 100;

        private static readonly Regex MultipleWhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

        /// <summary>
        /// Sanitizes and normalizes author input fields in memory.
        /// </summary>
        public static void Sanitize(AuthorDTO dto)
        {
            if (dto == null) return;

            dto.FullName = NormalizeSingleLineText(dto.FullName);
            dto.Nationality = string.IsNullOrWhiteSpace(dto.Nationality)
                ? null
                : NormalizeSingleLineText(dto.Nationality);
            dto.Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim();
        }

        /// <summary>
        /// Validates author field requirements and DDL length limits in memory (zero DB calls).
        /// </summary>
        public static Result Validate(AuthorDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Author payload cannot be null.", "ERR_NULL_DTO");
            }

            if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Length > MaxFullNameLength)
            {
                return Result.Failure($"Author full name is required and must not exceed {MaxFullNameLength} characters.", "ERR_INVALID_AUTHOR_NAME");
            }

            if (dto.Nationality != null && dto.Nationality.Length > MaxNationalityLength)
            {
                return Result.Failure($"Nationality must not exceed {MaxNationalityLength} characters.", "ERR_INVALID_NATIONALITY");
            }

            return Result.Success();
        }

        private static string NormalizeSingleLineText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return MultipleWhitespaceRegex.Replace(value.Trim(), " ");
        }
    }
}
