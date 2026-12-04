using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Tests.Validators
{
    public class PhysicalItemValidatorTests
    {
        private static PhysicalItemDTO CreateValidPhysicalItemDto()
        {
            return new PhysicalItemDTO
            {
                ItemId = 1,
                Barcode = "BC-2026-0001",
                BookPrintId = 10,
                Status = PhysicalItemStatus.Available,
                ShelfLocation = "Floor 2 - Aisle B - Shelf 4",
                ConditionNotes = "Brand new hardcover copy.",
                Price = 49.95m,
                Source = "Purchase",
                IsActive = true,
                AddedDate = DateTime.Now
            };
        }

        // =========================================================================
        // Normalize & Sanitize Tests
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            PhysicalItemDTO? dto = null;

            var exception = Record.Exception(() => PhysicalItemValidator.Sanitize(dto!));

            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenFieldsHaveExtraWhitespaceAndLowercaseBarcode_ShouldNormalizeProperly()
        {
            var dto = new PhysicalItemDTO
            {
                BookPrintId = 10,
                Barcode = "  bc-2026-0001\r\n",
                ShelfLocation = "   Floor  2  -\tAisle   B   ",
                Source = "  Direct   Purchase  ",
                ConditionNotes = "  Line 1\nLine 2  "
            };

            PhysicalItemValidator.Sanitize(dto);

            Assert.Equal("BC-2026-0001", dto.Barcode);
            Assert.Equal("Floor 2 - Aisle B", dto.ShelfLocation);
            Assert.Equal("Direct Purchase", dto.Source);
            Assert.Equal("Line 1\nLine 2", dto.ConditionNotes);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\r\n")]
        public void Sanitize_WhenTextFieldsAreBlank_ShouldNormalizeBarcodeToEmptyAndOthersToNull(string? blankValue)
        {
            var dto = new PhysicalItemDTO
            {
                BookPrintId = 10,
                Barcode = blankValue!,
                ShelfLocation = blankValue,
                Source = blankValue,
                ConditionNotes = blankValue
            };

            PhysicalItemValidator.Sanitize(dto);

            Assert.Equal(string.Empty, dto.Barcode);
            Assert.Null(dto.ShelfLocation);
            Assert.Null(dto.Source);
            Assert.Null(dto.ConditionNotes);
        }

        [Theory]
        [InlineData("  bc-101  ", "BC-101")]
        [InlineData("lib_a1/99\r\n", "LIB_A1/99")]
        [InlineData("  bc 101  ", "BC 101")]
        [InlineData("   ", "")]
        [InlineData(null, "")]
        public void NormalizeBarcode_ShouldTrimAndUppercaseOrReturnEmpty(string? input, string expected)
        {
            string actual = PhysicalItemValidator.NormalizeBarcode(input);

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void RecommendedSources_ShouldExposeStandardAcquisitionSourceLabels()
        {
            Assert.Contains("Purchase", PhysicalItemValidator.RecommendedSources);
            Assert.Contains("Donation", PhysicalItemValidator.RecommendedSources);
            Assert.Contains("Grant", PhysicalItemValidator.RecommendedSources);
            Assert.Contains("Exchange", PhysicalItemValidator.RecommendedSources);
        }

        // =========================================================================
        // ValidateBarcode Tests
        // =========================================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("BC 101")]
        [InlineData("BC\t101")]
        [InlineData("BC\n101")]
        [InlineData("BC\r101")]
        [InlineData(" BC-101")]
        [InlineData("BC-101 ")]
        public void ValidateBarcode_WhenBlankOrContainsWhitespace_ShouldFail(string? invalidBarcode)
        {
            Result result = PhysicalItemValidator.ValidateBarcode(invalidBarcode);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BARCODE", result.ErrorCode);
        }

        [Fact]
        public void ValidateBarcode_WhenExceeds100Chars_ShouldFail()
        {
            Result result = PhysicalItemValidator.ValidateBarcode(new string('A', 101));

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BARCODE", result.ErrorCode);
        }

        [Fact]
        public void ValidateBarcode_WhenExactly100Chars_ShouldSucceed()
        {
            Result result = PhysicalItemValidator.ValidateBarcode(new string('A', 100));

            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // ValidateForProvisioning Tests
        // =========================================================================

        [Fact]
        public void ValidateForProvisioning_WhenDtoIsNull_ShouldFailWithNullDtoCode()
        {
            Result result = PhysicalItemValidator.ValidateForProvisioning(null!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Fact]
        public void ValidateForProvisioning_WhenAllFieldsAreValid_ShouldSucceed()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void ValidateForProvisioning_WhenOptionalFieldsAreNull_ShouldSucceed()
        {
            var dto = new PhysicalItemDTO
            {
                BookPrintId = 10,
                Barcode = "BC-2026-0002",
                Source = "Donation",
                Price = null,
                ShelfLocation = null,
                ConditionNotes = null
            };

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void ValidateForProvisioning_WhenBookPrintIdIsNotPositive_ShouldFail(int invalidBookPrintId)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.BookPrintId = invalidBookPrintId;

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BOOK_PRINT_ID", result.ErrorCode);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("BC 2026 0001")]
        public void ValidateForProvisioning_WhenBarcodeIsInvalid_ShouldFail(string invalidBarcode)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.Barcode = invalidBarcode;

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BARCODE", result.ErrorCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ValidateForProvisioning_WhenSourceIsBlank_ShouldFail(string? invalidSource)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.Source = invalidSource;

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_SOURCE", result.ErrorCode);
        }

        [Fact]
        public void ValidateForProvisioning_WhenSourceExceeds255Chars_ShouldFail()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.Source = new string('S', 256);

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_SOURCE", result.ErrorCode);
        }

        [Fact]
        public void ValidateForProvisioning_WhenSourceIsDescriptiveArabicOr255Chars_ShouldSucceed()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.Source = "إهداء من كلية الهندسة - دفعة 2026";
            Assert.True(PhysicalItemValidator.ValidateForProvisioning(dto).IsSuccess);

            dto.Source = new string('S', 255);
            Assert.True(PhysicalItemValidator.ValidateForProvisioning(dto).IsSuccess);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.00)]
        [InlineData(12.5)]
        [InlineData(49.99)]
        [InlineData(99999999.99)]
        public void ValidateForProvisioning_WhenPriceIsValidDecimal10_2_ShouldSucceed(decimal validPrice)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.Price = validPrice;

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(-0.01)]
        [InlineData(-50)]
        [InlineData(100000000.00)]
        [InlineData(0.001)]
        [InlineData(10.123)]
        [InlineData(99.999)]
        public void ValidateForProvisioning_WhenPriceIsNegativeOverMaxOrScaleExceeds2_ShouldFail(decimal invalidPrice)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.Price = invalidPrice;

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PRICE", result.ErrorCode);
        }

        [Fact]
        public void ValidateForProvisioning_WhenShelfLocationExceeds255Chars_ShouldFail()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.ShelfLocation = new string('L', 256);

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_SHELF_LOCATION", result.ErrorCode);
        }

        [Fact]
        public void ValidateForProvisioning_WhenShelfLocationIsExactly255Chars_ShouldSucceed()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.ShelfLocation = new string('L', 255);

            Result result = PhysicalItemValidator.ValidateForProvisioning(dto);

            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // ValidateForMetadataUpdate Tests
        // =========================================================================

        [Fact]
        public void ValidateForMetadataUpdate_WhenDtoIsNull_ShouldFailWithNullDtoCode()
        {
            Result result = PhysicalItemValidator.ValidateForMetadataUpdate(null!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ValidateForMetadataUpdate_WhenItemIdIsNotPositive_ShouldFail(int invalidItemId)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto();
            dto.ItemId = invalidItemId;

            Result result = PhysicalItemValidator.ValidateForMetadataUpdate(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ITEM_ID", result.ErrorCode);
        }

        [Fact]
        public void ValidateForMetadataUpdate_WhenBookPrintIdAndBarcodeAreOmitted_ShouldSucceed()
        {
            var dto = new PhysicalItemDTO
            {
                ItemId = 42,
                BookPrintId = 0,
                Barcode = string.Empty,
                Source = "Grant",
                Price = 0.00m,
                ShelfLocation = "Storage Room A"
            };

            Result result = PhysicalItemValidator.ValidateForMetadataUpdate(dto);

            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData("", 10.00, "A1", "ERR_INVALID_SOURCE")]
        [InlineData("Purchase", -1.00, "A1", "ERR_INVALID_PRICE")]
        [InlineData("Purchase", 10.125, "A1", "ERR_INVALID_PRICE")]
        public void ValidateForMetadataUpdate_WhenMetadataFieldIsInvalid_ShouldFail(
            string source,
            decimal price,
            string shelfLocation,
            string expectedErrorCode)
        {
            var dto = new PhysicalItemDTO
            {
                ItemId = 42,
                Source = source,
                Price = price,
                ShelfLocation = shelfLocation
            };

            Result result = PhysicalItemValidator.ValidateForMetadataUpdate(dto);

            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
        }

        // =========================================================================
        // OP-09: ValidateBarcodeReplacement Tests
        // =========================================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("BC OLD")]
        [InlineData("BC\tOLD")]
        public void ValidateBarcodeReplacement_WhenOldBarcodeIsInvalid_ShouldFailWithInvalidOldBarcode(string? invalidOld)
        {
            Result result = PhysicalItemValidator.ValidateBarcodeReplacement(invalidOld, "BC-NEW-01");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_OLD_BARCODE", result.ErrorCode);
        }

        [Fact]
        public void ValidateBarcodeReplacement_WhenOldBarcodeExceeds100Chars_ShouldFailWithInvalidOldBarcode()
        {
            Result result = PhysicalItemValidator.ValidateBarcodeReplacement(new string('A', 101), "BC-NEW-01");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_OLD_BARCODE", result.ErrorCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("BC NEW")]
        [InlineData("BC\nNEW")]
        public void ValidateBarcodeReplacement_WhenNewBarcodeIsInvalid_ShouldFailWithInvalidNewBarcode(string? invalidNew)
        {
            Result result = PhysicalItemValidator.ValidateBarcodeReplacement("BC-OLD-01", invalidNew);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_NEW_BARCODE", result.ErrorCode);
        }

        [Fact]
        public void ValidateBarcodeReplacement_WhenNewBarcodeExceeds100Chars_ShouldFailWithInvalidNewBarcode()
        {
            Result result = PhysicalItemValidator.ValidateBarcodeReplacement("BC-OLD-01", new string('B', 101));

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_NEW_BARCODE", result.ErrorCode);
        }

        [Fact]
        public void ValidateBarcodeReplacement_WhenOldAndNewAreIdentical_ShouldFailWithBarcodeUnchanged()
        {
            Result result = PhysicalItemValidator.ValidateBarcodeReplacement("BC-1001", "BC-1001");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BARCODE_UNCHANGED", result.ErrorCode);
        }

        [Fact]
        public void ValidateBarcodeReplacement_WhenBothValidAndDifferent_ShouldSucceed()
        {
            Result result = PhysicalItemValidator.ValidateBarcodeReplacement("BC-OLD-01", "BC-NEW-99");

            Assert.True(result.IsSuccess);
        }
    }
}
