using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Tests.Validators
{
    public class BookPrintValidatorTests
    {
        private static BookPrintDTO CreateValidBookPrintDto()
        {
            return new BookPrintDTO
            {
                BookPrintId = 1,
                WorkId = 10,
                EditionName = "1st Edition",
                Isbn = "978-0-13-235088-4",
                PageCount = 464,
                PublisherId = 5,
                CoverType = "Hardcover"
            };
        }

        // =========================================================================
        // Normalize & Sanitize Tests
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            BookPrintDTO? dto = null;

            var exception = Record.Exception(() => BookPrintValidator.Sanitize(dto!));

            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenFieldsHaveExtraWhitespaceAndLowercaseIsbnCheckDigit_ShouldNormalizeProperly()
        {
            var dto = new BookPrintDTO
            {
                WorkId = 10,
                PublisherId = 5,
                Isbn = "  0-201-63361-x  ",
                EditionName = "   2nd   Revised\tEdition   ",
                CoverType = "  Soft   Cover  "
            };

            BookPrintValidator.Sanitize(dto);

            Assert.Equal("0-201-63361-X", dto.Isbn);
            Assert.Equal("2nd Revised Edition", dto.EditionName);
            Assert.Equal("Soft Cover", dto.CoverType);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\r\n")]
        public void Sanitize_WhenTextFieldsAreBlank_ShouldNormalizeToNull(string? blankValue)
        {
            var dto = new BookPrintDTO
            {
                WorkId = 10,
                PublisherId = 5,
                Isbn = blankValue,
                EditionName = blankValue,
                CoverType = blankValue
            };

            BookPrintValidator.Sanitize(dto);

            Assert.Null(dto.Isbn);
            Assert.Null(dto.EditionName);
            Assert.Null(dto.CoverType);
        }

        [Theory]
        [InlineData("  978-0-13-110362-7  ", "978-0-13-110362-7")]
        [InlineData("0-306-40615-x", "0-306-40615-X")]
        [InlineData("   ", null)]
        [InlineData(null, null)]
        public void NormalizeIsbn_ShouldTrimAndUppercaseOrReturnNull(string? input, string? expected)
        {
            string? actual = BookPrintValidator.NormalizeIsbn(input);

            Assert.Equal(expected, actual);
        }

        // =========================================================================
        // ValidateIsbn Tests
        // =========================================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ValidateIsbn_WhenBlank_ShouldFail(string? invalidIsbn)
        {
            Result result = BookPrintValidator.ValidateIsbn(invalidIsbn);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISBN", result.ErrorCode);
        }

        [Fact]
        public void ValidateIsbn_WhenExceeds50Chars_ShouldFail()
        {
            Result result = BookPrintValidator.ValidateIsbn(new string('9', 51));

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISBN", result.ErrorCode);
        }

        [Fact]
        public void ValidateIsbn_WhenExactly50Chars_ShouldSucceed()
        {
            Result result = BookPrintValidator.ValidateIsbn(new string('9', 50));

            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // Validate Tests — Valid Cases
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsValidWithAllFields_ShouldSucceed()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenOptionalFieldsAreNull_ShouldSucceed()
        {
            var dto = new BookPrintDTO
            {
                WorkId = 10,
                PublisherId = 5,
                Isbn = "978-0-13-235088-4",
                EditionName = null,
                PageCount = null,
                CoverType = null
            };

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenRequireWorkIdIsFalseAndWorkIdIsZero_ShouldSucceed()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            dto.WorkId = 0;

            Result result = BookPrintValidator.Validate(dto, requireWorkId: false);

            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(500)]
        [InlineData(50000)]
        public void Validate_WhenPageCountIsWithinBounds_ShouldSucceed(int validPageCount)
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            dto.PageCount = validPageCount;

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // Validate Tests — Failure Cases
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsNull_ShouldFailWithNullDtoCode()
        {
            Result result = BookPrintValidator.Validate(null!, requireWorkId: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_WhenWorkIdIsNonPositiveAndRequired_ShouldFail(int invalidWorkId)
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            dto.WorkId = invalidWorkId;

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-5)]
        public void Validate_WhenPublisherIdIsMissingOrNonPositive_ShouldFail(int? invalidPublisherId)
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            dto.PublisherId = invalidPublisherId;

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PUBLISHER_ID", result.ErrorCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_WhenIsbnIsMissing_ShouldFail(string? invalidIsbn)
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            dto.Isbn = invalidIsbn;

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISBN", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenEditionNameExceeds255Chars_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            dto.EditionName = new string('E', 256);

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_EDITION_NAME", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        [InlineData(50001)]
        public void Validate_WhenPageCountIsOutOfRange_ShouldFail(int invalidPageCount)
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            dto.PageCount = invalidPageCount;

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PAGE_COUNT", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenCoverTypeExceeds100Chars_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            dto.CoverType = new string('C', 101);

            Result result = BookPrintValidator.Validate(dto, requireWorkId: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_COVER_TYPE", result.ErrorCode);
        }
    }
}
