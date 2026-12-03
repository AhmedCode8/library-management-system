using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Tests.Validators
{
    public class ArticleValidatorTests
    {
        private static ArticleDTO CreateValidArticleDto()
        {
            return new ArticleDTO
            {
                ArticleId = 1,
                WorkId = 10,
                JournalId = 5,
                Volume = 14,
                Issue = 3,
                PagesRange = "12-45"
            };
        }

        // =========================================================================
        // Sanitize & NormalizePagesRange Tests
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            // Arrange
            ArticleDTO? dto = null;

            // Act
            var exception = Record.Exception(() => ArticleValidator.Sanitize(dto!));

            // Assert
            Assert.Null(exception);
        }

        [Theory]
        [InlineData("  12 - 45  ", "12-45")]
        [InlineData("12  –  45", "12-45")]
        [InlineData("12 — 45", "12-45")]
        [InlineData("12 − 45", "12-45")]
        [InlineData("  45  ", "45")]
        [InlineData("1-1", "1-1")]
        [InlineData("", null)]
        [InlineData("   ", null)]
        [InlineData("\t\r\n", null)]
        [InlineData(null, null)]
        public void Sanitize_ShouldNormalizePagesRangeDashesAndWhitespace(string? input, string? expected)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.PagesRange = input;

            // Act
            ArticleValidator.Sanitize(dto);

            // Assert
            Assert.Equal(expected, dto.PagesRange);
        }

        // =========================================================================
        // Validate Tests — General, WorkId & JournalId
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsNull_ShouldReturnNullDtoFailure()
        {
            // Act
            Result result = ArticleValidator.Validate(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenAllFieldsAreValid_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidArticleDto();

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenOptionalBibliographicFieldsAreNull_ShouldReturnSuccess()
        {
            // Arrange
            var dto = new ArticleDTO
            {
                WorkId = 10,
                JournalId = 5,
                Volume = null,
                Issue = null,
                PagesRange = null
            };

            // Act
            Result result = ArticleValidator.Validate(dto);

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
            var dto = CreateValidArticleDto();
            dto.WorkId = invalidWorkId;

            // Act
            Result result = ArticleValidator.Validate(dto, requireWorkId: true);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenWorkIdIsZeroAndNotRequired_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.WorkId = 0;

            // Act
            Result result = ArticleValidator.Validate(dto, requireWorkId: false);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-50)]
        public void Validate_WhenWorkIdIsNegativeEvenWhenNotRequired_ShouldReturnInvalidWorkIdFailure(int negativeWorkId)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.WorkId = negativeWorkId;

            // Act
            Result result = ArticleValidator.Validate(dto, requireWorkId: false);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void Validate_WhenJournalIdIsNonPositive_ShouldReturnInvalidJournalIdFailure(int invalidJournalId)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.JournalId = invalidJournalId;

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_JOURNAL_ID", result.ErrorCode);
        }

        // =========================================================================
        // Validate Tests — Volume & Issue (int? bounds: 1..10000)
        // =========================================================================

        [Theory]
        [InlineData(1)]
        [InlineData(50)]
        [InlineData(10000)]
        public void Validate_WhenVolumeIsWithinValidRange_ShouldReturnSuccess(int validVolume)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.Volume = validVolume;

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(10001)]
        [InlineData(int.MaxValue)]
        public void Validate_WhenVolumeIsOutOfRange_ShouldReturnInvalidVolumeFailure(int invalidVolume)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.Volume = invalidVolume;

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_VOLUME", result.ErrorCode);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(12)]
        [InlineData(10000)]
        public void Validate_WhenIssueIsWithinValidRange_ShouldReturnSuccess(int validIssue)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.Issue = validIssue;

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(10001)]
        [InlineData(int.MaxValue)]
        public void Validate_WhenIssueIsOutOfRange_ShouldReturnInvalidIssueFailure(int invalidIssue)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.Issue = invalidIssue;

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISSUE", result.ErrorCode);
        }

        // =========================================================================
        // Validate Tests — PagesRange Format, Ordering & Overflow Safety
        // =========================================================================

        [Theory]
        [InlineData("1")]
        [InlineData("45")]
        [InlineData("45-45")]
        [InlineData("12-45")]
        [InlineData("1-1024")]
        public void Validate_WhenPagesRangeIsValid_ShouldReturnSuccess(string validPagesRange)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.PagesRange = validPagesRange;

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("0-10")]
        [InlineData("0-0")]
        [InlineData("45-12")]
        [InlineData("100-99")]
        [InlineData("-10")]
        [InlineData("12-")]
        [InlineData("-45")]
        [InlineData("12-34-56")]
        [InlineData("pp. 12-45")]
        [InlineData("abc")]
        [InlineData("   ")]
        [InlineData("99999999999999999999")]
        [InlineData("1-99999999999999999999")]
        public void Validate_WhenPagesRangeIsInvalidOrReversedOrOverflows_ShouldReturnInvalidPagesRangeFailure(string invalidPagesRange)
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.PagesRange = invalidPagesRange;

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PAGES_RANGE", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenPagesRangeExceedsMaxLength100_ShouldReturnInvalidPagesRangeFailure()
        {
            // Arrange
            var dto = CreateValidArticleDto();
            dto.PagesRange = new string('1', 101);

            // Act
            Result result = ArticleValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PAGES_RANGE", result.ErrorCode);
        }
    }
}
