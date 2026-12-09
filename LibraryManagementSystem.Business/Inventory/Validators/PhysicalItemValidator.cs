using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class PhysicalItemValidator
    {
        private const int MaxBarcodeLength = 100;
        private const int MaxShelfLocationLength = 255;
        private const int MaxSourceLength = 255;
        private const decimal MinPrice = 0.00m;
        private const decimal MaxPrice = 99_999_999.99m;

        private static readonly Regex MultipleWhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

        /// <summary>
        /// Recommended acquisition source labels for UI guidance without rigidly restricting descriptive values.
        /// </summary>
        public static readonly IReadOnlyList<string> RecommendedSources =
        [
            "Purchase",
            "Donation",
            "Grant",
            "Exchange"
        ];

        /// <summary>
        /// Normalizes a barcode by trimming outer whitespace and converting to uppercase invariant.
        /// Returns string.Empty when null or whitespace. Shared across OP-08, OP-09, and OP-17.
        /// </summary>
        public static string NormalizeBarcode(string? barcode)
        {
            return string.IsNullOrWhiteSpace(barcode)
                ? string.Empty
                : barcode.Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Normalizes single-line text fields by trimming and collapsing internal whitespace, returning null when blank.
        /// </summary>
        public static string? NormalizeSingleLineText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return MultipleWhitespaceRegex.Replace(value.Trim(), " ");
        }

        /// <summary>
        /// Normalizes multi-line text fields (nvarchar(max)) by trimming outer whitespace, returning null when blank.
        /// </summary>
        public static string? NormalizeMultiLineText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Sanitizes and normalizes physical item DTO fields in memory.
        /// </summary>
        public static void Sanitize(PhysicalItemDTO dto)
        {
            if (dto == null) return;

            dto.Barcode = NormalizeBarcode(dto.Barcode);
            dto.ShelfLocation = NormalizeSingleLineText(dto.ShelfLocation);
            dto.Source = NormalizeSingleLineText(dto.Source);
            dto.ConditionNotes = NormalizeMultiLineText(dto.ConditionNotes);
        }

        /// <summary>
        /// Validates a standalone barcode against OP-08 scanner safety and DDL bounds
        /// (non-empty, max 100 chars, zero internal whitespace or line breaks).
        /// </summary>
        public static Result ValidateBarcode(string? barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode) || barcode.Length > MaxBarcodeLength || barcode.Any(char.IsWhiteSpace))
            {
                return Result.Failure(
                    $"Barcode is required, must not exceed {MaxBarcodeLength} characters, and must not contain any whitespace.",
                    "ERR_INVALID_BARCODE");
            }

            return Result.Success();
        }

        /// <summary>
        /// Validates a damaged barcode replacement pair (OP-09) in memory (zero DB calls):
        /// checks old barcode format, new barcode format, and ensures both values differ.
        /// </summary>
        public static Result ValidateBarcodeReplacement(string? normalizedOld, string? normalizedNew)
        {
            if (ValidateBarcode(normalizedOld).IsFailure)
            {
                return Result.Failure(
                    $"Old barcode is required, must not exceed {MaxBarcodeLength} characters, and must not contain any whitespace.",
                    "ERR_INVALID_OLD_BARCODE");
            }

            if (ValidateBarcode(normalizedNew).IsFailure)
            {
                return Result.Failure(
                    $"New barcode is required, must not exceed {MaxBarcodeLength} characters, and must not contain any whitespace.",
                    "ERR_INVALID_NEW_BARCODE");
            }

            if (string.Equals(normalizedOld, normalizedNew, StringComparison.Ordinal))
            {
                return Result.Failure(
                    "New barcode must be different from the current barcode.",
                    "ERR_BARCODE_UNCHANGED");
            }

            return Result.Success();
        }

        /// <summary>
        /// Validates physical item fields for initial inventory provisioning (OP-08) in memory (zero DB calls).
        /// </summary>
        public static Result ValidateForProvisioning(PhysicalItemDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Physical item payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.BookPrintId <= 0)
            {
                return Result.Failure("Book print ID must be a positive integer.", "ERR_INVALID_BOOK_PRINT_ID");
            }

            Result barcodeResult = ValidateBarcode(dto.Barcode);
            if (barcodeResult.IsFailure)
            {
                return barcodeResult;
            }

            return ValidateMetadataFields(dto);
        }

        /// <summary>
        /// Validates mutable inventory metadata fields for an existing physical item in memory (zero DB calls).
        /// Does not require BookPrintId or Barcode to be re-supplied.
        /// </summary>
        public static Result ValidateForMetadataUpdate(PhysicalItemDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Physical item payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.ItemId <= 0)
            {
                return Result.Failure("Physical item ID must be a positive integer.", "ERR_INVALID_ITEM_ID");
            }

            return ValidateMetadataFields(dto);
        }

        private static Result ValidateMetadataFields(PhysicalItemDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Source) || dto.Source.Length > MaxSourceLength)
            {
                return Result.Failure(
                    $"Acquisition source is required and must not exceed {MaxSourceLength} characters.",
                    "ERR_INVALID_SOURCE");
            }

            if (dto.Price.HasValue)
            {
                decimal price = dto.Price.Value;
                if (price < MinPrice || price > MaxPrice || decimal.Round(price, 2) != price)
                {
                    return Result.Failure(
                        $"Price must be between {MinPrice:F2} and {MaxPrice:F2} with at most 2 decimal places.",
                        "ERR_INVALID_PRICE");
                }
            }

            if (dto.ShelfLocation != null && dto.ShelfLocation.Length > MaxShelfLocationLength)
            {
                return Result.Failure(
                    $"Shelf location must not exceed {MaxShelfLocationLength} characters.",
                    "ERR_INVALID_SHELF_LOCATION");
            }

            return Result.Success();
        }
    }
}
