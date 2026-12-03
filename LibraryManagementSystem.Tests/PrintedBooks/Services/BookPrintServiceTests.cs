using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class BookPrintServiceTests
    {
        private readonly Mock<IWorkRepository> _workRepoMock;
        private readonly Mock<IWorkAuthorRepository> _workAuthorRepoMock;
        private readonly Mock<IPublisherRepository> _publisherRepoMock;
        private readonly Mock<IBookPrintRepository> _bookPrintRepoMock;
        private readonly BookPrintService _sut;

        public BookPrintServiceTests()
        {
            _workRepoMock = new Mock<IWorkRepository>();
            _workAuthorRepoMock = new Mock<IWorkAuthorRepository>();
            _publisherRepoMock = new Mock<IPublisherRepository>();
            _bookPrintRepoMock = new Mock<IBookPrintRepository>();

            _sut = new BookPrintService(
                _workRepoMock.Object,
                _workAuthorRepoMock.Object,
                _publisherRepoMock.Object,
                _bookPrintRepoMock.Object);
        }

        private static BookPrintDTO CreateValidBookPrintDto(
            int bookPrintId = 0,
            int workId = 10,
            int? publisherId = 5,
            string? isbn = "978-0-13-235088-4",
            string? editionName = "1st Edition",
            int? pageCount = 464,
            string? coverType = "Hardcover")
        {
            return new BookPrintDTO
            {
                BookPrintId = bookPrintId,
                WorkId = workId,
                PublisherId = publisherId,
                Isbn = isbn,
                EditionName = editionName,
                PageCount = pageCount,
                CoverType = coverType
            };
        }

        private void SetupValidParentWorkAndDependencies(int workId = 10, int publisherId = 5)
        {
            _workRepoMock
                .Setup(r => r.GetWorkRoutingSnapshot(workId))
                .Returns((WorkContentType.BookPrint, true));
            _workAuthorRepoMock
                .Setup(r => r.HasAnyContributors(workId))
                .Returns(true);
            _publisherRepoMock
                .Setup(r => r.ExistsAndIsActive(publisherId))
                .Returns(true);
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenAnyRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new BookPrintService(null!, _workAuthorRepoMock.Object, _publisherRepoMock.Object, _bookPrintRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() =>
                new BookPrintService(_workRepoMock.Object, null!, _publisherRepoMock.Object, _bookPrintRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() =>
                new BookPrintService(_workRepoMock.Object, _workAuthorRepoMock.Object, null!, _bookPrintRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() =>
                new BookPrintService(_workRepoMock.Object, _workAuthorRepoMock.Object, _publisherRepoMock.Object, null!));
        }

        // =========================================================================
        // OP-07: CreateBookPrint Tests (8-Station Pipeline & 1-to-Many Editions)
        // =========================================================================

        [Fact]
        public void CreateBookPrint_WhenDtoIsNull_ShouldFailWithoutDbCalls()
        {
            Result<int> result = _sut.CreateBookPrint(null!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
            _bookPrintRepoMock.Verify(r => r.InsertBookPrint(It.IsAny<BookPrintDTO>()), Times.Never);
        }

        [Theory]
        [InlineData(0, 5, "978-0-13-235088-4", 300, "ERR_INVALID_WORK_ID")]
        [InlineData(10, null, "978-0-13-235088-4", 300, "ERR_INVALID_PUBLISHER_ID")]
        [InlineData(10, 0, "978-0-13-235088-4", 300, "ERR_INVALID_PUBLISHER_ID")]
        [InlineData(10, 5, "   ", 300, "ERR_INVALID_ISBN")]
        [InlineData(10, 5, "978-0-13-235088-4", 0, "ERR_INVALID_PAGE_COUNT")]
        [InlineData(10, 5, "978-0-13-235088-4", 50001, "ERR_INVALID_PAGE_COUNT")]
        public void CreateBookPrint_WhenInMemoryValidationFails_ShouldRejectWithoutDbCalls(
            int workId,
            int? publisherId,
            string? isbn,
            int? pageCount,
            string expectedCode)
        {
            BookPrintDTO dto = CreateValidBookPrintDto(workId: workId, publisherId: publisherId, isbn: isbn, pageCount: pageCount);

            Result<int> result = _sut.CreateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal(expectedCode, result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
            _publisherRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
            _bookPrintRepoMock.Verify(r => r.InsertBookPrint(It.IsAny<BookPrintDTO>()), Times.Never);
        }

        [Fact]
        public void CreateBookPrint_WhenParentWorkNotFound_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns(((WorkContentType, bool)?)null);

            Result<int> result = _sut.CreateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void CreateBookPrint_WhenParentWorkIsInactive_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, false));

            Result<int> result = _sut.CreateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
        }

        [Theory]
        [InlineData(WorkContentType.BookElec)]
        [InlineData(WorkContentType.Article)]
        public void CreateBookPrint_WhenParentWorkIsNotBookPrint_ShouldRejectWithContentTypeMismatch(WorkContentType wrongType)
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((wrongType, true));

            Result<int> result = _sut.CreateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_CONTENT_TYPE_MISMATCH", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void CreateBookPrint_WhenWorkHasNoContributors_ShouldFailWithOp04GateCode()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(false);

            Result<int> result = _sut.CreateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_HAS_NO_CONTRIBUTORS", result.ErrorCode);
            _publisherRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void CreateBookPrint_WhenPublisherIsMissingOrInactive_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(true);
            _publisherRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(false);

            Result<int> result = _sut.CreateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PUBLISHER_NOT_FOUND_OR_INACTIVE", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.IsIsbnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
        }

        [Fact]
        public void CreateBookPrint_WhenIsbnIsAlreadyTaken_ShouldFailWithDuplicateIsbnCode()
        {
            BookPrintDTO dto = CreateValidBookPrintDto(isbn: "  0-201-63361-x  ");
            SetupValidParentWorkAndDependencies();
            _bookPrintRepoMock.Setup(r => r.IsIsbnTaken("0-201-63361-X", null)).Returns(true);

            Result<int> result = _sut.CreateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ISBN", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.InsertBookPrint(It.IsAny<BookPrintDTO>()), Times.Never);
        }

        [Fact]
        public void CreateBookPrint_WhenMultipleEditionsForSameWorkHaveDistinctIsbns_ShouldAllowOneToManyCreation()
        {
            BookPrintDTO hardcover = CreateValidBookPrintDto(isbn: "978-0-13-235088-4", editionName: "1st Edition", coverType: "Hardcover");
            BookPrintDTO paperback = CreateValidBookPrintDto(isbn: "978-0-13-235088-5", editionName: "1st Edition", coverType: "Paperback");
            SetupValidParentWorkAndDependencies();
            _bookPrintRepoMock.Setup(r => r.IsIsbnTaken("978-0-13-235088-4", null)).Returns(false);
            _bookPrintRepoMock.Setup(r => r.IsIsbnTaken("978-0-13-235088-5", null)).Returns(false);
            _bookPrintRepoMock.Setup(r => r.InsertBookPrint(hardcover)).Returns(101);
            _bookPrintRepoMock.Setup(r => r.InsertBookPrint(paperback)).Returns(102);

            Result<int> firstResult = _sut.CreateBookPrint(hardcover);
            Result<int> secondResult = _sut.CreateBookPrint(paperback);

            Assert.True(firstResult.IsSuccess);
            Assert.Equal(101, firstResult.Value);
            Assert.True(secondResult.IsSuccess);
            Assert.Equal(102, secondResult.Value);
            _bookPrintRepoMock.Verify(
                r => r.IsEditionDuplicateForWork(It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<int?>()),
                Times.Never);
        }

        [Fact]
        public void CreateBookPrint_WhenInsertReturnsZero_ShouldFailWithDbInsertCode()
        {
            BookPrintDTO dto = CreateValidBookPrintDto();
            SetupValidParentWorkAndDependencies();
            _bookPrintRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, null)).Returns(false);
            _bookPrintRepoMock.Setup(r => r.InsertBookPrint(dto)).Returns(0);

            Result<int> result = _sut.CreateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        // =========================================================================
        // UpdateBookPrint Tests (8-Station Pipeline & Immutable WorkId)
        // =========================================================================

        [Fact]
        public void UpdateBookPrint_WhenDtoIsNull_ShouldFail()
        {
            Result result = _sut.UpdateBookPrint(null!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void UpdateBookPrint_WhenBookPrintIdIsInvalid_ShouldFailWithoutDbCalls(int invalidId)
        {
            BookPrintDTO dto = CreateValidBookPrintDto(bookPrintId: invalidId);

            Result result = _sut.UpdateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BOOK_PRINT_ID", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdateBookPrint_WhenEditionNotFound_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto(bookPrintId: 15, workId: 0);
            _bookPrintRepoMock.Setup(r => r.GetById(15)).Returns((BookPrintDTO?)null);

            Result result = _sut.UpdateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void UpdateBookPrint_WhenAttemptingToReassignWorkId_ShouldReject()
        {
            BookPrintDTO dto = CreateValidBookPrintDto(bookPrintId: 15, workId: 99);
            _bookPrintRepoMock.Setup(r => r.GetById(15)).Returns(CreateValidBookPrintDto(bookPrintId: 15, workId: 10));

            Result result = _sut.UpdateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_REASSIGNMENT_NOT_ALLOWED", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.UpdateBookPrint(It.IsAny<BookPrintDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateBookPrint_WhenParentWorkIsInactive_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto(bookPrintId: 15, workId: 0);
            _bookPrintRepoMock.Setup(r => r.GetById(15)).Returns(CreateValidBookPrintDto(bookPrintId: 15, workId: 10));
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, false));

            Result result = _sut.UpdateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
        }

        [Fact]
        public void UpdateBookPrint_WhenTargetPublisherIsInactive_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto(bookPrintId: 15, workId: 0, publisherId: 8);
            _bookPrintRepoMock.Setup(r => r.GetById(15)).Returns(CreateValidBookPrintDto(bookPrintId: 15, workId: 10));
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _publisherRepoMock.Setup(r => r.ExistsAndIsActive(8)).Returns(false);

            Result result = _sut.UpdateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PUBLISHER_NOT_FOUND_OR_INACTIVE", result.ErrorCode);
        }

        [Fact]
        public void UpdateBookPrint_WhenIsbnDuplicatesAnotherEdition_ShouldFail()
        {
            BookPrintDTO dto = CreateValidBookPrintDto(bookPrintId: 15, workId: 10);
            _bookPrintRepoMock.Setup(r => r.GetById(15)).Returns(CreateValidBookPrintDto(bookPrintId: 15, workId: 10));
            SetupValidParentWorkAndDependencies();
            _bookPrintRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, 15)).Returns(true);

            Result result = _sut.UpdateBookPrint(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ISBN", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.UpdateBookPrint(It.IsAny<BookPrintDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateBookPrint_WhenValidAndWorkIdOmittedAsZero_ShouldSucceed()
        {
            BookPrintDTO dto = CreateValidBookPrintDto(bookPrintId: 15, workId: 0);
            _bookPrintRepoMock.Setup(r => r.GetById(15)).Returns(CreateValidBookPrintDto(bookPrintId: 15, workId: 10));
            SetupValidParentWorkAndDependencies();
            _bookPrintRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, 15)).Returns(false);
            _bookPrintRepoMock.Setup(r => r.UpdateBookPrint(dto)).Returns(true);

            Result result = _sut.UpdateBookPrint(dto);

            Assert.True(result.IsSuccess);
            _bookPrintRepoMock.Verify(r => r.UpdateBookPrint(dto), Times.Once);
        }

        // =========================================================================
        // DeleteBookPrint Tests (Guarded Delete — Physical Inventory Protection)
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void DeleteBookPrint_WhenIdIsInvalid_ShouldFail(int invalidId)
        {
            Result result = _sut.DeleteBookPrint(invalidId);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BOOK_PRINT_ID", result.ErrorCode);
        }

        [Fact]
        public void DeleteBookPrint_WhenEditionNotFound_ShouldFail()
        {
            _bookPrintRepoMock.Setup(r => r.GetById(20)).Returns((BookPrintDTO?)null);

            Result result = _sut.DeleteBookPrint(20);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void DeleteBookPrint_WhenParentWorkIsInactive_ShouldFail()
        {
            _bookPrintRepoMock.Setup(r => r.GetById(20)).Returns(CreateValidBookPrintDto(bookPrintId: 20, workId: 10));
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, false));

            Result result = _sut.DeleteBookPrint(20);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.DeleteBookPrint(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteBookPrint_WhenLinkedPhysicalItemsExist_ShouldRejectWithGuardedDeleteCode()
        {
            _bookPrintRepoMock.Setup(r => r.GetById(20)).Returns(CreateValidBookPrintDto(bookPrintId: 20, workId: 10));
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _bookPrintRepoMock.Setup(r => r.HasLinkedPhysicalItems(20)).Returns(true);

            Result result = _sut.DeleteBookPrint(20);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_HAS_PHYSICAL_ITEMS", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.DeleteBookPrint(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteBookPrint_WhenNoPhysicalItemsLinked_ShouldSucceed()
        {
            _bookPrintRepoMock.Setup(r => r.GetById(20)).Returns(CreateValidBookPrintDto(bookPrintId: 20, workId: 10));
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _bookPrintRepoMock.Setup(r => r.HasLinkedPhysicalItems(20)).Returns(false);
            _bookPrintRepoMock.Setup(r => r.DeleteBookPrint(20)).Returns(true);

            Result result = _sut.DeleteBookPrint(20);

            Assert.True(result.IsSuccess);
            _bookPrintRepoMock.Verify(r => r.DeleteBookPrint(20), Times.Once);
        }

        [Fact]
        public void DeleteBookPrint_WhenRepositoryDeleteReturnsFalse_ShouldFailWithDbDeleteCode()
        {
            _bookPrintRepoMock.Setup(r => r.GetById(20)).Returns(CreateValidBookPrintDto(bookPrintId: 20, workId: 10));
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _bookPrintRepoMock.Setup(r => r.HasLinkedPhysicalItems(20)).Returns(false);
            _bookPrintRepoMock.Setup(r => r.DeleteBookPrint(20)).Returns(false);

            Result result = _sut.DeleteBookPrint(20);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_DELETE", result.ErrorCode);
        }

        // =========================================================================
        // Direct Reads, 3-Way Snapshots & Search Tests
        // =========================================================================

        [Fact]
        public void GetBookPrintById_WhenFound_ShouldReturnDto()
        {
            BookPrintDTO expected = CreateValidBookPrintDto(bookPrintId: 7);
            _bookPrintRepoMock.Setup(r => r.GetById(7)).Returns(expected);

            Result<BookPrintDTO> result = _sut.GetBookPrintById(7);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Fact]
        public void GetBookPrintDetailsById_WhenNotFound_ShouldFail()
        {
            _bookPrintRepoMock.Setup(r => r.GetBookPrintDetailsById(7)).Returns((BookPrintDetailsSnapshotDTO?)null);

            Result<BookPrintDetailsSnapshotDTO> result = _sut.GetBookPrintDetailsById(7);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetBookPrintByIsbn_WhenIsbnIsInvalid_ShouldFailWithoutDbCalls()
        {
            Result<BookPrintDTO> result = _sut.GetBookPrintByIsbn("   ");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISBN", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.GetByIsbn(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void GetBookPrintByIsbn_WhenValid_ShouldNormalizeIsbnBeforeQuerying()
        {
            BookPrintDTO expected = CreateValidBookPrintDto(bookPrintId: 3, isbn: "0-201-63361-X");
            _bookPrintRepoMock.Setup(r => r.GetByIsbn("0-201-63361-X")).Returns(expected);

            Result<BookPrintDTO> result = _sut.GetBookPrintByIsbn("  0-201-63361-x  ");

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            _bookPrintRepoMock.Verify(r => r.GetByIsbn("0-201-63361-X"), Times.Once);
        }

        [Fact]
        public void GetEditionsByWorkIdWithDetails_WhenWorkNotFound_ShouldFail()
        {
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns(((WorkContentType, bool)?)null);

            Result<IEnumerable<BookPrintDetailsSnapshotDTO>> result = _sut.GetEditionsByWorkIdWithDetails(10);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetEditionsByPublisherId_WhenPublisherNotFound_ShouldFail()
        {
            _publisherRepoMock.Setup(r => r.ExistsById(5)).Returns(false);

            Result<IEnumerable<BookPrintDetailsSnapshotDTO>> result = _sut.GetEditionsByPublisherId(5, activeWorksOnly: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PUBLISHER_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetEditionsByPublisherId_WhenPublisherExists_ShouldReturnSnapshots()
        {
            var expected = new List<BookPrintDetailsSnapshotDTO>
            {
                new BookPrintDetailsSnapshotDTO { BookPrintId = 1, WorkId = 10, PublisherId = 5, Title = "Clean Code" }
            };
            _publisherRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _bookPrintRepoMock.Setup(r => r.GetEditionsByPublisherId(5, false)).Returns(expected);

            Result<IEnumerable<BookPrintDetailsSnapshotDTO>> result = _sut.GetEditionsByPublisherId(5, activeWorksOnly: false);

            Assert.True(result.IsSuccess);
            Assert.Equal(expected, result.Value);
        }

        [Fact]
        public void SearchPrintedBooksCatalog_WhenPublisherIdIsNonPositive_ShouldReturnEmptyWithoutDbCalls()
        {
            var results = _sut.SearchPrintedBooksCatalog("Clean", publisherId: 0);

            Assert.Empty(results);
            _bookPrintRepoMock.Verify(
                r => r.SearchPrintedBooksCatalog(It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<string?>(), It.IsAny<bool?>()),
                Times.Never);
        }

        [Fact]
        public void SearchPrintedBooksCatalog_ShouldSanitizeInputsAndDelegateToRepository()
        {
            _bookPrintRepoMock
                .Setup(r => r.SearchPrintedBooksCatalog("Clean", 5, "Hard Cover", true))
                .Returns(Enumerable.Empty<BookPrintDetailsSnapshotDTO>());

            _sut.SearchPrintedBooksCatalog("  Clean  ", 5, "  Hard   Cover  ", true);

            _bookPrintRepoMock.Verify(r => r.SearchPrintedBooksCatalog("Clean", 5, "Hard Cover", true), Times.Once);
        }

        // =========================================================================
        // OP-08 Provisioning Gate & Work-Level Guards Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void ValidateEditionForProvisioning_WhenIdIsInvalid_ShouldFail(int invalidId)
        {
            Result<int> result = _sut.ValidateEditionForProvisioning(invalidId);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BOOK_PRINT_ID", result.ErrorCode);
        }

        [Fact]
        public void ValidateEditionForProvisioning_WhenEditionNotFound_ShouldFail()
        {
            _bookPrintRepoMock.Setup(r => r.GetProvisioningSnapshot(12)).Returns(((int, bool)?)null);

            Result<int> result = _sut.ValidateEditionForProvisioning(12);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void ValidateEditionForProvisioning_WhenParentWorkIsInactive_ShouldFail()
        {
            _bookPrintRepoMock.Setup(r => r.GetProvisioningSnapshot(12)).Returns((10, false));

            Result<int> result = _sut.ValidateEditionForProvisioning(12);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
        }

        [Fact]
        public void ValidateEditionForProvisioning_WhenEditionAndWorkAreActive_ShouldReturnParentWorkId()
        {
            _bookPrintRepoMock.Setup(r => r.GetProvisioningSnapshot(12)).Returns((10, true));

            Result<int> result = _sut.ValidateEditionForProvisioning(12);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value);
        }

        [Fact]
        public void IsEditionDuplicateWarning_WhenValid_ShouldNormalizeEditionNameAndDelegate()
        {
            _bookPrintRepoMock
                .Setup(r => r.IsEditionDuplicateForWork(10, "1st Edition", 5, null))
                .Returns(true);

            Result<bool> result = _sut.IsEditionDuplicateWarning(10, "  1st   Edition  ", 5, null);

            Assert.True(result.IsSuccess);
            Assert.True(result.Value);
            _bookPrintRepoMock.Verify(r => r.IsEditionDuplicateForWork(10, "1st Edition", 5, null), Times.Once);
        }

        [Fact]
        public void GetEditionCountByWorkId_And_HasPrintEditions_ShouldValidateWorkIdAndDelegate()
        {
            _bookPrintRepoMock.Setup(r => r.GetCountByWorkId(10)).Returns(3);
            _bookPrintRepoMock.Setup(r => r.HasPrintEditionsForWork(10)).Returns(true);

            Result<int> invalidCount = _sut.GetEditionCountByWorkId(0);
            Result<int> validCount = _sut.GetEditionCountByWorkId(10);
            Result<bool> invalidHas = _sut.HasPrintEditions(-1);
            Result<bool> validHas = _sut.HasPrintEditions(10);

            Assert.True(invalidCount.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", invalidCount.ErrorCode);
            Assert.True(validCount.IsSuccess);
            Assert.Equal(3, validCount.Value);

            Assert.True(invalidHas.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", invalidHas.ErrorCode);
            Assert.True(validHas.IsSuccess);
            Assert.True(validHas.Value);
        }
    }
}
