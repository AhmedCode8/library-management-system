using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Tests.Validators
{
    public class PublisherValidatorTests
    {
        private const int CurrentYear = 2026;

        private static PublisherDTO CreateValidPublisherDto()
        {
            return new PublisherDTO
            {
                PublisherId = 1,
                PublisherName = "O'Reilly Media",
                EstablishmentYear = 1978,
                Country = "United States",
                Address = "1005 Gravenstein Highway North, Sebastopol, CA",
                Website = "https://www.oreilly.com",
                ContactEmail = "contact@oreilly.com",
                IsActive = true
            };
        }

        // =========================================================================
        // Sanitize Tests
        // =========================================================================

        [Fact]
        public void Sanitize_WhenDtoIsNull_ShouldNotThrowException()
        {
            PublisherDTO? dto = null;

            var exception = Record.Exception(() => PublisherValidator.Sanitize(dto!));

            Assert.Null(exception);
        }

        [Fact]
        public void Sanitize_WhenFieldsHaveExtraWhitespaceAndMixedCaseEmail_ShouldNormalizeAllFields()
        {
            var dto = new PublisherDTO
            {
                PublisherName = "   Dar   Al-Shorouk\t Publishing   ",
                Country = "  United   Arab   Emirates  ",
                Address = "   123 Publishing Street   ",
                Website = "  https://Example.COM/Books  ",
                ContactEmail = "  INFO@Publisher.ORG  "
            };

            PublisherValidator.Sanitize(dto);

            Assert.Equal("Dar Al-Shorouk Publishing", dto.PublisherName);
            Assert.Equal("United Arab Emirates", dto.Country);
            Assert.Equal("123 Publishing Street", dto.Address);
            Assert.Equal("https://Example.COM/Books", dto.Website);
            Assert.Equal("info@publisher.org", dto.ContactEmail);
        }

        [Fact]
        public void Sanitize_WhenPublisherNameIsNull_ShouldNormalizeToEmptyString()
        {
            var dto = CreateValidPublisherDto();
            dto.PublisherName = null!;

            PublisherValidator.Sanitize(dto);

            Assert.Equal(string.Empty, dto.PublisherName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\r\n")]
        public void Sanitize_WhenOptionalStringFieldsAreBlank_ShouldNormalizeToNull(string? blankValue)
        {
            var dto = new PublisherDTO
            {
                PublisherName = "Pearson",
                Country = blankValue,
                Address = blankValue,
                Website = blankValue,
                ContactEmail = blankValue
            };

            PublisherValidator.Sanitize(dto);

            Assert.Null(dto.Country);
            Assert.Null(dto.Address);
            Assert.Null(dto.Website);
            Assert.Null(dto.ContactEmail);
        }

        // =========================================================================
        // Validate Tests — Valid Cases
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsValidWithAllFields_ShouldSucceed()
        {
            PublisherDTO dto = CreateValidPublisherDto();

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void Validate_WhenOptionalFieldsAreNull_ShouldSucceed()
        {
            var dto = new PublisherDTO
            {
                PublisherName = "Cambridge University Press",
                EstablishmentYear = null,
                Country = null,
                Address = null,
                Website = null,
                ContactEmail = null
            };

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(1400)]
        [InlineData(1995)]
        [InlineData(CurrentYear)]
        public void Validate_WhenEstablishmentYearIsWithinBounds_ShouldSucceed(int validYear)
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.EstablishmentYear = validYear;

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData("http://publisher.org")]
        [InlineData("https://publisher.org/catalog?lang=en")]
        public void Validate_WhenWebsiteIsValidHttpOrHttpsUrl_ShouldSucceed(string validUrl)
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.Website = validUrl;

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsSuccess);
        }

        // =========================================================================
        // Validate Tests — Failure Cases
        // =========================================================================

        [Fact]
        public void Validate_WhenDtoIsNull_ShouldFailWithNullDtoCode()
        {
            Result result = PublisherValidator.Validate(null!, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_WhenPublisherNameIsBlank_ShouldFail(string? invalidName)
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.PublisherName = invalidName!;

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PUBLISHER_NAME", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenPublisherNameExceeds255Chars_ShouldFail()
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.PublisherName = new string('P', 256);

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PUBLISHER_NAME", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        [InlineData(1399)]
        [InlineData(CurrentYear + 1)]
        [InlineData(3000)]
        public void Validate_WhenEstablishmentYearIsOutOfRange_ShouldFail(int invalidYear)
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.EstablishmentYear = invalidYear;

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ESTABLISHMENT_YEAR", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenCountryExceeds100Chars_ShouldFail()
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.Country = new string('C', 101);

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_COUNTRY", result.ErrorCode);
        }

        [Theory]
        [InlineData("not-a-url")]
        [InlineData("www.oreilly.com")]
        [InlineData("ftp://files.oreilly.com")]
        [InlineData("javascript:alert(1)")]
        [InlineData("file:///C:/temp/test.html")]
        public void Validate_WhenWebsiteIsNotValidHttpOrHttpsUrl_ShouldFail(string invalidUrl)
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.Website = invalidUrl;

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WEBSITE", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenWebsiteExceeds500Chars_ShouldFail()
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.Website = "https://example.com/" + new string('a', 485);

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WEBSITE", result.ErrorCode);
        }

        [Theory]
        [InlineData("plainaddress")]
        [InlineData("missing-domain@")]
        [InlineData("@missing-user.com")]
        [InlineData("user@domain")]
        [InlineData("user name@domain.com")]
        public void Validate_WhenContactEmailFormatIsInvalid_ShouldFail(string invalidEmail)
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.ContactEmail = invalidEmail;

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_CONTACT_EMAIL", result.ErrorCode);
        }

        [Fact]
        public void Validate_WhenContactEmailExceeds255Chars_ShouldFail()
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.ContactEmail = new string('a', 246) + "@domain.com"; // 257 chars

            Result result = PublisherValidator.Validate(dto, CurrentYear);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_CONTACT_EMAIL", result.ErrorCode);
        }
    }
}
