using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class ArticleValidator
    {
        private const int MaxVolumeValue = 10000;
        private const int MaxIssueValue = 10000;
        private const int MaxPagesRangeLength = 100;

        private static readonly Regex HyphenWhitespaceRegex = new(@"\s*-\s*", RegexOptions.Compiled);
        private static readonly Regex PagesRangeRegex = new(@"^\d+(-\d+)?$", RegexOptions.Compiled);

        /// <summary>
        /// Normalizes a pages range by trimming, converting Unicode dashes (en-dash, em-dash, minus) to ASCII '-',
        /// collapsing spaces around '-', and converting empty or whitespace-only values to null.
        /// </summary>
        public static string? NormalizePagesRange(string? pagesRange)
        {
            if (string.IsNullOrWhiteSpace(pagesRange))
            {
                return null;
            }

            string normalized = pagesRange
                .Trim()
                .Replace('\u2013', '-') // En-dash
                .Replace('\u2014', '-') // Em-dash
                .Replace('\u2212', '-'); // Minus sign

            return HyphenWhitespaceRegex.Replace(normalized, "-");
        }

        /// <summary>
        /// Sanitizes and normalizes academic article manifestation fields in memory.
        /// </summary>
        public static void Sanitize(ArticleDTO dto)
        {
            if (dto == null) return;

            dto.PagesRange = NormalizePagesRange(dto.PagesRange);
        }

        /// <summary>
        /// Validates academic article manifestation fields against OP-06 business rules and DDL bounds in memory (zero DB calls).
        /// </summary>
        public static Result Validate(ArticleDTO dto, bool requireWorkId = true)
        {
            if (dto == null)
            {
                return Result.Failure("Article payload cannot be null.", "ERR_NULL_DTO");
            }

            if ((requireWorkId && dto.WorkId <= 0) || (!requireWorkId && dto.WorkId < 0))
            {
                return Result.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (dto.JournalId <= 0)
            {
                return Result.Failure("Journal ID must be a positive integer.", "ERR_INVALID_JOURNAL_ID");
            }

            if (dto.Volume.HasValue && (dto.Volume.Value <= 0 || dto.Volume.Value > MaxVolumeValue))
            {
                return Result.Failure(
                    $"Volume must be between 1 and {MaxVolumeValue}.",
                    "ERR_INVALID_VOLUME");
            }

            if (dto.Issue.HasValue && (dto.Issue.Value <= 0 || dto.Issue.Value > MaxIssueValue))
            {
                return Result.Failure(
                    $"Issue must be between 1 and {MaxIssueValue}.",
                    "ERR_INVALID_ISSUE");
            }

            if (dto.PagesRange != null)
            {
                Result pagesResult = ValidatePagesRange(dto.PagesRange);
                if (pagesResult.IsFailure)
                {
                    return pagesResult;
                }
            }

            return Result.Success();
        }

        private static Result ValidatePagesRange(string pagesRange)
        {
            if (string.IsNullOrWhiteSpace(pagesRange)
                || pagesRange.Length > MaxPagesRangeLength
                || !PagesRangeRegex.IsMatch(pagesRange))
            {
                return Result.Failure(
                    $"Pages range must be a positive page number or 'Start-End' range (e.g., 12-45) and must not exceed {MaxPagesRangeLength} characters.",
                    "ERR_INVALID_PAGES_RANGE");
            }

            int dashIndex = pagesRange.IndexOf('-');
            if (dashIndex < 0)
            {
                if (!int.TryParse(pagesRange, NumberStyles.None, CultureInfo.InvariantCulture, out int singlePage)
                    || singlePage <= 0)
                {
                    return Result.Failure("Page number must be a positive integer.", "ERR_INVALID_PAGES_RANGE");
                }

                return Result.Success();
            }

            string startPart = pagesRange[..dashIndex];
            string endPart = pagesRange[(dashIndex + 1)..];

            if (!int.TryParse(startPart, NumberStyles.None, CultureInfo.InvariantCulture, out int startPage)
                || !int.TryParse(endPart, NumberStyles.None, CultureInfo.InvariantCulture, out int endPage)
                || startPage <= 0
                || endPage < startPage)
            {
                return Result.Failure(
                    "Pages range must have a positive start page and an end page greater than or equal to the start page.",
                    "ERR_INVALID_PAGES_RANGE");
            }

            return Result.Success();
        }
    }
}
