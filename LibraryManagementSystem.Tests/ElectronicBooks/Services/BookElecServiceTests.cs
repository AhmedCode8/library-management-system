using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.ElectronicBooks;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class BookElecServiceTests
    {
        private readonly Mock<IWorkRepository> _workRepoMock;
        private readonly Mock<IBookElecRepository> _bookElecRepoMock;
        private readonly BookElecService _sut;

        public BookElecServiceTests()
        {
            _workRepoMock = new Mock<IWorkRepository>();
            _bookElecRepoMock = new Mock<IBookElecRepository>();
            _sut = new BookElecService(_workRepoMock.Object, _bookElecRepoMock.Object);
        }

        private static BookElecDTO CreateValidBookElecDto(int elecId = 0, int workId = 10)
        {
            return new BookElecDTO
            {
                ElecId = elecId,
                WorkId = workId,
                Isbn = "978-0-13-235088-4",
                FileFormat = "PDF",
                FileSizeMb = 14.5,
                AccessUrl = "https://cdn.library.edu/ebooks/clean-code.pdf",
                DrmProtection = true
            };
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenWorkRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new BookElecService(null!, _bookElecRepoMock.Object));
        }

        [Fact]
        public void Constructor_WhenBookElecRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new BookElecService(_workRepoMock.Object, null!));
        }

        // =========================================================================
        // OP-05: CreateManifestation Tests (7-Station Pipeline & Exclusive Routing)
        // =========================================================================

        [Fact]
        public void CreateManifestation_WhenDtoIsNull_ShouldFailWithoutTouchingDatabase()
        {
            // Act
            Result<int> result = _sut.CreateManifestation(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Theory]
        [InlineData(0, "978-0-13-235088-4", "PDF", 10.0, "https://cdn.library.edu/a.pdf", "ERR_INVALID_WORK_ID")]
        [InlineData(10, "   ", "PDF", 10.0, "https://cdn.library.edu/a.pdf", "ERR_INVALID_ISBN")]
        [InlineData(10, "978-0-13-235088-4", "DOCX", 10.0, "https://cdn.library.edu/a.pdf", "ERR_INVALID_FILE_FORMAT")]
        [InlineData(10, "978-0-13-235088-4", "PDF", 0.0, "https://cdn.library.edu/a.pdf", "ERR_INVALID_FILE_SIZE")]
        [InlineData(10, "978-0-13-235088-4", "PDF", -3.5, "https://cdn.library.edu/a.pdf", "ERR_INVALID_FILE_SIZE")]
        [InlineData(10, "978-0-13-235088-4", "PDF", 10.0, "invalid-url", "ERR_INVALID_ACCESS_URL")]
        public void CreateManifestation_WhenInMemoryValidationFails_ShouldRejectImmediatelyWithoutDbCalls(
            int workId, string isbn, string format, double sizeMb, string url, string expectedErrorCode)
        {
            // Arrange
            var dto = new BookElecDTO
            {
                WorkId = workId,
                Isbn = isbn,
                FileFormat = format,
                FileSizeMb = sizeMb,
                AccessUrl = url
            };

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.IsIsbnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void CreateManifestation_WhenParentWorkNotFound_ShouldFailWithWorkNotFound()
        {
            // Arrange
            var dto = CreateValidBookElecDto(workId: 999);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(999))
                .Returns(((WorkContentType, bool)?)null);

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.IsIsbnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void CreateManifestation_WhenParentWorkIsInactive_ShouldFailWithWorkInactive()
        {
            // Arrange
            var dto = CreateValidBookElecDto(workId: 10);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, false));

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.IsIsbnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void CreateManifestation_WhenParentWorkIsBookPrint_ShouldStrictlyRejectWithContentTypeMismatch()
        {
            // Arrange — OP-05 Exclusive Subtype Routing Guard against BOOK_PRINT
            var dto = CreateValidBookElecDto(workId: 20);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(20))
                .Returns((WorkContentType.BookPrint, true));

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_CONTENT_TYPE_MISMATCH", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.IsIsbnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.IsAccessUrlTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void CreateManifestation_WhenParentWorkIsArticle_ShouldStrictlyRejectWithContentTypeMismatch()
        {
            // Arrange — OP-05 Exclusive Subtype Routing Guard against ARTICLE
            var dto = CreateValidBookElecDto(workId: 30);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(30))
                .Returns((WorkContentType.Article, true));

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_CONTENT_TYPE_MISMATCH", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.IsIsbnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.IsAccessUrlTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void CreateManifestation_WhenIsbnAlreadyExists_ShouldFailWithDuplicateIsbn()
        {
            // Arrange
            var dto = CreateValidBookElecDto(workId: 10);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsIsbnTaken("978-0-13-235088-4", null))
                .Returns(true);

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ISBN", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.IsAccessUrlTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void CreateManifestation_WhenAccessUrlAlreadyExists_ShouldFailWithDuplicateAccessUrl()
        {
            // Arrange
            var dto = CreateValidBookElecDto(workId: 10);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, null)).Returns(false);
            _bookElecRepoMock.Setup(r => r.IsAccessUrlTaken(dto.AccessUrl!, null)).Returns(true);

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ACCESS_URL", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void CreateManifestation_WhenValidWithUnsanitizedInputs_ShouldNormalizeAndReturnGeneratedId()
        {
            // Arrange
            var dto = new BookElecDTO
            {
                WorkId = 10,
                Isbn = "  0-306-40615-x  ",
                FileFormat = "  epub  ",
                FileSizeMb = 8.75,
                AccessUrl = "  https://cdn.library.edu/ebooks/edition1.epub  ",
                DrmProtection = true
            };

            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsIsbnTaken("0-306-40615-X", null)).Returns(false);
            _bookElecRepoMock.Setup(r => r.IsAccessUrlTaken("https://cdn.library.edu/ebooks/edition1.epub", null)).Returns(false);
            _bookElecRepoMock.Setup(r => r.InsertBookElec(It.Is<BookElecDTO>(d =>
                    d.WorkId == 10
                    && d.Isbn == "0-306-40615-X"
                    && d.FileFormat == "EPUB"
                    && d.FileSizeMb == 8.75
                    && d.AccessUrl == "https://cdn.library.edu/ebooks/edition1.epub"
                    && d.DrmProtection)))
                .Returns(42);

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            _bookElecRepoMock.Verify(r => r.InsertBookElec(It.IsAny<BookElecDTO>()), Times.Once);
        }

        [Fact]
        public void CreateManifestation_WhenDatabaseInsertReturnsZero_ShouldFailWithDbInsertError()
        {
            // Arrange
            var dto = CreateValidBookElecDto(workId: 10);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, null)).Returns(false);
            _bookElecRepoMock.Setup(r => r.IsAccessUrlTaken(dto.AccessUrl!, null)).Returns(false);
            _bookElecRepoMock.Setup(r => r.InsertBookElec(It.IsAny<BookElecDTO>())).Returns(0);

            // Act
            Result<int> result = _sut.CreateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        // =========================================================================
        // UpdateManifestation Tests
        // =========================================================================

        [Fact]
        public void UpdateManifestation_WhenDtoIsNull_ShouldReturnNullDtoFailure()
        {
            // Act
            Result result = _sut.UpdateManifestation(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void UpdateManifestation_WhenElecIdIsInvalid_ShouldReturnInvalidElecIdFailure(int invalidElecId)
        {
            // Arrange
            var dto = CreateValidBookElecDto(elecId: invalidElecId);

            // Act
            Result result = _sut.UpdateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ELEC_ID", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdateManifestation_WhenManifestationNotFound_ShouldReturnNotFoundFailure()
        {
            // Arrange
            var dto = CreateValidBookElecDto(elecId: 77, workId: 0);
            _bookElecRepoMock.Setup(r => r.GetById(77)).Returns((BookElecDTO?)null);

            // Act
            Result result = _sut.UpdateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_ELEC_NOT_FOUND", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.UpdateBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateManifestation_WhenAttemptingToReassignParentWork_ShouldRejectWithReassignmentError()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 7, workId: 10);
            var dto = CreateValidBookElecDto(elecId: 7, workId: 99);
            _bookElecRepoMock.Setup(r => r.GetById(7)).Returns(existing);

            // Act
            Result result = _sut.UpdateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_REASSIGNMENT_NOT_ALLOWED", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.UpdateBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateManifestation_WhenParentWorkIsInactive_ShouldRejectWithWorkInactive()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 7, workId: 10);
            var dto = CreateValidBookElecDto(elecId: 7, workId: 10);
            _bookElecRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, false));

            // Act
            Result result = _sut.UpdateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.UpdateBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateManifestation_WhenIsbnIsTakenByAnotherRecord_ShouldReturnDuplicateIsbnFailure()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 7, workId: 10);
            var dto = CreateValidBookElecDto(elecId: 7, workId: 10);
            _bookElecRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, 7)).Returns(true);

            // Act
            Result result = _sut.UpdateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ISBN", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.UpdateBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateManifestation_WhenAccessUrlIsTakenByAnotherRecord_ShouldReturnDuplicateAccessUrlFailure()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 7, workId: 10);
            var dto = CreateValidBookElecDto(elecId: 7, workId: 10);
            _bookElecRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, 7)).Returns(false);
            _bookElecRepoMock.Setup(r => r.IsAccessUrlTaken(dto.AccessUrl!, 7)).Returns(true);

            // Act
            Result result = _sut.UpdateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ACCESS_URL", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.UpdateBookElec(It.IsAny<BookElecDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateManifestation_WhenValidAndWorkIdOmitted_ShouldSucceed()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 7, workId: 10);
            var dto = CreateValidBookElecDto(elecId: 7, workId: 0);
            dto.FileFormat = " epub ";
            dto.FileSizeMb = 22.4;

            _bookElecRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, 7)).Returns(false);
            _bookElecRepoMock.Setup(r => r.IsAccessUrlTaken(dto.AccessUrl!, 7)).Returns(false);
            _bookElecRepoMock.Setup(r => r.UpdateBookElec(It.Is<BookElecDTO>(d =>
                    d.ElecId == 7 && d.FileFormat == "EPUB" && d.FileSizeMb == 22.4)))
                .Returns(true);

            // Act
            Result result = _sut.UpdateManifestation(dto);

            // Assert
            Assert.True(result.IsSuccess);
            _bookElecRepoMock.Verify(r => r.UpdateBookElec(It.IsAny<BookElecDTO>()), Times.Once);
        }

        [Fact]
        public void UpdateManifestation_WhenDatabaseUpdateReturnsFalse_ShouldReturnDbUpdateFailure()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 7, workId: 10);
            var dto = CreateValidBookElecDto(elecId: 7, workId: 10);
            _bookElecRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsIsbnTaken(dto.Isbn!, 7)).Returns(false);
            _bookElecRepoMock.Setup(r => r.IsAccessUrlTaken(dto.AccessUrl!, 7)).Returns(false);
            _bookElecRepoMock.Setup(r => r.UpdateBookElec(It.IsAny<BookElecDTO>())).Returns(false);

            // Act
            Result result = _sut.UpdateManifestation(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        // =========================================================================
        // UpdateAccessUrl Tests
        // =========================================================================

        [Fact]
        public void UpdateAccessUrl_WhenUrlIsUnchanged_ShouldSucceedIdempotentlyWithoutUpdatingDatabase()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 5, workId: 10);
            _bookElecRepoMock.Setup(r => r.GetById(5)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));

            // Act
            Result result = _sut.UpdateAccessUrl(5, $"  {existing.AccessUrl}  ");

            // Assert
            Assert.True(result.IsSuccess);
            _bookElecRepoMock.Verify(r => r.IsAccessUrlTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _bookElecRepoMock.Verify(r => r.UpdateAccessUrl(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void UpdateAccessUrl_WhenNewUrlIsValidAndUnique_ShouldPersistTrimmedUrl()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 5, workId: 10);
            const string newUrl = "https://cdn2.library.edu/ebooks/clean-code-v2.pdf";
            _bookElecRepoMock.Setup(r => r.GetById(5)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsAccessUrlTaken(newUrl, 5)).Returns(false);
            _bookElecRepoMock.Setup(r => r.UpdateAccessUrl(5, newUrl)).Returns(true);

            // Act
            Result result = _sut.UpdateAccessUrl(5, $"  {newUrl}  ");

            // Assert
            Assert.True(result.IsSuccess);
            _bookElecRepoMock.Verify(r => r.UpdateAccessUrl(5, newUrl), Times.Once);
        }

        [Fact]
        public void UpdateAccessUrl_WhenNewUrlIsDuplicate_ShouldFailWithDuplicateAccessUrl()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 5, workId: 10);
            const string takenUrl = "https://cdn2.library.edu/ebooks/other-book.pdf";
            _bookElecRepoMock.Setup(r => r.GetById(5)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.IsAccessUrlTaken(takenUrl, 5)).Returns(true);

            // Act
            Result result = _sut.UpdateAccessUrl(5, takenUrl);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ACCESS_URL", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.UpdateAccessUrl(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void UpdateAccessUrl_WhenUrlIsInvalid_ShouldFailWithoutDatabaseCalls()
        {
            // Act
            Result result = _sut.UpdateAccessUrl(5, "javascript:alert(1)");

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ACCESS_URL", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        // =========================================================================
        // DeleteManifestation Tests
        // =========================================================================

        [Fact]
        public void DeleteManifestation_WhenElecIdIsInvalid_ShouldReturnInvalidElecIdFailure()
        {
            // Act
            Result result = _sut.DeleteManifestation(0);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ELEC_ID", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.DeleteBookElec(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteManifestation_WhenNotFound_ShouldReturnNotFoundFailure()
        {
            // Arrange
            _bookElecRepoMock.Setup(r => r.GetById(88)).Returns((BookElecDTO?)null);

            // Act
            Result result = _sut.DeleteManifestation(88);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_ELEC_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void DeleteManifestation_WhenParentWorkIsInactive_ShouldRejectDeletion()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 8, workId: 10);
            _bookElecRepoMock.Setup(r => r.GetById(8)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, false));

            // Act
            Result result = _sut.DeleteManifestation(8);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.DeleteBookElec(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteManifestation_WhenValidAndParentWorkActive_ShouldDeleteSuccessfully()
        {
            // Arrange
            var existing = CreateValidBookElecDto(elecId: 8, workId: 10);
            _bookElecRepoMock.Setup(r => r.GetById(8)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.DeleteBookElec(8)).Returns(true);

            // Act
            Result result = _sut.DeleteManifestation(8);

            // Assert
            Assert.True(result.IsSuccess);
            _bookElecRepoMock.Verify(r => r.DeleteBookElec(8), Times.Once);
        }

        // =========================================================================
        // Reads, Snapshots & Digital Catalog Search Tests
        // =========================================================================

        [Fact]
        public void GetManifestationById_WhenFound_ShouldReturnSuccessWithDto()
        {
            // Arrange
            var expected = CreateValidBookElecDto(elecId: 3, workId: 10);
            _bookElecRepoMock.Setup(r => r.GetById(3)).Returns(expected);

            // Act
            Result<BookElecDTO> result = _sut.GetManifestationById(3);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(expected, result.Value);
        }

        [Fact]
        public void GetManifestationDetailsById_WhenFound_ShouldReturnSnapshot()
        {
            // Arrange
            var expected = new BookElecDetailsSnapshotDTO
            {
                ElecId = 3,
                WorkId = 10,
                Title = "Clean Code",
                FileFormat = "PDF",
                IsWorkActive = true
            };
            _bookElecRepoMock.Setup(r => r.GetBookElecWithWorkById(3)).Returns(expected);

            // Act
            Result<BookElecDetailsSnapshotDTO> result = _sut.GetManifestationDetailsById(3);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal("Clean Code", result.Value!.Title);
        }

        [Fact]
        public void GetManifestationByIsbn_WhenValid_ShouldNormalizeIsbnBeforeQuerying()
        {
            // Arrange
            var expected = CreateValidBookElecDto(elecId: 3, workId: 10);
            expected.Isbn = "0-306-40615-X";
            _bookElecRepoMock.Setup(r => r.GetByIsbn("0-306-40615-X")).Returns(expected);

            // Act
            Result<BookElecDTO> result = _sut.GetManifestationByIsbn("  0-306-40615-x  ");

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(expected, result.Value);
        }

        [Fact]
        public void GetManifestationsByWorkId_WhenWorkExists_ShouldReturnAllManifestations()
        {
            // Arrange
            var list = new List<BookElecDTO>
            {
                CreateValidBookElecDto(elecId: 1, workId: 10),
                new BookElecDTO
                {
                    ElecId = 2,
                    WorkId = 10,
                    Isbn = "978-0-13-235088-5",
                    FileFormat = "EPUB",
                    FileSizeMb = 4.2,
                    AccessUrl = "https://cdn.library.edu/ebooks/clean-code.epub"
                }
            };

            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.BookElec, true));
            _bookElecRepoMock.Setup(r => r.GetByWorkId(10)).Returns(list);

            // Act
            Result<IEnumerable<BookElecDTO>> result = _sut.GetManifestationsByWorkId(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Value!.Count());
        }

        [Fact]
        public void GetManifestationsByWorkId_WhenWorkNotFound_ShouldReturnWorkNotFoundFailure()
        {
            // Arrange
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(999))
                .Returns(((WorkContentType, bool)?)null);

            // Act
            Result<IEnumerable<BookElecDTO>> result = _sut.GetManifestationsByWorkId(999);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
            _bookElecRepoMock.Verify(r => r.GetByWorkId(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void SearchElectronicBooksCatalog_ShouldSanitizeSearchTermAndNormalizeFormat()
        {
            // Arrange
            var expected = new List<BookElecDetailsSnapshotDTO>
            {
                new BookElecDetailsSnapshotDTO { ElecId = 1, Title = "Clean Code", FileFormat = "PDF" }
            };

            _bookElecRepoMock.Setup(r => r.SearchElectronicBooksCatalog("Clean", "PDF", false, true))
                .Returns(expected);

            // Act
            var result = _sut.SearchElectronicBooksCatalog("  Clean  ", "  pdf  ", drmProtection: false, isWorkActive: true);

            // Assert
            Assert.Single(result);
            _bookElecRepoMock.Verify(r => r.SearchElectronicBooksCatalog("Clean", "PDF", false, true), Times.Once);
        }

        [Fact]
        public void GetManifestationCountByWorkId_WhenValid_ShouldReturnCount()
        {
            // Arrange
            _bookElecRepoMock.Setup(r => r.GetCountByWorkId(10)).Returns(2);

            // Act
            Result<int> result = _sut.GetManifestationCountByWorkId(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Value);
        }

        [Fact]
        public void HasManifestations_WhenValid_ShouldReturnBooleanResult()
        {
            // Arrange
            _bookElecRepoMock.Setup(r => r.HasManifestationsForWork(10)).Returns(true);

            // Act
            Result<bool> result = _sut.HasManifestations(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.True(result.Value);
        }
    }
}
