using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Tests.Validators
{
    public class MemberValidatorTests
    {
        private readonly DateTime _today = new DateTime(2026, 11, 12);

        private MemberDTO CreateValidMemberDto()
        {
            return new MemberDTO
            {
                UniversityId = "U12345",
                FullName = "أحمد محمد",
                Email = "ahmed@university.edu",
                PhoneNumber = "0501234567",
                Address = "الرياض، المملكة العربية السعودية",
                TypeId = 1,
                ExpiryDate = _today.AddDays(365)
            };
        }

        // =========================================================================
        // 🧹 اختبارات دالة التطهير (Sanitize)
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            // Arrange
            MemberDTO? dto = null;

            // Act
            var exception = Record.Exception(() => MemberValidator.Sanitize(dto!));

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenFieldsHaveWhitespaceAndMixedCase_ShouldNormalizeFieldsCorrectly()
        {
            // Arrange
            var dto = new MemberDTO
            {
                UniversityId = "  u12345ab  ",
                FullName = "  أحمد محمد  ",
                Email = "  Ahmed.Ali@University.EDU  ",
                PhoneNumber = "  0501234567  ",
                Address = "  الرياض  "
            };

            // Act
            MemberValidator.Sanitize(dto);

            // Assert
            Assert.Equal("U12345AB", dto.UniversityId);
            Assert.Equal("أحمد محمد", dto.FullName);
            Assert.Equal("ahmed.ali@university.edu", dto.Email);
            Assert.Equal("0501234567", dto.PhoneNumber);
            Assert.Equal("الرياض", dto.Address);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Sanitize_WhenOptionalFieldsAreEmptyOrWhitespace_ShouldSetToNull(string? optionalValue)
        {
            // Arrange
            var dto = new MemberDTO
            {
                UniversityId = "U100",
                FullName = "أحمد",
                Email = "a@b.com",
                PhoneNumber = optionalValue,
                Address = optionalValue
            };

            // Act
            MemberValidator.Sanitize(dto);

            // Assert
            Assert.Null(dto.PhoneNumber);
            Assert.Null(dto.Address);
        }

        // =========================================================================
        // ✅ اختبارات التحقق للتسجيل (ValidateForRegistration) - Happy Path
        // =========================================================================

        [Fact]
        public void ValidateForRegistration_WhenAllFieldsAreValid_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidMemberDto();

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(result.ErrorCode);
        }

        [Fact]
        public void ValidateForRegistration_WhenOptionalFieldsAreNull_ShouldReturnSuccess()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.PhoneNumber = null;
            dto.Address = null;

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // ❌ اختبارات الرقم الجامعي (UniversityId)
        // =========================================================================

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void ValidateForRegistration_WhenUniversityIdIsNullOrEmpty_ShouldReturnFailure(string? invalidUnivId)
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.UniversityId = invalidUnivId!;

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_UNIV_ID", result.ErrorCode);
        }

        [Fact]
        public void ValidateForRegistration_WhenUniversityIdExceedsMaxLength_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.UniversityId = new string('U', 101);

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_UNIV_ID", result.ErrorCode);
        }

        // =========================================================================
        // ❌ اختبارات الاسم الكامل (FullName)
        // =========================================================================

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void ValidateForRegistration_WhenFullNameIsNullOrEmpty_ShouldReturnFailure(string? invalidName)
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.FullName = invalidName!;

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_NAME", result.ErrorCode);
        }

        [Fact]
        public void ValidateForRegistration_WhenFullNameExceedsMaxLength_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.FullName = new string('أ', 256);

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_NAME", result.ErrorCode);
        }

        // =========================================================================
        // ❌ اختبارات البريد الإلكتروني (Email)
        // =========================================================================

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("plainaddress")]
        [InlineData("@missingusername.com")]
        [InlineData("username@.com")]
        [InlineData("username@domain")]
        [InlineData("user name@domain.com")]
        public void ValidateForRegistration_WhenEmailIsInvalidOrEmpty_ShouldReturnFailure(string? invalidEmail)
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.Email = invalidEmail!;

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_EMAIL", result.ErrorCode);
        }

        [Fact]
        public void ValidateForRegistration_WhenEmailExceedsMaxLength_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.Email = new string('a', 245) + "@domain.com"; // 256 chars

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_EMAIL", result.ErrorCode);
        }

        // =========================================================================
        // ❌ اختبارات رقم الهاتف والعنوان (PhoneNumber & Address)
        // =========================================================================

        [Fact]
        public void ValidateForRegistration_WhenPhoneNumberExceedsMaxLength_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.PhoneNumber = new string('1', 51);

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PHONE", result.ErrorCode);
        }

        [Fact]
        public void ValidateForRegistration_WhenAddressExceedsMaxLength_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.Address = new string('A', 501);

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ADDRESS", result.ErrorCode);
        }

        // =========================================================================
        // ❌ اختبارات الفئة الائتمانية وتاريخ الصلاحية (TypeId & ExpiryDate)
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void ValidateForRegistration_WhenTypeIdIsZeroOrNegative_ShouldReturnFailure(int invalidTypeId)
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.TypeId = invalidTypeId;

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_TYPE_ID", result.ErrorCode);
        }

        [Fact]
        public void ValidateForRegistration_WhenExpiryDateIsToday_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.ExpiryDate = _today;

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_EXPIRY_DATE", result.ErrorCode);
        }

        [Fact]
        public void ValidateForRegistration_WhenExpiryDateIsInThePast_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.ExpiryDate = _today.AddDays(-1);

            // Act
            Result result = MemberValidator.ValidateForRegistration(dto, _today);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_EXPIRY_DATE", result.ErrorCode);
        }
    }
}
