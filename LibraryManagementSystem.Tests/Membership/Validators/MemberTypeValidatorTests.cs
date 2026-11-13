using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Tests.Validators
{
    public class MemberTypeValidatorTests
    {
        private MemberTypeDTO CreateValidMemberTypeDto()
        {
            return new MemberTypeDTO
            {
                TypeId = 1,
                TypeName = "طالب بكالوريوس",
                MaxBooksAllowed = 5,
                LoanDurationDays = 14,
                DailyFineAmount = 2.50m,
                MaxRenewals = 2
            };
        }

        // =========================================================================
        // 🧹 اختبارات دالة التطهير (Sanitize)
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            // Arrange
            MemberTypeDTO? dto = null;

            // Act
            var exception = Record.Exception(() => MemberTypeValidator.Sanitize(dto!));

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenTypeNameHasLeadingOrTrailingSpaces_ShouldTrimTypeName()
        {
            // Arrange
            var dto = new MemberTypeDTO
            {
                TypeName = "   أستاذ جامعي   "
            };

            // Act
            MemberTypeValidator.Sanitize(dto);

            // Assert
            Assert.Equal("أستاذ جامعي", dto.TypeName);
        }

        [Fact]
        public void Sanitize_WhenTypeNameIsNull_ShouldSetToEmptyString()
        {
            // Arrange
            var dto = new MemberTypeDTO
            {
                TypeName = null!
            };

            // Act
            MemberTypeValidator.Sanitize(dto);

            // Assert
            Assert.Equal(string.Empty, dto.TypeName);
        }

        // =========================================================================
        // ✅ اختبارات التحقق (Validate) - Happy Path
        // =========================================================================

        [Fact]
        public void Validate_WhenAllFieldsAreValid_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();

            // Act
            Result result = MemberTypeValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenDailyFineAndMaxRenewalsAreZero_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.DailyFineAmount = 0m;
            dto.MaxRenewals = 0;

            // Act
            Result result = MemberTypeValidator.Validate(dto);

            // Assert
            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // ❌ اختبارات اسم الفئة (TypeName)
        // =========================================================================

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Validate_WhenTypeNameIsNullOrWhitespace_ShouldReturnFailure(string? invalidTypeName)
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.TypeName = invalidTypeName!;

            // Act
            Result result = MemberTypeValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_TYPENAME", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenTypeNameExceedsMaxLength_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.TypeName = new string('ف', 256);

            // Act
            Result result = MemberTypeValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_TYPENAME", result.ErrorCode);
        }

        // =========================================================================
        // ❌ اختبارات الشروط الرياضية (MaxBooks, LoanDuration, DailyFine, MaxRenewals)
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-10)]
        public void Validate_WhenMaxBooksAllowedIsZeroOrNegative_ShouldReturnFailure(int invalidMaxBooks)
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.MaxBooksAllowed = invalidMaxBooks;

            // Act
            Result result = MemberTypeValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_MAX_BOOKS", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-14)]
        public void Validate_WhenLoanDurationDaysIsZeroOrNegative_ShouldReturnFailure(int invalidDuration)
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.LoanDurationDays = invalidDuration;

            // Act
            Result result = MemberTypeValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_LOAN_DURATION", result.ErrorCode);
        }

        [Theory]
        [InlineData(-0.01)]
        [InlineData(-5.00)]
        public void Validate_WhenDailyFineAmountIsNegative_ShouldReturnFailure(decimal invalidFine)
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.DailyFineAmount = invalidFine;

            // Act
            Result result = MemberTypeValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DAILY_FINE", result.ErrorCode);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-5)]
        public void Validate_WhenMaxRenewalsIsNegative_ShouldReturnFailure(int invalidRenewals)
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.MaxRenewals = invalidRenewals;

            // Act
            Result result = MemberTypeValidator.Validate(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_MAX_RENEWALS", result.ErrorCode);
        }
    }
}
