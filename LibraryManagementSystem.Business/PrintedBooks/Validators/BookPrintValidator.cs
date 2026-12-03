using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class BookPrintValidator
    {
        private const int MaxEditionNameLength = 255;
        private const int MaxIsbnLength = 50;
        private const int MinPageCount = 1;
        private const int MaxPageCount = 50000;
        private const int MaxCoverTypeLength = 100;

        private static readonly Regex MultipleWhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

        /// <summary>
        /// Normalizes an ISBN by trimming whitespace and uppercasing (e.g., ISBN-10 trailing 'x' -> 'X').
        /// </summary>
        public static string? NormalizeIsbn(string? isbn)
        {
            return string.IsNullOrWhiteSpace(isbn) ? null : isbn.Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Normalizes optional single-line text fields by collapsing internal whitespace and returning null when blank.
        /// </summary>
        public static string? NormalizeOptionalText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return MultipleWhitespaceRegex.Replace(value.Trim(), " ");
        }

        /// <summary>
        /// Sanitizes and normalizes printed book edition fields in memory.
        /// </summary>
        public static void Sanitize(BookPrintDTO dto)
        {
            if (dto == null) return;

            dto.Isbn = NormalizeIsbn(dto.Isbn);
            dto.EditionName = NormalizeOptionalText(dto.EditionName);
            dto.CoverType = NormalizeOptionalText(dto.CoverType);
        }

        /// <summary>
        /// Validates a standalone ISBN against OP-07 mandatory presence and DDL length bounds (max 50 chars).
        /// </summary>
        public static Result ValidateIsbn(string? isbn)
        {
            if (string.IsNullOrWhiteSpace(isbn) || isbn.Length > MaxIsbnLength)
            {
                return Result.Failure(
                    $"ISBN is required and must not exceed {MaxIsbnLength} characters.",
                    "ERR_INVALID_ISBN");
            }

            return Result.Success();
        }

        /// <summary>
        /// Validates printed book edition fields against OP-07 business rules and DDL bounds in memory (zero DB calls).
        /// </summary>
        public static Result Validate(BookPrintDTO dto, bool requireWorkId = true)
        {
            if (dto == null)
            {
                return Result.Failure("Book print payload cannot be null.", "ERR_NULL_DTO");
            }

            if (requireWorkId && dto.WorkId <= 0)
            {
                return Result.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (!dto.PublisherId.HasValue || dto.PublisherId.Value <= 0)
            {
                return Result.Failure("A valid publisher must be selected.", "ERR_INVALID_PUBLISHER_ID");
            }

            Result isbnResult = ValidateIsbn(dto.Isbn);
            if (isbnResult.IsFailure)
            {
                return isbnResult;
            }

            if (dto.EditionName != null && dto.EditionName.Length > MaxEditionNameLength)
            {
                return Result.Failure(
                    $"Edition name must not exceed {MaxEditionNameLength} characters.",
                    "ERR_INVALID_EDITION_NAME");
            }

            if (dto.PageCount.HasValue && (dto.PageCount.Value < MinPageCount || dto.PageCount.Value > MaxPageCount))
            {
                return Result.Failure(
                    $"Page count must be between {MinPageCount} and {MaxPageCount}.",
                    "ERR_INVALID_PAGE_COUNT");
            }

            if (dto.CoverType != null && dto.CoverType.Length > MaxCoverTypeLength)
            {
                return Result.Failure(
                    $"Cover type must not exceed {MaxCoverTypeLength} characters.",
                    "ERR_INVALID_COVER_TYPE");
            }

            return Result.Success();
        }
    }
}
