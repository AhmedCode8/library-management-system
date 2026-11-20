using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.Tests.Validators
{
    public class AuthorValidatorTests
    {
        private static AuthorDTO CreateValidAuthorDto()
        {
            return new AuthorDTO
            {
                AuthorId = 1,
                FullName = "Robert C. Martin",
                Nationality = "American",
                Bio = "Software engineer and author of Clean Code.",
                IsActive = true
            };
        }

        // =========================================================================
        // Sanitize Tests
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            // Arrange
            AuthorDTO? dto = null;

            // Act
            var exception = Record.Exception(() => AuthorValidator.Sanitize(dto!));

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenFieldsHaveExtraWhitespace_ShouldTrimAndCollapseSingleLineFields()
        {
            // Arrange
            var dto = new AuthorDTO
            {
                FullName = "  Robert   C. \t Martin  ",
                Nationality = "  United   States  ",
                Bio = "  Line one.\nLine two.  "
            };

            // Act
            AuthorValidator.Sanitize(dto);

            // Assert
            Assert.Equal("Robert C. Martin", dto.FullName);
            Assert.Equal("United States", dto.Nationality);
            Assert.Equal("Line one.\nLine two.", dto.Bio);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Sanitize_WhenOptionalFieldsAreEmptyOrWhitespace_ShouldSetToNull(string? optionalValue)
        {
            // Arrange
            var dto = new AuthorDTO
            {
                FullName = "Valid Author",
                Nationality = optionalValue,
                Bio = optionalValue
            };

            // Act
            AuthorValidator.Sanitize(dto);

            // Assert
            Assert.Null(dto.Nationality);
            Assert.Null(dto.Bio);
        }

        [Fact]
        public void Sanitize_WhenFullNameIsNull_ShouldSetToEmptyString()
        {
            // Arrange
            var dto = new AuthorDTO { FullName = null! };

            // Act
            AuthorValidator.Sanitize(dto);

            // Assert
            Assert.Equal(string.Empty, dto.FullName);
        }

        // =========================================================================
        // Validate Tests
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Arrange
            AuthorDTO? dto = null;

            // Act
            Result result = AuthorValidator.Validate(dto!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenDtoIsValid_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidAuthorDto();

            // Act
            Result result = AuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(string.Empty, result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenOptionalFieldsAreNull_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.Nationality = null;
            dto.Bio = null;

            // Act
            Result result = AuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Validate_WhenFullNameIsMissing_ShouldReturnFailure(string? invalidName)
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.FullName = invalidName!;

            // Act
            Result result = AuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_AUTHOR_NAME", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenFullNameIsAtExactMaxLength_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.FullName = new string('A', 255);

            // Act
            Result result = AuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenFullNameExceeds255Characters_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.FullName = new string('A', 256);

            // Act
            Result result = AuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_AUTHOR_NAME", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenNationalityIsAtExactMaxLength_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.Nationality = new string('N', 100);

            // Act
            Result result = AuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenNationalityExceeds100Characters_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.Nationality = new string('N', 101);

            // Act
            Result result = AuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_NATIONALITY", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenBioIsVeryLong_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.Bio = new string('B', 5000);

            // Act
            Result result = AuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }
    }
}
