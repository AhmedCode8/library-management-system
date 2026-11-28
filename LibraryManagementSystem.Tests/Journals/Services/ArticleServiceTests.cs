using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class ArticleServiceTests
    {
        private readonly Mock<IWorkRepository> _workRepoMock;
        private readonly Mock<IWorkAuthorRepository> _workAuthorRepoMock;
        private readonly Mock<IJournalRepository> _journalRepoMock;
        private readonly Mock<IArticleRepository> _articleRepoMock;
        private readonly ArticleService _sut;

        public ArticleServiceTests()
        {
            _workRepoMock = new Mock<IWorkRepository>();
            _workAuthorRepoMock = new Mock<IWorkAuthorRepository>();
            _journalRepoMock = new Mock<IJournalRepository>();
            _articleRepoMock = new Mock<IArticleRepository>();

            _sut = new ArticleService(
                _workRepoMock.Object,
                _workAuthorRepoMock.Object,
                _journalRepoMock.Object,
                _articleRepoMock.Object);
        }

        private static ArticleDTO CreateValidArticleDto(int articleId = 0, int workId = 10, int journalId = 5)
        {
            return new ArticleDTO
            {
                ArticleId = articleId,
                WorkId = workId,
                JournalId = journalId,
                Volume = 12,
                Issue = 4,
                PagesRange = "105-128"
            };
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenAnyRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new ArticleService(null!, _workAuthorRepoMock.Object, _journalRepoMock.Object, _articleRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() =>
                new ArticleService(_workRepoMock.Object, null!, _journalRepoMock.Object, _articleRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() =>
                new ArticleService(_workRepoMock.Object, _workAuthorRepoMock.Object, null!, _articleRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() =>
                new ArticleService(_workRepoMock.Object, _workAuthorRepoMock.Object, _journalRepoMock.Object, null!));
        }

        // =========================================================================
        // OP-06: CreateArticle Tests (8-Station Pipeline & Exclusive Routing)
        // =========================================================================

        [Fact]
        public void CreateArticle_WhenDtoIsNull_ShouldFailWithoutTouchingAnyRepository()
        {
            // Act
            Result<int> result = _sut.CreateArticle(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
            _journalRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Theory]
        [InlineData(0, 5, 1, 1, "10-20", "ERR_INVALID_WORK_ID")]
        [InlineData(10, 0, 1, 1, "10-20", "ERR_INVALID_JOURNAL_ID")]
        [InlineData(10, 5, 0, 1, "10-20", "ERR_INVALID_VOLUME")]
        [InlineData(10, 5, 10001, 1, "10-20", "ERR_INVALID_VOLUME")]
        [InlineData(10, 5, 1, 0, "10-20", "ERR_INVALID_ISSUE")]
        [InlineData(10, 5, 1, -2, "10-20", "ERR_INVALID_ISSUE")]
        [InlineData(10, 5, 1, 1, "45-12", "ERR_INVALID_PAGES_RANGE")]
        [InlineData(10, 5, 1, 1, "0-10", "ERR_INVALID_PAGES_RANGE")]
        [InlineData(10, 5, 1, 1, "abc", "ERR_INVALID_PAGES_RANGE")]
        public void CreateArticle_WhenInMemoryValidationFails_ShouldRejectImmediatelyWithoutDbCalls(
            int workId, int journalId, int? volume, int? issue, string? pagesRange, string expectedErrorCode)
        {
            // Arrange
            var dto = new ArticleDTO
            {
                WorkId = workId,
                JournalId = journalId,
                Volume = volume,
                Issue = issue,
                PagesRange = pagesRange
            };

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
            _journalRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void CreateArticle_WhenParentWorkNotFound_ShouldFailWithWorkNotFound()
        {
            // Arrange
            var dto = CreateValidArticleDto(workId: 999);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(999))
                .Returns(((WorkContentType, bool)?)null);

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
            _journalRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void CreateArticle_WhenParentWorkIsInactive_ShouldFailWithWorkInactive()
        {
            // Arrange
            var dto = CreateValidArticleDto(workId: 10);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, false));

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Theory]
        [InlineData(WorkContentType.BookPrint)]
        [InlineData(WorkContentType.BookElec)]
        public void CreateArticle_WhenParentWorkIsNotArticle_ShouldStrictlyRejectWithContentTypeMismatch(
            WorkContentType wrongContentType)
        {
            // Arrange — OP-06 Exclusive Subtype Routing Guard
            var dto = CreateValidArticleDto(workId: 20);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(20))
                .Returns((wrongContentType, true));

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_CONTENT_TYPE_MISMATCH", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.HasAnyContributors(It.IsAny<int>()), Times.Never);
            _journalRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void CreateArticle_WhenParentWorkHasNoContributors_ShouldFailWithContributorsHardGateError()
        {
            // Arrange — OP-04 Contributors Hard Gate
            var dto = CreateValidArticleDto(workId: 10);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(false);

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_HAS_NO_CONTRIBUTORS", result.ErrorCode);
            _journalRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void CreateArticle_WhenTargetJournalDoesNotExist_ShouldFailWithJournalNotFound()
        {
            // Arrange
            var dto = CreateValidArticleDto(workId: 10, journalId: 77);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(true);
            _journalRepoMock.Setup(r => r.ExistsById(77)).Returns(false);

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_JOURNAL_NOT_FOUND", result.ErrorCode);
            _articleRepoMock.Verify(r => r.IsWorkAlreadyLinkedToJournal(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>()), Times.Never);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void CreateArticle_WhenWorkAlreadyLinkedToJournal_ShouldFailWithDuplicateLinkError()
        {
            // Arrange
            var dto = CreateValidArticleDto(workId: 10, journalId: 5);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(true);
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _articleRepoMock.Setup(r => r.IsWorkAlreadyLinkedToJournal(10, 5, null)).Returns(true);

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ARTICLE_JOURNAL_LINK", result.ErrorCode);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void CreateArticle_WhenValidWithUnsanitizedPagesRange_ShouldNormalizeAndReturnGeneratedId()
        {
            // Arrange
            var dto = new ArticleDTO
            {
                WorkId = 10,
                JournalId = 5,
                Volume = 7,
                Issue = 2,
                PagesRange = "  12 – 45  "
            };
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(true);
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _articleRepoMock.Setup(r => r.IsWorkAlreadyLinkedToJournal(10, 5, null)).Returns(false);
            _articleRepoMock.Setup(r => r.InsertArticle(It.Is<ArticleDTO>(a =>
                    a.WorkId == 10
                    && a.JournalId == 5
                    && a.Volume == 7
                    && a.Issue == 2
                    && a.PagesRange == "12-45")))
                .Returns(88);

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(88, result.Value);
            _articleRepoMock.Verify(r => r.InsertArticle(It.IsAny<ArticleDTO>()), Times.Once);
        }

        [Fact]
        public void CreateArticle_WhenOptionalBibliographicFieldsAreNull_ShouldSucceed()
        {
            // Arrange
            var dto = new ArticleDTO
            {
                WorkId = 10,
                JournalId = 5,
                Volume = null,
                Issue = null,
                PagesRange = "   "
            };
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(true);
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _articleRepoMock.Setup(r => r.IsWorkAlreadyLinkedToJournal(10, 5, null)).Returns(false);
            _articleRepoMock.Setup(r => r.InsertArticle(It.Is<ArticleDTO>(a =>
                    a.Volume == null && a.Issue == null && a.PagesRange == null)))
                .Returns(91);

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(91, result.Value);
        }

        [Fact]
        public void CreateArticle_WhenDatabaseInsertReturnsZero_ShouldFailWithDbInsertError()
        {
            // Arrange
            var dto = CreateValidArticleDto(workId: 10, journalId: 5);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(true);
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _articleRepoMock.Setup(r => r.IsWorkAlreadyLinkedToJournal(10, 5, null)).Returns(false);
            _articleRepoMock.Setup(r => r.InsertArticle(It.IsAny<ArticleDTO>())).Returns(0);

            // Act
            Result<int> result = _sut.CreateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        // =========================================================================
        // UpdateArticle Tests (8-Station Defensive Pipeline)
        // =========================================================================

        [Fact]
        public void UpdateArticle_WhenDtoIsNull_ShouldReturnNullDtoFailure()
        {
            // Act
            Result result = _sut.UpdateArticle(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void UpdateArticle_WhenArticleIdIsInvalid_ShouldFailWithoutTouchingDatabase(int invalidArticleId)
        {
            // Arrange
            var dto = CreateValidArticleDto(articleId: invalidArticleId);

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ARTICLE_ID", result.ErrorCode);
            _articleRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdateArticle_WhenWorkIdIsNegative_ShouldRejectInMemoryWithoutDbCalls()
        {
            // Arrange
            var dto = CreateValidArticleDto(articleId: 3, workId: -1);

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
            _articleRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdateArticle_WhenArticleNotFound_ShouldFailWithArticleNotFound()
        {
            // Arrange
            var dto = CreateValidArticleDto(articleId: 40, workId: 0);
            _articleRepoMock.Setup(r => r.GetById(40)).Returns((ArticleDTO?)null);

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_ARTICLE_NOT_FOUND", result.ErrorCode);
            _articleRepoMock.Verify(r => r.UpdateArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateArticle_WhenAttemptingToReassignParentWork_ShouldRejectWithReassignmentError()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            var dto = CreateValidArticleDto(articleId: 7, workId: 99, journalId: 5);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_REASSIGNMENT_NOT_ALLOWED", result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
            _articleRepoMock.Verify(r => r.UpdateArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateArticle_WhenParentWorkIsInactive_ShouldRejectWithWorkInactive()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            var dto = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, false));

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _articleRepoMock.Verify(r => r.UpdateArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateArticle_WhenTargetJournalNotFound_ShouldFailWithJournalNotFound()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            var dto = CreateValidArticleDto(articleId: 7, workId: 0, journalId: 88);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _journalRepoMock.Setup(r => r.ExistsById(88)).Returns(false);

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_JOURNAL_NOT_FOUND", result.ErrorCode);
            _articleRepoMock.Verify(r => r.UpdateArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateArticle_WhenTargetJournalAlreadyLinkedToSameWork_ShouldFailWithDuplicateLinkError()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            var dto = CreateValidArticleDto(articleId: 7, workId: 0, journalId: 9);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _journalRepoMock.Setup(r => r.ExistsById(9)).Returns(true);
            _articleRepoMock.Setup(r => r.IsWorkAlreadyLinkedToJournal(10, 9, 7)).Returns(true);

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ARTICLE_JOURNAL_LINK", result.ErrorCode);
            _articleRepoMock.Verify(r => r.UpdateArticle(It.IsAny<ArticleDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateArticle_WhenValidAndWorkIdOmitted_ShouldSanitizeAndSucceed()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            var dto = new ArticleDTO
            {
                ArticleId = 7,
                WorkId = 0, // omitted on update
                JournalId = 6,
                Volume = 15,
                Issue = 1,
                PagesRange = "  20 — 35  "
            };
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _journalRepoMock.Setup(r => r.ExistsById(6)).Returns(true);
            _articleRepoMock.Setup(r => r.IsWorkAlreadyLinkedToJournal(10, 6, 7)).Returns(false);
            _articleRepoMock.Setup(r => r.UpdateArticle(It.Is<ArticleDTO>(a =>
                    a.ArticleId == 7 && a.JournalId == 6 && a.Volume == 15 && a.Issue == 1 && a.PagesRange == "20-35")))
                .Returns(true);

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsSuccess);
            _articleRepoMock.Verify(r => r.UpdateArticle(It.IsAny<ArticleDTO>()), Times.Once);
        }

        [Fact]
        public void UpdateArticle_WhenDatabaseUpdateReturnsFalse_ShouldFailWithDbUpdateError()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            var dto = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _articleRepoMock.Setup(r => r.IsWorkAlreadyLinkedToJournal(10, 5, 7)).Returns(false);
            _articleRepoMock.Setup(r => r.UpdateArticle(It.IsAny<ArticleDTO>())).Returns(false);

            // Act
            Result result = _sut.UpdateArticle(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        // =========================================================================
        // DeleteArticle Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void DeleteArticle_WhenArticleIdIsInvalid_ShouldFailWithoutTouchingDatabase(int invalidId)
        {
            // Act
            Result result = _sut.DeleteArticle(invalidId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ARTICLE_ID", result.ErrorCode);
            _articleRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteArticle_WhenArticleNotFound_ShouldFailWithArticleNotFound()
        {
            // Arrange
            _articleRepoMock.Setup(r => r.GetById(55)).Returns((ArticleDTO?)null);

            // Act
            Result result = _sut.DeleteArticle(55);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_ARTICLE_NOT_FOUND", result.ErrorCode);
            _articleRepoMock.Verify(r => r.DeleteArticle(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteArticle_WhenParentWorkIsInactive_ShouldRejectWithWorkInactive()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, false));

            // Act
            Result result = _sut.DeleteArticle(7);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _articleRepoMock.Verify(r => r.DeleteArticle(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteArticle_WhenValidAndParentWorkActive_ShouldDeleteSuccessfully()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _articleRepoMock.Setup(r => r.DeleteArticle(7)).Returns(true);

            // Act
            Result result = _sut.DeleteArticle(7);

            // Assert
            Assert.True(result.IsSuccess);
            _articleRepoMock.Verify(r => r.DeleteArticle(7), Times.Once);
        }

        [Fact]
        public void DeleteArticle_WhenDatabaseDeleteReturnsFalse_ShouldFailWithDbDeleteError()
        {
            // Arrange
            var existing = CreateValidArticleDto(articleId: 7, workId: 10, journalId: 5);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(existing);
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                .Returns((WorkContentType.Article, true));
            _articleRepoMock.Setup(r => r.DeleteArticle(7)).Returns(false);

            // Act
            Result result = _sut.DeleteArticle(7);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_DELETE", result.ErrorCode);
        }

        // =========================================================================
        // Direct Reads, 3-Way Snapshots & Academic Catalog Search Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GetArticleById_WhenIdIsInvalid_ShouldFailWithoutDbCall(int invalidId)
        {
            // Act
            Result<ArticleDTO> result = _sut.GetArticleById(invalidId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ARTICLE_ID", result.ErrorCode);
            _articleRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetArticleById_WhenNotFound_ShouldFailWithArticleNotFound()
        {
            // Arrange
            _articleRepoMock.Setup(r => r.GetById(404)).Returns((ArticleDTO?)null);

            // Act
            Result<ArticleDTO> result = _sut.GetArticleById(404);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_ARTICLE_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetArticleById_WhenFound_ShouldReturnArticle()
        {
            // Arrange
            var expected = CreateValidArticleDto(articleId: 7);
            _articleRepoMock.Setup(r => r.GetById(7)).Returns(expected);

            // Act
            Result<ArticleDTO> result = _sut.GetArticleById(7);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void GetArticleDetailsById_WhenIdIsInvalid_ShouldFailWithoutDbCall(int invalidId)
        {
            // Act
            Result<ArticleDetailsSnapshotDTO> result = _sut.GetArticleDetailsById(invalidId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ARTICLE_ID", result.ErrorCode);
            _articleRepoMock.Verify(r => r.GetArticleDetailsById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetArticleDetailsById_WhenNotFound_ShouldFailWithArticleNotFound()
        {
            // Arrange
            _articleRepoMock.Setup(r => r.GetArticleDetailsById(404)).Returns((ArticleDetailsSnapshotDTO?)null);

            // Act
            Result<ArticleDetailsSnapshotDTO> result = _sut.GetArticleDetailsById(404);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_ARTICLE_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetArticleDetailsById_WhenFound_ShouldReturnSnapshot()
        {
            // Arrange
            var expected = new ArticleDetailsSnapshotDTO
            {
                ArticleId = 7,
                WorkId = 10,
                JournalId = 5,
                Title = "Quantum Computing Advances",
                JournalName = "Nature",
                Issn = "0028-0836",
                IsWorkActive = true
            };
            _articleRepoMock.Setup(r => r.GetArticleDetailsById(7)).Returns(expected);

            // Act
            Result<ArticleDetailsSnapshotDTO> result = _sut.GetArticleDetailsById(7);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GetArticlesByWorkId_WhenWorkIdIsInvalid_ShouldFailWithoutDbCall(int invalidWorkId)
        {
            // Act
            Result<IEnumerable<ArticleDTO>> result = _sut.GetArticlesByWorkId(invalidWorkId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetArticlesByWorkId_WhenWorkNotFound_ShouldFailWithWorkNotFound()
        {
            // Arrange
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(99)).Returns(((WorkContentType, bool)?)null);

            // Act
            Result<IEnumerable<ArticleDTO>> result = _sut.GetArticlesByWorkId(99);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
            _articleRepoMock.Verify(r => r.GetByWorkId(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetArticlesByWorkId_WhenWorkExists_ShouldReturnArticles()
        {
            // Arrange
            var expected = new List<ArticleDTO> { CreateValidArticleDto(articleId: 1, workId: 10) };
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.Article, true));
            _articleRepoMock.Setup(r => r.GetByWorkId(10)).Returns(expected);

            // Act
            Result<IEnumerable<ArticleDTO>> result = _sut.GetArticlesByWorkId(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GetArticlesByJournalId_WhenJournalIdIsInvalid_ShouldFailWithoutDbCall(int invalidJournalId)
        {
            // Act
            Result<IEnumerable<ArticleDetailsSnapshotDTO>> result = _sut.GetArticlesByJournalId(invalidJournalId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_JOURNAL_ID", result.ErrorCode);
            _journalRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetArticlesByJournalId_WhenJournalNotFound_ShouldFailWithJournalNotFound()
        {
            // Arrange
            _journalRepoMock.Setup(r => r.ExistsById(88)).Returns(false);

            // Act
            Result<IEnumerable<ArticleDetailsSnapshotDTO>> result = _sut.GetArticlesByJournalId(88);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_JOURNAL_NOT_FOUND", result.ErrorCode);
            _articleRepoMock.Verify(r => r.GetArticlesByJournalId(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void GetArticlesByJournalId_WhenJournalExists_ShouldDelegateActiveFilterAndReturnSnapshots(bool activeWorksOnly)
        {
            // Arrange
            var expected = new List<ArticleDetailsSnapshotDTO> { new() { ArticleId = 1, JournalId = 5 } };
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _articleRepoMock.Setup(r => r.GetArticlesByJournalId(5, activeWorksOnly)).Returns(expected);

            // Act
            Result<IEnumerable<ArticleDetailsSnapshotDTO>> result = _sut.GetArticlesByJournalId(5, activeWorksOnly);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            _articleRepoMock.Verify(r => r.GetArticlesByJournalId(5, activeWorksOnly), Times.Once);
        }

        [Theory]
        [InlineData("  Quantum  ", "Quantum", 5, true)]
        [InlineData("   ", null, null, false)]
        [InlineData(null, null, null, null)]
        public void SearchArticlesCatalog_ShouldSanitizeSearchTermAndForwardFilters(
            string? rawTerm, string? expectedTerm, int? journalId, bool? isWorkActive)
        {
            // Arrange
            var expected = new List<ArticleDetailsSnapshotDTO> { new() { ArticleId = 1 } };
            _articleRepoMock.Setup(r => r.SearchArticlesCatalog(expectedTerm, journalId, isWorkActive))
                .Returns(expected);

            // Act
            IEnumerable<ArticleDetailsSnapshotDTO> results = _sut.SearchArticlesCatalog(rawTerm, journalId, isWorkActive);

            // Assert
            Assert.Same(expected, results);
            _articleRepoMock.Verify(r => r.SearchArticlesCatalog(expectedTerm, journalId, isWorkActive), Times.Once);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void SearchArticlesCatalog_WhenJournalIdFilterIsNonPositive_ShouldReturnEmptyWithoutDbCall(int invalidJournalId)
        {
            // Act
            IEnumerable<ArticleDetailsSnapshotDTO> results = _sut.SearchArticlesCatalog("AI", invalidJournalId, true);

            // Assert
            Assert.Empty(results);
            _articleRepoMock.Verify(
                r => r.SearchArticlesCatalog(It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<bool?>()),
                Times.Never);
        }

        // =========================================================================
        // Work-Level Guards Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GetArticleCountByWorkId_WhenWorkIdIsInvalid_ShouldFailWithoutDbCall(int invalidWorkId)
        {
            // Act
            Result<int> result = _sut.GetArticleCountByWorkId(invalidWorkId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
            _articleRepoMock.Verify(r => r.GetCountByWorkId(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetArticleCountByWorkId_WhenWorkIdIsValid_ShouldReturnCount()
        {
            // Arrange
            _articleRepoMock.Setup(r => r.GetCountByWorkId(10)).Returns(3);

            // Act
            Result<int> result = _sut.GetArticleCountByWorkId(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(3, result.Value);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void HasArticles_WhenWorkIdIsInvalid_ShouldFailWithoutDbCall(int invalidWorkId)
        {
            // Act
            Result<bool> result = _sut.HasArticles(invalidWorkId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
            _articleRepoMock.Verify(r => r.HasArticlesForWork(It.IsAny<int>()), Times.Never);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void HasArticles_WhenWorkIdIsValid_ShouldReturnRepositoryFlag(bool hasArticles)
        {
            // Arrange
            _articleRepoMock.Setup(r => r.HasArticlesForWork(10)).Returns(hasArticles);

            // Act
            Result<bool> result = _sut.HasArticles(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(hasArticles, result.Value);
        }
    }
}
