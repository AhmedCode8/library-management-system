using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs.Cataloging;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class WorkAuthorValidator
    {
        private const int MaxRoleLength = 100;

        private static readonly Regex MultipleWhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

        /// <summary>
        /// Trims surrounding whitespace and collapses consecutive internal whitespace characters into a single space.
        /// </summary>
        public static string NormalizeRole(string? role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                return string.Empty;
            }

            return MultipleWhitespaceRegex.Replace(role.Trim(), " ");
        }

        /// <summary>
        /// Sanitizes and deep-normalizes the work-author role in memory to prevent SQL PK bypass via extra spaces.
        /// </summary>
        public static void Sanitize(WorkAuthorDTO dto)
        {
            if (dto == null) return;

            dto.Role = NormalizeRole(dto.Role);
        }

        /// <summary>
        /// Validates a standalone contributor role against DDL bounds (required, max 100 chars).
        /// </summary>
        public static Result ValidateRole(string? role)
        {
            if (string.IsNullOrWhiteSpace(role) || role.Length > MaxRoleLength)
            {
                return Result.Failure($"Contributor role is required and must not exceed {MaxRoleLength} characters.", "ERR_INVALID_ROLE");
            }

            return Result.Success();
        }

        /// <summary>
        /// Validates work-author assignment IDs and role bounds in memory (zero DB calls).
        /// </summary>
        public static Result Validate(WorkAuthorDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Work-author assignment payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.WorkId <= 0)
            {
                return Result.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (dto.AuthorId <= 0)
            {
                return Result.Failure("Author ID must be a positive integer.", "ERR_INVALID_AUTHOR_ID");
            }

            return ValidateRole(dto.Role);
        }
    }
}
