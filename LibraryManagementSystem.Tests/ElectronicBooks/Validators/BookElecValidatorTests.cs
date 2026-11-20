using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs.ElectronicBooks;

namespace LibraryManagementSystem.Tests.Validators
{
    public class BookElecValidatorTests
    {
        private static BookElecDTO CreateValidBookElecDto()
        {
            return new BookElecDTO
            {
                ElecId = 1,
                WorkId = 10,
                Isbn = "978-0-13-235088-4",
                FileFormat = "PDF",
                FileSizeMb = 12.5,
                AccessUrl = "https://cdn.library.edu/ebooks/clean-code.pdf",
                DrmProtection = false
            };
        }

        // =========================================================================
        // Sanitize Tests
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            // Arrange
            BookElecDTO? dto = null;

            // Act
            var exception = Record.Exception(() => BookElecValidator.Sanitize(dto!));

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenFieldsHaveExtraWhitespaceAndMixedCase_ShouldTrimAndNormalize()
        {
            // Arrange
            var dto = new BookElecDTO
            {
                WorkId = 10,
                Isbn = "  0-306-40615-x  ",
                FileFormat = "  ePuB  ",
                FileSizeMb = 4.2,
                AccessUrl = "  https://cdn.library.edu/ebooks/sample.epub  "
            };

            // Act
            BookElecValidator.Sanitize(dto);

            // Assert
            Assert.Equal("0-306-40615-X", dto.Isbn);
            Assert.Equal("EPUB", dto.FileFormat);
            Assert.Equal("https://cdn.library.edu/ebooks/sample.epub", dto.AccessUrl);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\r\n")]
        [InlineData(null)]
        public void Sanitize_WhenStringFieldsAreEmptyOrWhitespace_ShouldNormalizeToNull(string? emptyValue)
        {
            // Arrange
            var dto = new BookElecDTO
            {
                Isbn = emptyValue,
                FileFormat = emptyValue,
                AccessUrl = emptyValue
            };

            // Act
            BookElecValidator.Sanitize(dto);

            // Assert
            Assert.Null(dto.Isbn);
            Assert.Null(dto.FileFormat);
            Assert.Null(dto.AccessUrl);
        }

        [Theory]
        [InlineData("pdf", "PDF")]
        [InlineData("  pdf  ", "PDF")]
        [InlineData(" Epub ", "EPUB")]
        [InlineData("EPUB", "EPUB")]
        public void NormalizeFileFormat_ShouldTrimAndUppercase(string input, string expected)
        {
            // Act
            string? result = BookElecValidator.NormalizeFileFormat(input);

            // Assert
            Assert.Equal(expected, result);
        }

        // =========================================================================
        // Validate Tests — General & WorkId
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsNull_ShouldReturnNullDtoFailure()
        {
            // Act
            Result result = BookElecValidator.Validate(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData("PDF")]
        [InlineData("EPUB")]
        [InlineData("pdf")]
        [InlineData("epub")]
        public void Validate_WhenDtoIsValidWithSupportedFormat_ShouldReturnSuccess(string format)
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.FileFormat = format;

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-99)]
        public void Validate_WhenWorkIdIsNonPositiveAndRequired_ShouldReturnInvalidWorkIdFailure(int invalidWorkId)
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.WorkId = invalidWorkId;

            // Act
            Result result = BookElecValidator.Validate(dto, requireWorkId: true);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenWorkIdIsZeroAndNotRequired_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.WorkId = 0;

            // Act
            Result result = BookElecValidator.Validate(dto, requireWorkId: false);

            // Assert
            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // Validate Tests — ISBN Bounds (nvarchar(50))
        // =========================================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_WhenIsbnIsNullOrWhitespace_ShouldReturnInvalidIsbnFailure(string? invalidIsbn)
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.Isbn = invalidIsbn;

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISBN", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenIsbnIsAtExactMaxLength50_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.Isbn = new string('9', 50);

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenIsbnExceeds50Characters_ShouldReturnInvalidIsbnFailure()
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.Isbn = new string('9', 51);

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISBN", result.ErrorCode);
        }

        // =========================================================================
        // Validate Tests — FileFormat (PDF / EPUB Exclusive Allow-List)
        // =========================================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("DOCX")]
        [InlineData("MOBI")]
        [InlineData("TXT")]
        [InlineData("AZW3")]
        [InlineData("HTML")]
        public void Validate_WhenFileFormatIsMissingOrUnsupported_ShouldReturnInvalidFileFormatFailure(string? invalidFormat)
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.FileFormat = invalidFormat;

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_FILE_FORMAT", result.ErrorCode);
        }

        // =========================================================================
        // Validate Tests — FileSizeMb (> 0, <= 10240, Finite)
        // =========================================================================

        [Theory]
        [InlineData(null)]
        [InlineData(0.0)]
        [InlineData(-0.01)]
        [InlineData(-50.0)]
        [InlineData(10240.01)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void Validate_WhenFileSizeMbIsInvalid_ShouldReturnInvalidFileSizeFailure(double? invalidSize)
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.FileSizeMb = invalidSize;

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_FILE_SIZE", result.ErrorCode);
        }

        [Theory]
        [InlineData(0.01)]
        [InlineData(1.0)]
        [InlineData(512.75)]
        [InlineData(10240.0)]
        public void Validate_WhenFileSizeMbIsWithinValidBounds_ShouldReturnSuccess(double validSize)
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.FileSizeMb = validSize;

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // Validate Tests — AccessUrl (Required, HTTP/HTTPS, Max 1000 Chars)
        // =========================================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("not-a-valid-url")]
        [InlineData("/relative/path/book.pdf")]
        [InlineData("ftp://files.library.edu/book.pdf")]
        [InlineData("file:///C:/books/book.pdf")]
        [InlineData("javascript:alert(1)")]
        public void Validate_WhenAccessUrlIsMissingMalformedOrNonHttp_ShouldReturnInvalidAccessUrlFailure(string? invalidUrl)
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.AccessUrl = invalidUrl;

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ACCESS_URL", result.ErrorCode);
        }

        [Theory]
        [InlineData("http://library.edu/books/123.pdf")]
        [InlineData("https://cdn.library.edu/books/clean-code.epub?token=abc")]
        public void Validate_WhenAccessUrlIsValidHttpOrHttps_ShouldReturnSuccess(string validUrl)
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            dto.AccessUrl = validUrl;

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenAccessUrlIsAtExactMaxLength1000_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            const string prefix = "https://cdn.library.edu/";
            dto.AccessUrl = prefix + new string('a', 1000 - prefix.Length);

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.Equal(1000, dto.AccessUrl.Length);
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenAccessUrlExceeds1000Characters_ShouldReturnInvalidAccessUrlFailure()
        {
            // Arrange
            var dto = CreateValidBookElecDto();
            const string prefix = "https://cdn.library.edu/";
            dto.AccessUrl = prefix + new string('a', 1001 - prefix.Length);

            // Act
            Result result = BookElecValidator.Validate(dto);

            // Assert
            Assert.Equal(1001, dto.AccessUrl.Length);
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ACCESS_URL", result.ErrorCode);
        }
    }
}
