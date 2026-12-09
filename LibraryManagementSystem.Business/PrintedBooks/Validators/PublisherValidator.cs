using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class PublisherValidator
    {
        private const int MaxPublisherNameLength = 255;
        private const int MinEstablishmentYear = 1400;
        private const int MaxCountryLength = 100;
        private const int MaxWebsiteLength = 500;
        private const int MaxContactEmailLength = 255;

        private static readonly Regex MultipleWhitespaceRegex = new(@"\s+", RegexOptions.Compiled);
        private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        /// <summary>
        /// Sanitizes and normalizes publisher input fields in memory.
        /// </summary>
        public static void Sanitize(PublisherDTO dto)
        {
            if (dto == null) return;

            dto.PublisherName = NormalizeSingleLineText(dto.PublisherName);
            dto.Country = string.IsNullOrWhiteSpace(dto.Country)
                ? null
                : NormalizeSingleLineText(dto.Country);
            dto.Address = string.IsNullOrWhiteSpace(dto.Address)
                ? null
                : dto.Address.Trim();
            dto.Website = string.IsNullOrWhiteSpace(dto.Website)
                ? null
                : dto.Website.Trim();
            dto.ContactEmail = string.IsNullOrWhiteSpace(dto.ContactEmail)
                ? null
                : dto.ContactEmail.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Validates publisher field requirements, formats, and DDL length limits in memory (zero DB calls).
        /// </summary>
        public static Result Validate(PublisherDTO dto, int currentYear)
        {
            if (dto == null)
            {
                return Result.Failure("Publisher payload cannot be null.", "ERR_NULL_DTO");
            }

            if (string.IsNullOrWhiteSpace(dto.PublisherName) || dto.PublisherName.Length > MaxPublisherNameLength)
            {
                return Result.Failure(
                    $"Publisher name is required and must not exceed {MaxPublisherNameLength} characters.",
                    "ERR_INVALID_PUBLISHER_NAME");
            }

            if (dto.EstablishmentYear.HasValue
                && (dto.EstablishmentYear.Value < MinEstablishmentYear || dto.EstablishmentYear.Value > currentYear))
            {
                return Result.Failure(
                    $"Establishment year must be between {MinEstablishmentYear} and {currentYear}.",
                    "ERR_INVALID_ESTABLISHMENT_YEAR");
            }

            if (dto.Country != null && dto.Country.Length > MaxCountryLength)
            {
                return Result.Failure(
                    $"Country must not exceed {MaxCountryLength} characters.",
                    "ERR_INVALID_COUNTRY");
            }

            if (dto.Website != null && (dto.Website.Length > MaxWebsiteLength || !IsValidHttpUrl(dto.Website)))
            {
                return Result.Failure(
                    $"Website must be a valid HTTP/HTTPS URL and must not exceed {MaxWebsiteLength} characters.",
                    "ERR_INVALID_WEBSITE");
            }

            if (dto.ContactEmail != null && (dto.ContactEmail.Length > MaxContactEmailLength || !EmailRegex.IsMatch(dto.ContactEmail)))
            {
                return Result.Failure(
                    $"Contact email is invalid or exceeds {MaxContactEmailLength} characters.",
                    "ERR_INVALID_CONTACT_EMAIL");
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

        private static bool IsValidHttpUrl(string website)
        {
            return Uri.TryCreate(website, UriKind.Absolute, out Uri? uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
