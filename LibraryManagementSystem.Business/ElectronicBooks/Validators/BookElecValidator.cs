using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs.ElectronicBooks;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class BookElecValidator
    {
        private const int MaxIsbnLength = 50;
        private const int MaxAccessUrlLength = 1000;
        private const double MaxFileSizeMb = 10240.0; // 10 GB logical ceiling

        private static readonly HashSet<string> SupportedFileFormats = new(StringComparer.OrdinalIgnoreCase)
        {
            "PDF",
            "EPUB"
        };

        /// <summary>
        /// Normalizes an ISBN by trimming whitespace and uppercasing (e.g., ISBN-10 trailing 'x' -> 'X').
        /// </summary>
        public static string? NormalizeIsbn(string? isbn)
        {
            return string.IsNullOrWhiteSpace(isbn) ? null : isbn.Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Normalizes a file format by trimming whitespace and uppercasing (e.g., " pdf " -> "PDF").
        /// </summary>
        public static string? NormalizeFileFormat(string? fileFormat)
        {
            return string.IsNullOrWhiteSpace(fileFormat) ? null : fileFormat.Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Normalizes an access URL by trimming leading and trailing whitespace.
        /// </summary>
        public static string? NormalizeAccessUrl(string? accessUrl)
        {
            return string.IsNullOrWhiteSpace(accessUrl) ? null : accessUrl.Trim();
        }

        /// <summary>
        /// Sanitizes and normalizes electronic book manifestation fields in memory.
        /// </summary>
        public static void Sanitize(BookElecDTO dto)
        {
            if (dto == null) return;

            dto.Isbn = NormalizeIsbn(dto.Isbn);
            dto.FileFormat = NormalizeFileFormat(dto.FileFormat);
            dto.AccessUrl = NormalizeAccessUrl(dto.AccessUrl);
        }

        /// <summary>
        /// Validates a standalone ISBN against required presence and DDL length bounds (max 50 chars).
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
        /// Validates a standalone access URL against required presence, DDL length bounds (max 1000 chars),
        /// and HTTP/HTTPS absolute URI scheme safety.
        /// </summary>
        public static Result ValidateAccessUrl(string? accessUrl)
        {
            if (string.IsNullOrWhiteSpace(accessUrl) || accessUrl.Length > MaxAccessUrlLength || !IsValidHttpUrl(accessUrl))
            {
                return Result.Failure(
                    $"Access URL is required, must be a valid HTTP/HTTPS URL, and must not exceed {MaxAccessUrlLength} characters.",
                    "ERR_INVALID_ACCESS_URL");
            }

            return Result.Success();
        }

        /// <summary>
        /// Validates electronic book manifestation fields against OP-05 business rules and DDL bounds in memory (zero DB calls).
        /// </summary>
        public static Result Validate(BookElecDTO dto, bool requireWorkId = true)
        {
            if (dto == null)
            {
                return Result.Failure("Electronic book payload cannot be null.", "ERR_NULL_DTO");
            }

            if (requireWorkId && dto.WorkId <= 0)
            {
                return Result.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            Result isbnResult = ValidateIsbn(dto.Isbn);
            if (isbnResult.IsFailure)
            {
                return isbnResult;
            }

            if (string.IsNullOrWhiteSpace(dto.FileFormat) || !SupportedFileFormats.Contains(dto.FileFormat))
            {
                return Result.Failure("File format is required and must be either 'PDF' or 'EPUB'.", "ERR_INVALID_FILE_FORMAT");
            }

            if (!dto.FileSizeMb.HasValue
                || double.IsNaN(dto.FileSizeMb.Value)
                || double.IsInfinity(dto.FileSizeMb.Value)
                || dto.FileSizeMb.Value <= 0
                || dto.FileSizeMb.Value > MaxFileSizeMb)
            {
                return Result.Failure(
                    $"File size must be a finite number strictly greater than 0 MB and must not exceed {MaxFileSizeMb:0} MB.",
                    "ERR_INVALID_FILE_SIZE");
            }

            Result urlResult = ValidateAccessUrl(dto.AccessUrl);
            if (urlResult.IsFailure)
            {
                return urlResult;
            }

            return Result.Success();
        }

        private static bool IsValidHttpUrl(string accessUrl)
        {
            return Uri.TryCreate(accessUrl, UriKind.Absolute, out Uri? uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
