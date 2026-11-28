using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class JournalValidator
    {
        private const int MaxJournalNameLength = 500;
        private const int MaxIssnLength = 50;

        private static readonly Regex IssnRegex = new(@"^\d{4}-\d{3}[\dX]$", RegexOptions.Compiled);

        /// <summary>
        /// Normalizes an ISSN by trimming whitespace and uppercasing (e.g., " 1234-567x " -> "1234-567X").
        /// Converts empty or whitespace-only values to null.
        /// </summary>
        public static string? NormalizeIssn(string? issn)
        {
            return string.IsNullOrWhiteSpace(issn) ? null : issn.Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Sanitizes and normalizes academic journal fields in memory.
        /// </summary>
        public static void Sanitize(JournalDTO dto)
        {
            if (dto == null) return;

            dto.JournalName = dto.JournalName?.Trim() ?? string.Empty;
            dto.Issn = NormalizeIssn(dto.Issn);
        }

        /// <summary>
        /// Validates a standalone ISSN against standard NNNN-NNNC format and DDL length bounds (max 50 chars).
        /// </summary>
        public static Result ValidateIssnFormat(string? issn)
        {
            if (string.IsNullOrWhiteSpace(issn) || issn.Length > MaxIssnLength || !IssnRegex.IsMatch(issn))
            {
                return Result.Failure(
                    "ISSN must follow the standard NNNN-NNNC format (e.g., 1234-567X).",
                    "ERR_INVALID_ISSN");
            }

            return Result.Success();
        }

        /// <summary>
        /// Validates academic journal fields against business rules and DDL bounds in memory (zero DB calls).
        /// </summary>
        public static Result Validate(JournalDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Journal payload cannot be null.", "ERR_NULL_DTO");
            }

            if (string.IsNullOrWhiteSpace(dto.JournalName) || dto.JournalName.Length > MaxJournalNameLength)
            {
                return Result.Failure(
                    $"Journal name is required and must not exceed {MaxJournalNameLength} characters.",
                    "ERR_INVALID_JOURNAL_NAME");
            }

            if (dto.Issn != null)
            {
                Result issnResult = ValidateIssnFormat(dto.Issn);
                if (issnResult.IsFailure)
                {
                    return issnResult;
                }
            }

            return Result.Success();
        }
    }
}
