using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Tests.Validators
{
    public class JournalValidatorTests
    {
        private static JournalDTO CreateValidJournalDto()
        {
            return new JournalDTO
            {
                JournalId = 1,
                JournalName = "Nature Communications",
                Issn = "2041-1723"
            };
        }

        // =========================================================================
        // Sanitize & NormalizeIssn Tests
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            // Arrange
            JournalDTO? dto = null;

            // Act
            var exception = Record.Exception(() => JournalValidator.Sanitize(dto!));

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenFieldsHaveExtraWhitespaceAndLowercaseCheckDigit_ShouldTrimAndUppercase()
        {
            // Arrange
            var dto = new JournalDTO
            {
                JournalName = "   IEEE Transactions on Software Engineering   ",
                Issn = "  0098-558x  "
            };

            // Act
            JournalValidator.Sanitize(dto);

            // Assert
            Assert.Equal("IEEE Transactions on Software Engineering", dto.JournalName);
            Assert.Equal("0098-558X", dto.Issn);
        }

        [Fact]
        public void Sanitize_WhenJournalNameIsNull_ShouldNormalizeToEmptyString()
        {
            // Arrange
            var dto = new JournalDTO
            {
                JournalName = null!,
                Issn = "1234-5678"
            };

            // Act
            JournalValidator.Sanitize(dto);

            // Assert
            Assert.Equal(string.Empty, dto.JournalName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\r\n")]
        public void Sanitize_WhenIssnIsNullOrWhitespace_ShouldNormalizeToNull(string? emptyIssn)
        {
            // Arrange
            var dto = new JournalDTO
            {
                JournalName = "Journal of Computer Science",
                Issn = emptyIssn
            };

            // Act
            JournalValidator.Sanitize(dto);

            // Assert
            Assert.Null(dto.Issn);
        }

        [Theory]
        [InlineData("1234-5678", "1234-5678")]
        [InlineData("  1234-567x  ", "1234-567X")]
        [InlineData("2049-363x", "2049-363X")]
        [InlineData("   ", null)]
        [InlineData(null, null)]
        public void NormalizeIssn_ShouldTrimUppercaseOrReturnNull(string? input, string? expected)
        {
            // Act
            string? result = JournalValidator.NormalizeIssn(input);

            // Assert
            Assert.Equal(expected, result);
        }

        // =========================================================================
        // ValidateIssnFormat Tests
        // =========================================================================

        [Theory]
        [InlineData("0028-0836")]
        [InlineData("2041-1723")]
        [InlineData("2049-363X")]
        [InlineData("0000-0000")]
        [InlineData("9999-999X")]
        public void ValidateIssnFormat_WhenValidStandardIssn_ShouldReturnSuccess(string validIssn)
        {
            // Act
            Result result = JournalValidator.ValidateIssnFormat(validIssn);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("12345678")]
        [InlineData("1234-567x")]
        [InlineData("1234-567A")]
        [InlineData("123-4567")]
        [InlineData("12345-678")]
        [InlineData("1234-567")]
        [InlineData("1234-56789")]
        [InlineData("12A4-5678")]
        [InlineData("1234 5678")]
        [InlineData("ISSN 1234-5678")]
        public void ValidateIssnFormat_WhenInvalidFormat_ShouldReturnInvalidIssnFailure(string? invalidIssn)
        {
            // Act
            Result result = JournalValidator.ValidateIssnFormat(invalidIssn);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISSN", result.ErrorCode);
        }

        [Fact]
        public void ValidateIssnFormat_WhenExceedsMaxLength50_ShouldReturnInvalidIssnFailure()
        {
            // Arrange
            string overlongIssn = new string('1', 51);

            // Act
            Result result = JournalValidator.ValidateIssnFormat(overlongIssn);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISSN", result.ErrorCode);
        }

        // =========================================================================
        // Validate Tests — Full JournalDTO
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsNull_ShouldReturnNullDtoFailure()
        {
            // Act
            Result result = JournalValidator.Validate(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenDtoIsValidWithIssn_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidJournalDto();

            // Act
            Result result = JournalValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenDtoIsValidWithoutIssn_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidJournalDto();
            dto.Issn = null;

            // Act
            Result result = JournalValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\n")]
        public void Validate_WhenJournalNameIsNullOrWhitespace_ShouldReturnInvalidJournalNameFailure(string? invalidName)
        {
            // Arrange
            var dto = CreateValidJournalDto();
            dto.JournalName = invalidName!;

            // Act
            Result result = JournalValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_JOURNAL_NAME", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenJournalNameIsAtExactMaxLength500_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidJournalDto();
            dto.JournalName = new string('J', 500);

            // Act
            Result result = JournalValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenJournalNameExceedsMaxLength500_ShouldReturnInvalidJournalNameFailure()
        {
            // Arrange
            var dto = CreateValidJournalDto();
            dto.JournalName = new string('J', 501);

            // Act
            Result result = JournalValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_JOURNAL_NAME", result.ErrorCode);
        }

        [Theory]
        [InlineData("12345678")]
        [InlineData("1234-567x")]
        [InlineData("ABCD-1234")]
        [InlineData("   ")]
        public void Validate_WhenOptionalIssnIsProvidedButInvalid_ShouldReturnInvalidIssnFailure(string invalidIssn)
        {
            // Arrange
            var dto = CreateValidJournalDto();
            dto.Issn = invalidIssn;

            // Act
            Result result = JournalValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISSN", result.ErrorCode);
        }
    }
}
