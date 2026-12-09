using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class PublisherServiceTests
    {
        private readonly Mock<IPublisherRepository> _publisherRepoMock;
        private readonly Mock<IBookPrintRepository> _bookPrintRepoMock;
        private readonly PublisherService _sut;

        public PublisherServiceTests()
        {
            _publisherRepoMock = new Mock<IPublisherRepository>();
            _bookPrintRepoMock = new Mock<IBookPrintRepository>();
            _sut = new PublisherService(_publisherRepoMock.Object, _bookPrintRepoMock.Object);
        }

        private static PublisherDTO CreateValidPublisherDto(int publisherId = 0, bool isActive = true)
        {
            return new PublisherDTO
            {
                PublisherId = publisherId,
                PublisherName = "O'Reilly Media",
                EstablishmentYear = 1978,
                Country = "United States",
                Address = "Sebastopol, CA",
                Website = "https://www.oreilly.com",
                ContactEmail = "contact@oreilly.com",
                IsActive = isActive
            };
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenAnyRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new PublisherService(null!, _bookPrintRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() => new PublisherService(_publisherRepoMock.Object, null!));
        }

        // =========================================================================
        // CreatePublisher Tests
        // =========================================================================

        [Fact]
        public void CreatePublisher_WhenDtoIsNull_ShouldFailWithoutDbCalls()
        {
            Result<int> result = _sut.CreatePublisher(null!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.IsPublisherIdentityTaken(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int?>()), Times.Never);
            _publisherRepoMock.Verify(r => r.InsertPublisher(It.IsAny<PublisherDTO>()), Times.Never);
        }

        [Fact]
        public void CreatePublisher_WhenValidationFails_ShouldRejectInMemoryWithoutDbCalls()
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.ContactEmail = "not-an-email";

            Result<int> result = _sut.CreatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_CONTACT_EMAIL", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.IsPublisherIdentityTaken(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int?>()), Times.Never);
            _publisherRepoMock.Verify(r => r.InsertPublisher(It.IsAny<PublisherDTO>()), Times.Never);
        }

        [Fact]
        public void CreatePublisher_WhenIdentityIsAlreadyTaken_ShouldFailWithDuplicateCode()
        {
            PublisherDTO dto = CreateValidPublisherDto();
            dto.PublisherName = "  O'Reilly   Media  ";
            dto.Country = "  United   States  ";

            _publisherRepoMock
                .Setup(r => r.IsPublisherIdentityTaken("O'Reilly Media", "United States", null))
                .Returns(true);

            Result<int> result = _sut.CreatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_PUBLISHER", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.InsertPublisher(It.IsAny<PublisherDTO>()), Times.Never);
        }

        [Fact]
        public void CreatePublisher_WhenValid_ShouldEnforceServerAuditDefaultsAndReturnNewId()
        {
            PublisherDTO dto = CreateValidPublisherDto(publisherId: 0, isActive: false);
            dto.ContactEmail = "  INFO@OREILLY.COM  ";
            dto.CreatedAt = new DateTime(2000, 1, 1);
            dto.UpdatedAt = new DateTime(2025, 1, 1);

            _publisherRepoMock
                .Setup(r => r.IsPublisherIdentityTaken("O'Reilly Media", "United States", null))
                .Returns(false);
            _publisherRepoMock
                .Setup(r => r.InsertPublisher(dto))
                .Returns(42);

            DateTime before = DateTime.Now;
            Result<int> result = _sut.CreatePublisher(dto);
            DateTime after = DateTime.Now;

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            Assert.True(dto.IsActive);
            Assert.Null(dto.UpdatedAt);
            Assert.InRange(dto.CreatedAt, before, after);
            Assert.Equal("info@oreilly.com", dto.ContactEmail);
            _publisherRepoMock.Verify(r => r.InsertPublisher(dto), Times.Once);
        }

        [Fact]
        public void CreatePublisher_WhenInsertReturnsZero_ShouldFailWithDbInsertCode()
        {
            PublisherDTO dto = CreateValidPublisherDto();
            _publisherRepoMock.Setup(r => r.IsPublisherIdentityTaken(dto.PublisherName, dto.Country, null)).Returns(false);
            _publisherRepoMock.Setup(r => r.InsertPublisher(dto)).Returns(0);

            Result<int> result = _sut.CreatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        // =========================================================================
        // UpdatePublisher Tests
        // =========================================================================

        [Fact]
        public void UpdatePublisher_WhenDtoIsNull_ShouldFail()
        {
            Result result = _sut.UpdatePublisher(null!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void UpdatePublisher_WhenPublisherIdIsInvalid_ShouldFailWithoutDbCalls(int invalidId)
        {
            PublisherDTO dto = CreateValidPublisherDto(publisherId: invalidId);

            Result result = _sut.UpdatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PUBLISHER_ID", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdatePublisher_WhenValidationFails_ShouldFailWithoutDbCalls()
        {
            PublisherDTO dto = CreateValidPublisherDto(publisherId: 5);
            dto.Website = "ftp://invalid.com";

            Result result = _sut.UpdatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WEBSITE", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdatePublisher_WhenPublisherNotFound_ShouldFail()
        {
            PublisherDTO dto = CreateValidPublisherDto(publisherId: 5);
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns((PublisherDTO?)null);

            Result result = _sut.UpdatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PUBLISHER_NOT_FOUND", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.UpdatePublisher(It.IsAny<PublisherDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePublisher_WhenPublisherIsInactive_ShouldFail()
        {
            PublisherDTO dto = CreateValidPublisherDto(publisherId: 5);
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: false));

            Result result = _sut.UpdatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PUBLISHER_INACTIVE", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.UpdatePublisher(It.IsAny<PublisherDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePublisher_WhenIdentityDuplicatesAnotherPublisher_ShouldFail()
        {
            PublisherDTO dto = CreateValidPublisherDto(publisherId: 5);
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: true));
            _publisherRepoMock.Setup(r => r.IsPublisherIdentityTaken(dto.PublisherName, dto.Country, 5)).Returns(true);

            Result result = _sut.UpdatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_PUBLISHER", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.UpdatePublisher(It.IsAny<PublisherDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePublisher_WhenValidAndRepositoryUpdates_ShouldSucceed()
        {
            PublisherDTO dto = CreateValidPublisherDto(publisherId: 5);
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: true));
            _publisherRepoMock.Setup(r => r.IsPublisherIdentityTaken(dto.PublisherName, dto.Country, 5)).Returns(false);
            _publisherRepoMock.Setup(r => r.UpdatePublisher(dto)).Returns(true);

            Result result = _sut.UpdatePublisher(dto);

            Assert.True(result.IsSuccess);
            _publisherRepoMock.Verify(r => r.UpdatePublisher(dto), Times.Once);
        }

        [Fact]
        public void UpdatePublisher_WhenRepositoryReturnsFalse_ShouldFailWithDbUpdateCode()
        {
            PublisherDTO dto = CreateValidPublisherDto(publisherId: 5);
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: true));
            _publisherRepoMock.Setup(r => r.IsPublisherIdentityTaken(dto.PublisherName, dto.Country, 5)).Returns(false);
            _publisherRepoMock.Setup(r => r.UpdatePublisher(dto)).Returns(false);

            Result result = _sut.UpdatePublisher(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        // =========================================================================
        // ChangePublisherStatus Tests (Strict No-DELETE Policy & Active Works Guard)
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ChangePublisherStatus_WhenPublisherIdIsInvalid_ShouldFail(int invalidId)
        {
            Result result = _sut.ChangePublisherStatus(invalidId, false);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PUBLISHER_ID", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ChangePublisherStatus_WhenPublisherNotFound_ShouldFail()
        {
            _publisherRepoMock.Setup(r => r.GetById(99)).Returns((PublisherDTO?)null);

            Result result = _sut.ChangePublisherStatus(99, false);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PUBLISHER_NOT_FOUND", result.ErrorCode);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ChangePublisherStatus_WhenAlreadyInRequestedStatus_ShouldSucceedAsIdempotentNoOp(bool currentStatus)
        {
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: currentStatus));

            Result result = _sut.ChangePublisherStatus(5, currentStatus);

            Assert.True(result.IsSuccess);
            _bookPrintRepoMock.Verify(r => r.HasLinkedActiveWorksForPublisher(It.IsAny<int>()), Times.Never);
            _publisherRepoMock.Verify(r => r.SetPublisherActiveStatus(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [Fact]
        public void ChangePublisherStatus_WhenDeactivatingPublisherWithLinkedActiveWorks_ShouldReject()
        {
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: true));
            _bookPrintRepoMock.Setup(r => r.HasLinkedActiveWorksForPublisher(5)).Returns(true);

            Result result = _sut.ChangePublisherStatus(5, false);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PUBLISHER_HAS_ACTIVE_WORKS", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.SetPublisherActiveStatus(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [Fact]
        public void ChangePublisherStatus_WhenDeactivatingPublisherWithoutLinkedActiveWorks_ShouldSucceed()
        {
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: true));
            _bookPrintRepoMock.Setup(r => r.HasLinkedActiveWorksForPublisher(5)).Returns(false);
            _publisherRepoMock.Setup(r => r.SetPublisherActiveStatus(5, false)).Returns(true);

            Result result = _sut.ChangePublisherStatus(5, false);

            Assert.True(result.IsSuccess);
            _publisherRepoMock.Verify(r => r.SetPublisherActiveStatus(5, false), Times.Once);
        }

        [Fact]
        public void ChangePublisherStatus_WhenReactivatingInactivePublisher_ShouldSucceedWithoutCheckingActiveWorks()
        {
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: false));
            _publisherRepoMock.Setup(r => r.SetPublisherActiveStatus(5, true)).Returns(true);

            Result result = _sut.ChangePublisherStatus(5, true);

            Assert.True(result.IsSuccess);
            _bookPrintRepoMock.Verify(r => r.HasLinkedActiveWorksForPublisher(It.IsAny<int>()), Times.Never);
            _publisherRepoMock.Verify(r => r.SetPublisherActiveStatus(5, true), Times.Once);
        }

        [Fact]
        public void ChangePublisherStatus_WhenRepositoryUpdateFails_ShouldFailWithDbUpdateCode()
        {
            _publisherRepoMock.Setup(r => r.GetById(5)).Returns(CreateValidPublisherDto(publisherId: 5, isActive: true));
            _bookPrintRepoMock.Setup(r => r.HasLinkedActiveWorksForPublisher(5)).Returns(false);
            _publisherRepoMock.Setup(r => r.SetPublisherActiveStatus(5, false)).Returns(false);

            Result result = _sut.ChangePublisherStatus(5, false);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        // =========================================================================
        // Read, Catalog Search & Lookup Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void GetPublisherById_WhenIdIsInvalid_ShouldFail(int invalidId)
        {
            Result<PublisherDTO> result = _sut.GetPublisherById(invalidId);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PUBLISHER_ID", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetPublisherById_WhenNotFound_ShouldFail()
        {
            _publisherRepoMock.Setup(r => r.GetById(7)).Returns((PublisherDTO?)null);

            Result<PublisherDTO> result = _sut.GetPublisherById(7);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PUBLISHER_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetPublisherById_WhenFound_ShouldReturnPublisher()
        {
            PublisherDTO expected = CreateValidPublisherDto(publisherId: 7);
            _publisherRepoMock.Setup(r => r.GetById(7)).Returns(expected);

            Result<PublisherDTO> result = _sut.GetPublisherById(7);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Fact]
        public void SearchPublishersCatalog_ShouldTrimFiltersAndDelegateToRepository()
        {
            var expected = new List<PublisherDTO> { CreateValidPublisherDto(publisherId: 1) };
            _publisherRepoMock
                .Setup(r => r.SearchPublishers("Reilly", "United States", true))
                .Returns(expected);

            IEnumerable<PublisherDTO> actual = _sut.SearchPublishersCatalog("  Reilly  ", "  United States  ", true);

            Assert.Equal(expected, actual);
            _publisherRepoMock.Verify(r => r.SearchPublishers("Reilly", "United States", true), Times.Once);
        }

        [Fact]
        public void SearchPublishersCatalog_WhenFiltersAreWhitespace_ShouldPassNullToRepository()
        {
            _publisherRepoMock
                .Setup(r => r.SearchPublishers(null, null, null))
                .Returns(Enumerable.Empty<PublisherDTO>());

            _sut.SearchPublishersCatalog("   ", "\t", null);

            _publisherRepoMock.Verify(r => r.SearchPublishers(null, null, null), Times.Once);
        }

        [Fact]
        public void GetActivePublishersLookup_ShouldTrimSearchTermAndDelegateToRepository()
        {
            var expected = new List<(int PublisherId, string PublisherName, string? Country)>
            {
                (1, "O'Reilly Media", "United States")
            };
            _publisherRepoMock
                .Setup(r => r.GetActivePublishersLookup("Reilly"))
                .Returns(expected);

            var actual = _sut.GetActivePublishersLookup("  Reilly  ");

            Assert.Equal(expected, actual);
            _publisherRepoMock.Verify(r => r.GetActivePublishersLookup("Reilly"), Times.Once);
        }
    }
}
