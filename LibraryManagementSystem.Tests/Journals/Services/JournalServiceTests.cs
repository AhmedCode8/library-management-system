using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class JournalServiceTests
    {
        private readonly Mock<IJournalRepository> _journalRepoMock;
        private readonly JournalService _sut;

        public JournalServiceTests()
        {
            _journalRepoMock = new Mock<IJournalRepository>();
            _sut = new JournalService(_journalRepoMock.Object);
        }

        private static JournalDTO CreateValidJournalDto(int journalId = 0)
        {
            return new JournalDTO
            {
                JournalId = journalId,
                JournalName = "Nature Communications",
                Issn = "2041-1723"
            };
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenJournalRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new JournalService(null!));
        }

        // =========================================================================
        // CreateJournal Tests
        // =========================================================================

        [Fact]
        public void CreateJournal_WhenDtoIsNull_ShouldFailWithoutTouchingDatabase()
        {
            // Act
            Result<int> result = _sut.CreateJournal(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _journalRepoMock.Verify(r => r.IsIssnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _journalRepoMock.Verify(r => r.IsJournalNameTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _journalRepoMock.Verify(r => r.InsertJournal(It.IsAny<JournalDTO>()), Times.Never);
        }

        [Theory]
        [InlineData("   ", "2041-1723", "ERR_INVALID_JOURNAL_NAME")]
        [InlineData("Nature", "INVALID-ISSN", "ERR_INVALID_ISSN")]
        public void CreateJournal_WhenInMemoryValidationFails_ShouldRejectImmediatelyWithoutDbCalls(
            string journalName, string issn, string expectedErrorCode)
        {
            // Arrange
            var dto = new JournalDTO { JournalName = journalName, Issn = issn };

            // Act
            Result<int> result = _sut.CreateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _journalRepoMock.Verify(r => r.IsIssnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _journalRepoMock.Verify(r => r.IsJournalNameTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _journalRepoMock.Verify(r => r.InsertJournal(It.IsAny<JournalDTO>()), Times.Never);
        }

        [Fact]
        public void CreateJournal_WhenIssnIsAlreadyTaken_ShouldFailWithDuplicateIssn()
        {
            // Arrange
            var dto = CreateValidJournalDto();
            _journalRepoMock.Setup(r => r.IsIssnTaken("2041-1723", null)).Returns(true);

            // Act
            Result<int> result = _sut.CreateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ISSN", result.ErrorCode);
            _journalRepoMock.Verify(r => r.IsJournalNameTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _journalRepoMock.Verify(r => r.InsertJournal(It.IsAny<JournalDTO>()), Times.Never);
        }

        [Fact]
        public void CreateJournal_WhenJournalNameIsAlreadyTaken_ShouldFailWithDuplicateJournalName()
        {
            // Arrange
            var dto = CreateValidJournalDto();
            _journalRepoMock.Setup(r => r.IsIssnTaken("2041-1723", null)).Returns(false);
            _journalRepoMock.Setup(r => r.IsJournalNameTaken("Nature Communications", null)).Returns(true);

            // Act
            Result<int> result = _sut.CreateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_JOURNAL_NAME", result.ErrorCode);
            _journalRepoMock.Verify(r => r.InsertJournal(It.IsAny<JournalDTO>()), Times.Never);
        }

        [Fact]
        public void CreateJournal_WhenIssnIsNullOrWhitespace_ShouldSkipIssnCheckAndSucceed()
        {
            // Arrange
            var dto = new JournalDTO
            {
                JournalName = "  Local University Research Review  ",
                Issn = "   "
            };
            _journalRepoMock.Setup(r => r.IsJournalNameTaken("Local University Research Review", null)).Returns(false);
            _journalRepoMock.Setup(r => r.InsertJournal(It.Is<JournalDTO>(j =>
                    j.JournalName == "Local University Research Review" && j.Issn == null)))
                .Returns(12);

            // Act
            Result<int> result = _sut.CreateJournal(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(12, result.Value);
            _journalRepoMock.Verify(r => r.IsIssnTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _journalRepoMock.Verify(r => r.InsertJournal(It.IsAny<JournalDTO>()), Times.Once);
        }

        [Fact]
        public void CreateJournal_WhenValidWithUnsanitizedInputs_ShouldNormalizeAndReturnGeneratedId()
        {
            // Arrange
            var dto = new JournalDTO
            {
                JournalName = "  ACM Computing Surveys  ",
                Issn = "  0360-030x  "
            };
            _journalRepoMock.Setup(r => r.IsIssnTaken("0360-030X", null)).Returns(false);
            _journalRepoMock.Setup(r => r.IsJournalNameTaken("ACM Computing Surveys", null)).Returns(false);
            _journalRepoMock.Setup(r => r.InsertJournal(It.Is<JournalDTO>(j =>
                    j.JournalName == "ACM Computing Surveys" && j.Issn == "0360-030X")))
                .Returns(25);

            // Act
            Result<int> result = _sut.CreateJournal(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(25, result.Value);
            _journalRepoMock.Verify(r => r.InsertJournal(It.IsAny<JournalDTO>()), Times.Once);
        }

        [Fact]
        public void CreateJournal_WhenDatabaseInsertReturnsZero_ShouldFailWithDbInsertError()
        {
            // Arrange
            var dto = CreateValidJournalDto();
            _journalRepoMock.Setup(r => r.IsIssnTaken("2041-1723", null)).Returns(false);
            _journalRepoMock.Setup(r => r.IsJournalNameTaken("Nature Communications", null)).Returns(false);
            _journalRepoMock.Setup(r => r.InsertJournal(It.IsAny<JournalDTO>())).Returns(0);

            // Act
            Result<int> result = _sut.CreateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        // =========================================================================
        // UpdateJournal Tests
        // =========================================================================

        [Fact]
        public void UpdateJournal_WhenDtoIsNull_ShouldReturnNullDtoFailure()
        {
            // Act
            Result result = _sut.UpdateJournal(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void UpdateJournal_WhenJournalIdIsInvalid_ShouldFailWithoutTouchingDatabase(int invalidId)
        {
            // Arrange
            var dto = CreateValidJournalDto(journalId: invalidId);

            // Act
            Result result = _sut.UpdateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_JOURNAL_ID", result.ErrorCode);
            _journalRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdateJournal_WhenJournalNotFound_ShouldFailWithJournalNotFound()
        {
            // Arrange
            var dto = CreateValidJournalDto(journalId: 40);
            _journalRepoMock.Setup(r => r.ExistsById(40)).Returns(false);

            // Act
            Result result = _sut.UpdateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_JOURNAL_NOT_FOUND", result.ErrorCode);
            _journalRepoMock.Verify(r => r.UpdateJournal(It.IsAny<JournalDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateJournal_WhenIssnIsTakenByAnotherJournal_ShouldFailWithDuplicateIssn()
        {
            // Arrange
            var dto = CreateValidJournalDto(journalId: 5);
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _journalRepoMock.Setup(r => r.IsIssnTaken("2041-1723", 5)).Returns(true);

            // Act
            Result result = _sut.UpdateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_ISSN", result.ErrorCode);
            _journalRepoMock.Verify(r => r.UpdateJournal(It.IsAny<JournalDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateJournal_WhenJournalNameIsTakenByAnotherJournal_ShouldFailWithDuplicateJournalName()
        {
            // Arrange
            var dto = CreateValidJournalDto(journalId: 5);
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _journalRepoMock.Setup(r => r.IsIssnTaken("2041-1723", 5)).Returns(false);
            _journalRepoMock.Setup(r => r.IsJournalNameTaken("Nature Communications", 5)).Returns(true);

            // Act
            Result result = _sut.UpdateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_JOURNAL_NAME", result.ErrorCode);
            _journalRepoMock.Verify(r => r.UpdateJournal(It.IsAny<JournalDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateJournal_WhenValidWithUnsanitizedInputs_ShouldNormalizeAndSucceed()
        {
            // Arrange
            var dto = new JournalDTO
            {
                JournalId = 5,
                JournalName = "  Nature Reviews  ",
                Issn = "  1471-005x  "
            };
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _journalRepoMock.Setup(r => r.IsIssnTaken("1471-005X", 5)).Returns(false);
            _journalRepoMock.Setup(r => r.IsJournalNameTaken("Nature Reviews", 5)).Returns(false);
            _journalRepoMock.Setup(r => r.UpdateJournal(It.Is<JournalDTO>(j =>
                    j.JournalId == 5 && j.JournalName == "Nature Reviews" && j.Issn == "1471-005X")))
                .Returns(true);

            // Act
            Result result = _sut.UpdateJournal(dto);

            // Assert
            Assert.True(result.IsSuccess);
            _journalRepoMock.Verify(r => r.UpdateJournal(It.IsAny<JournalDTO>()), Times.Once);
        }

        [Fact]
        public void UpdateJournal_WhenDatabaseUpdateReturnsFalse_ShouldFailWithDbUpdateError()
        {
            // Arrange
            var dto = CreateValidJournalDto(journalId: 5);
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _journalRepoMock.Setup(r => r.IsIssnTaken("2041-1723", 5)).Returns(false);
            _journalRepoMock.Setup(r => r.IsJournalNameTaken("Nature Communications", 5)).Returns(false);
            _journalRepoMock.Setup(r => r.UpdateJournal(It.IsAny<JournalDTO>())).Returns(false);

            // Act
            Result result = _sut.UpdateJournal(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        // =========================================================================
        // DeleteJournal Tests (Guarded Delete)
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-7)]
        public void DeleteJournal_WhenJournalIdIsInvalid_ShouldFailWithoutTouchingDatabase(int invalidId)
        {
            // Act
            Result result = _sut.DeleteJournal(invalidId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_JOURNAL_ID", result.ErrorCode);
            _journalRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteJournal_WhenJournalNotFound_ShouldFailWithJournalNotFound()
        {
            // Arrange
            _journalRepoMock.Setup(r => r.ExistsById(99)).Returns(false);

            // Act
            Result result = _sut.DeleteJournal(99);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_JOURNAL_NOT_FOUND", result.ErrorCode);
            _journalRepoMock.Verify(r => r.HasLinkedArticles(It.IsAny<int>()), Times.Never);
            _journalRepoMock.Verify(r => r.DeleteJournal(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteJournal_WhenJournalHasLinkedArticles_ShouldStrictlyBlockWithReferentialGuardError()
        {
            // Arrange
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _journalRepoMock.Setup(r => r.HasLinkedArticles(5)).Returns(true);

            // Act
            Result result = _sut.DeleteJournal(5);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_JOURNAL_HAS_LINKED_ARTICLES", result.ErrorCode);
            _journalRepoMock.Verify(r => r.DeleteJournal(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeleteJournal_WhenJournalExistsAndHasNoLinkedArticles_ShouldDeleteSuccessfully()
        {
            // Arrange
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _journalRepoMock.Setup(r => r.HasLinkedArticles(5)).Returns(false);
            _journalRepoMock.Setup(r => r.DeleteJournal(5)).Returns(true);

            // Act
            Result result = _sut.DeleteJournal(5);

            // Assert
            Assert.True(result.IsSuccess);
            _journalRepoMock.Verify(r => r.DeleteJournal(5), Times.Once);
        }

        [Fact]
        public void DeleteJournal_WhenDatabaseDeleteReturnsFalse_ShouldFailWithDbDeleteError()
        {
            // Arrange
            _journalRepoMock.Setup(r => r.ExistsById(5)).Returns(true);
            _journalRepoMock.Setup(r => r.HasLinkedArticles(5)).Returns(false);
            _journalRepoMock.Setup(r => r.DeleteJournal(5)).Returns(false);

            // Act
            Result result = _sut.DeleteJournal(5);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_DELETE", result.ErrorCode);
        }

        // =========================================================================
        // Direct Reads & Catalog Lookups Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GetJournalById_WhenIdIsInvalid_ShouldFailWithoutTouchingDatabase(int invalidId)
        {
            // Act
            Result<JournalDTO> result = _sut.GetJournalById(invalidId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_JOURNAL_ID", result.ErrorCode);
            _journalRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetJournalById_WhenNotFound_ShouldFailWithJournalNotFound()
        {
            // Arrange
            _journalRepoMock.Setup(r => r.GetById(44)).Returns((JournalDTO?)null);

            // Act
            Result<JournalDTO> result = _sut.GetJournalById(44);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_JOURNAL_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetJournalById_WhenFound_ShouldReturnJournal()
        {
            // Arrange
            var expected = CreateValidJournalDto(journalId: 5);
            _journalRepoMock.Setup(r => r.GetById(5)).Returns(expected);

            // Act
            Result<JournalDTO> result = _sut.GetJournalById(5);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("INVALID")]
        public void GetJournalByIssn_WhenIssnIsInvalid_ShouldFailWithoutTouchingDatabase(string? invalidIssn)
        {
            // Act
            Result<JournalDTO> result = _sut.GetJournalByIssn(invalidIssn!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ISSN", result.ErrorCode);
            _journalRepoMock.Verify(r => r.GetByIssn(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void GetJournalByIssn_WhenValidUnsanitizedIssnFound_ShouldNormalizeAndReturnJournal()
        {
            // Arrange
            var expected = new JournalDTO { JournalId = 3, JournalName = "Science", Issn = "0036-807X" };
            _journalRepoMock.Setup(r => r.GetByIssn("0036-807X")).Returns(expected);

            // Act
            Result<JournalDTO> result = _sut.GetJournalByIssn("  0036-807x  ");

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            _journalRepoMock.Verify(r => r.GetByIssn("0036-807X"), Times.Once);
        }

        [Fact]
        public void GetJournalByIssn_WhenNotFound_ShouldFailWithJournalNotFound()
        {
            // Arrange
            _journalRepoMock.Setup(r => r.GetByIssn("2041-1723")).Returns((JournalDTO?)null);

            // Act
            Result<JournalDTO> result = _sut.GetJournalByIssn("2041-1723");

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_JOURNAL_NOT_FOUND", result.ErrorCode);
        }

        [Theory]
        [InlineData("  Nature  ", "Nature")]
        [InlineData("   ", null)]
        [InlineData(null, null)]
        public void SearchJournals_ShouldSanitizeSearchTermAndDelegateToRepository(string? rawTerm, string? expectedTerm)
        {
            // Arrange
            var expectedList = new List<JournalDTO> { CreateValidJournalDto(journalId: 1) };
            _journalRepoMock.Setup(r => r.SearchJournals(expectedTerm)).Returns(expectedList);

            // Act
            IEnumerable<JournalDTO> results = _sut.SearchJournals(rawTerm);

            // Assert
            Assert.Same(expectedList, results);
            _journalRepoMock.Verify(r => r.SearchJournals(expectedTerm), Times.Once);
        }

        [Fact]
        public void GetAllJournals_ShouldDelegateToRepository()
        {
            // Arrange
            var expectedList = new List<JournalDTO> { CreateValidJournalDto(journalId: 1) };
            _journalRepoMock.Setup(r => r.GetAllJournals()).Returns(expectedList);

            // Act
            IEnumerable<JournalDTO> results = _sut.GetAllJournals();

            // Assert
            Assert.Same(expectedList, results);
            _journalRepoMock.Verify(r => r.GetAllJournals(), Times.Once);
        }
    }
}
