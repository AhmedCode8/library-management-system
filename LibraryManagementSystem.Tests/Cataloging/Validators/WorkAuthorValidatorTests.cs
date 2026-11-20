using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.Tests.Validators
{
    public class WorkAuthorValidatorTests
    {
        private static WorkAuthorDTO CreateValidWorkAuthorDto()
        {
            return new WorkAuthorDTO
            {
                WorkId = 10,
                AuthorId = 5,
                Role = "Author"
            };
        }

        // =========================================================================
        // NormalizeRole & Sanitize Tests (Deep Role Normalization)
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            // Arrange
            WorkAuthorDTO? dto = null;

            // Act
            var exception = Record.Exception(() => WorkAuthorValidator.Sanitize(dto!));

            // Assert
            Assert.Null(exception);
        }

        [Theory]
        [InlineData("  Author  ", "Author")]
        [InlineData("  مؤلف   مشارك  ", "مؤلف مشارك")]
        [InlineData("Co-Author\t\t   Lead\n Editor", "Co-Author Lead Editor")]
        [InlineData("مترجم     ومحقق", "مترجم ومحقق")]
        public void Sanitize_WhenRoleHasSurroundingOrMultipleInternalSpaces_ShouldCollapseToSingleSpaces(string rawRole, string expectedRole)
        {
            // Arrange
            var dto = new WorkAuthorDTO
            {
                WorkId = 10,
                AuthorId = 5,
                Role = rawRole
            };

            // Act
            WorkAuthorValidator.Sanitize(dto);

            // Assert
            Assert.Equal(expectedRole, dto.Role);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   \t\n  ")]
        [InlineData(null)]
        public void Sanitize_WhenRoleIsEmptyOrWhitespace_ShouldSetToEmptyString(string? rawRole)
        {
            // Arrange
            var dto = new WorkAuthorDTO
            {
                WorkId = 10,
                AuthorId = 5,
                Role = rawRole!
            };

            // Act
            WorkAuthorValidator.Sanitize(dto);

            // Assert
            Assert.Equal(string.Empty, dto.Role);
        }

        // =========================================================================
        // Validate Tests
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Arrange
            WorkAuthorDTO? dto = null;

            // Act
            Result result = WorkAuthorValidator.Validate(dto!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenDtoIsValid_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidWorkAuthorDto();

            // Act
            Result result = WorkAuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(string.Empty, result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void Validate_WhenWorkIdIsNotPositive_ShouldReturnFailure(int invalidWorkId)
        {
            // Arrange
            var dto = CreateValidWorkAuthorDto();
            dto.WorkId = invalidWorkId;

            // Act
            Result result = WorkAuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-50)]
        public void Validate_WhenAuthorIdIsNotPositive_ShouldReturnFailure(int invalidAuthorId)
        {
            // Arrange
            var dto = CreateValidWorkAuthorDto();
            dto.AuthorId = invalidAuthorId;

            // Act
            Result result = WorkAuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_AUTHOR_ID", result.ErrorCode);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Validate_WhenRoleIsEmptyOrWhitespace_ShouldReturnFailure(string? invalidRole)
        {
            // Arrange
            var dto = CreateValidWorkAuthorDto();
            dto.Role = invalidRole!;

            // Act
            Result result = WorkAuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ROLE", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenRoleIsAtExactMaxLength_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidWorkAuthorDto();
            dto.Role = new string('R', 100);

            // Act
            Result result = WorkAuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenRoleExceeds100Characters_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkAuthorDto();
            dto.Role = new string('R', 101);

            // Act
            Result result = WorkAuthorValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ROLE", result.ErrorCode);
        }
    }
}
