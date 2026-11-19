using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Tests.Validators
{
    public class WorkValidatorTests
    {
        private const int CurrentYear = 2026;

        private static WorkDTO CreateValidWorkDto()
        {
            return new WorkDTO
            {
                WorkId = 1,
                Title = "Clean Architecture",
                ParentWorkId = null,
                PublicationYear = 2017,
                Language = "English",
                Description = "A Craftsman's Guide to Software Structure and Design.",
                SubjectClassification = "Software Engineering",
                DeweyDecimal = "005.1",
                ContentType = WorkContentType.BookPrint,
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
            WorkDTO? dto = null;

            // Act
            var exception = Record.Exception(() => WorkValidator.Sanitize(dto!));

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenFieldsHaveWhitespace_ShouldTrimAllStringFields()
        {
            // Arrange
            var dto = new WorkDTO
            {
                Title = "  Clean Architecture  ",
                Language = "  English  ",
                Description = "  Software design guide  ",
                SubjectClassification = "  Computer Science  ",
                DeweyDecimal = "  005.1  "
            };

            // Act
            WorkValidator.Sanitize(dto);

            // Assert
            Assert.Equal("Clean Architecture", dto.Title);
            Assert.Equal("English", dto.Language);
            Assert.Equal("Software design guide", dto.Description);
            Assert.Equal("Computer Science", dto.SubjectClassification);
            Assert.Equal("005.1", dto.DeweyDecimal);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Sanitize_WhenOptionalFieldsAreEmptyOrWhitespace_ShouldSetToNull(string? optionalValue)
        {
            // Arrange
            var dto = new WorkDTO
            {
                Title = "Valid Title",
                Language = optionalValue,
                Description = optionalValue,
                SubjectClassification = optionalValue,
                DeweyDecimal = optionalValue
            };

            // Act
            WorkValidator.Sanitize(dto);

            // Assert
            Assert.Null(dto.Language);
            Assert.Null(dto.Description);
            Assert.Null(dto.SubjectClassification);
            Assert.Null(dto.DeweyDecimal);
        }

        // =========================================================================
        // Validate Tests - Happy Path & Boundaries
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Arrange
            WorkDTO? dto = null;

            // Act
            Result result = WorkValidator.Validate(dto!, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenAllFieldsAreValid_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidWorkDto();

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenOptionalFieldsAreNull_ShouldReturnSuccess()
        {
            // Arrange
            var dto = new WorkDTO
            {
                Title = "Encyclopedia Britannica",
                ContentType = WorkContentType.BookPrint
            };

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenFieldsAreAtExactMaxLengths_ShouldReturnSuccess()
        {
            // Arrange
            var dto = new WorkDTO
            {
                Title = new string('T', 500),
                Language = new string('L', 100),
                SubjectClassification = new string('S', 255),
                DeweyDecimal = new string('D', 100),
                PublicationYear = CurrentYear + 1,
                ParentWorkId = 1,
                ContentType = WorkContentType.Article
            };

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // Title Validation Tests
        // =========================================================================

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Validate_WhenTitleIsNullOrEmpty_ShouldReturnFailure(string? invalidTitle)
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.Title = invalidTitle!;

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_TITLE", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenTitleExceeds500Characters_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.Title = new string('A', 501);

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_TITLE", result.ErrorCode);
        }

        // =========================================================================
        // ParentWorkId & PublicationYear Validation Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-42)]
        public void Validate_WhenParentWorkIdIsZeroOrNegative_ShouldReturnFailure(int invalidParentId)
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ParentWorkId = invalidParentId;

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PARENT_ID", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-100)]
        [InlineData(CurrentYear + 2)]
        public void Validate_WhenPublicationYearIsOutOfBounds_ShouldReturnFailure(int invalidYear)
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.PublicationYear = invalidYear;

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PUBLICATION_YEAR", result.ErrorCode);
        }

        // =========================================================================
        // Optional Metadata Length & ContentType Validation Tests
        // =========================================================================

        [Fact]
        public void Validate_WhenLanguageExceeds100Characters_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.Language = new string('E', 101);

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_LANGUAGE", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenSubjectClassificationExceeds255Characters_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.SubjectClassification = new string('S', 256);

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_SUBJECT_CLASSIFICATION", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenDeweyDecimalExceeds100Characters_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.DeweyDecimal = new string('0', 101);

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DEWEY_DECIMAL", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenContentTypeIsUndefined_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ContentType = (WorkContentType)999;

            // Act
            Result result = WorkValidator.Validate(dto, CurrentYear);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_CONTENT_TYPE", result.ErrorCode);
        }
    }
}
