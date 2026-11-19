using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.Cataloging;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class WorkAuthorServiceTests
    {
        private readonly Mock<IWorkRepository> _workRepoMock;
        private readonly Mock<IAuthorRepository> _authorRepoMock;
        private readonly Mock<IWorkAuthorRepository> _workAuthorRepoMock;
        private readonly WorkAuthorService _sut;

        public WorkAuthorServiceTests()
        {
            _workRepoMock = new Mock<IWorkRepository>();
            _authorRepoMock = new Mock<IAuthorRepository>();
            _workAuthorRepoMock = new Mock<IWorkAuthorRepository>();

            _sut = new WorkAuthorService(
                _workRepoMock.Object,
                _authorRepoMock.Object,
                _workAuthorRepoMock.Object);
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenWorkRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new WorkAuthorService(null!, _authorRepoMock.Object, _workAuthorRepoMock.Object));
        }

        [Fact]
        public void Constructor_WhenAuthorRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new WorkAuthorService(_workRepoMock.Object, null!, _workAuthorRepoMock.Object));
        }

        [Fact]
        public void Constructor_WhenWorkAuthorRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new WorkAuthorService(_workRepoMock.Object, _authorRepoMock.Object, null!));
        }

        // =========================================================================
        // OP-04: AssignContributor Tests (6-Station Pipeline & Multi-Role Support)
        // =========================================================================

        [Fact]
        public void AssignContributor_WhenDtoIsNull_ShouldReturnFailureWithoutCallingAnyRepository()
        {
            // Act
            Result result = _sut.AssignContributor(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _workRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
            _authorRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.InsertWorkAuthor(It.IsAny<WorkAuthorDTO>()), Times.Never);
        }

        [Theory]
        [InlineData(0, 5, "Author", "ERR_INVALID_WORK_ID")]
        [InlineData(10, 0, "Author", "ERR_INVALID_AUTHOR_ID")]
        [InlineData(10, 5, "   ", "ERR_INVALID_ROLE")]
        public void AssignContributor_WhenValidationFails_ShouldReturnFailureWithoutCallingDatabase(
            int workId, int authorId, string role, string expectedErrorCode)
        {
            // Arrange
            var dto = new WorkAuthorDTO { WorkId = workId, AuthorId = authorId, Role = role };

            // Act
            Result result = _sut.AssignContributor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _workRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
            _authorRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.ExistsAssignment(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.InsertWorkAuthor(It.IsAny<WorkAuthorDTO>()), Times.Never);
        }

        [Fact]
        public void AssignContributor_WhenWorkDoesNotExistOrIsInactive_ShouldFailAtStation3()
        {
            // Arrange
            var dto = new WorkAuthorDTO { WorkId = 10, AuthorId = 5, Role = "Author" };
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(false);

            // Act
            Result result = _sut.AssignContributor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND_OR_INACTIVE", result.ErrorCode);
            _authorRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.InsertWorkAuthor(It.IsAny<WorkAuthorDTO>()), Times.Never);
        }

        [Fact]
        public void AssignContributor_WhenAuthorDoesNotExistOrIsInactive_ShouldFailAtStation4()
        {
            // Arrange
            var dto = new WorkAuthorDTO { WorkId = 10, AuthorId = 5, Role = "Author" };
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _authorRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(false);

            // Act
            Result result = _sut.AssignContributor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_AUTHOR_NOT_FOUND_OR_INACTIVE", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.ExistsAssignment(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.InsertWorkAuthor(It.IsAny<WorkAuthorDTO>()), Times.Never);
        }

        [Fact]
        public void AssignContributor_WhenExactTripletAlreadyExists_ShouldFailAtStation5()
        {
            // Arrange
            var dto = new WorkAuthorDTO { WorkId = 10, AuthorId = 5, Role = "  مؤلف   مشارك  " };
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _authorRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "مؤلف مشارك")).Returns(true);

            // Act
            Result result = _sut.AssignContributor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_CONTRIBUTOR_ROLE", result.ErrorCode);
            Assert.Equal("مؤلف مشارك", dto.Role);
            _workAuthorRepoMock.Verify(r => r.ExistsAssignment(10, 5, "مؤلف مشارك"), Times.Once);
            _workAuthorRepoMock.Verify(r => r.InsertWorkAuthor(It.IsAny<WorkAuthorDTO>()), Times.Never);
        }

        [Fact]
        public void AssignContributor_WhenDatabaseInsertReturnsFalse_ShouldReturnDbInsertError()
        {
            // Arrange
            var dto = new WorkAuthorDTO { WorkId = 10, AuthorId = 5, Role = "Author" };
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _authorRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Author")).Returns(false);
            _workAuthorRepoMock.Setup(r => r.InsertWorkAuthor(dto)).Returns(false);

            // Act
            Result result = _sut.AssignContributor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        [Fact]
        public void AssignContributor_WhenValid_ShouldNormalizeRoleAndInsertSuccessfully()
        {
            // Arrange
            var dto = new WorkAuthorDTO { WorkId = 10, AuthorId = 5, Role = "  Lead   Editor  " };
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _authorRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Lead Editor")).Returns(false);
            _workAuthorRepoMock.Setup(r => r.InsertWorkAuthor(dto)).Returns(true);

            // Act
            Result result = _sut.AssignContributor(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal("Lead Editor", dto.Role);
            _workAuthorRepoMock.Verify(r => r.InsertWorkAuthor(It.Is<WorkAuthorDTO>(d =>
                d.WorkId == 10 && d.AuthorId == 5 && d.Role == "Lead Editor")), Times.Once);
        }

        [Fact]
        public void AssignContributor_WhenSameAuthorAssignedMultipleDistinctRolesOnSameWork_ShouldAllowBoth()
        {
            // Arrange (OP-04 Core Rule: same (WorkId, AuthorId) with distinct roles)
            var assignedTriplets = new HashSet<(int WorkId, int AuthorId, string Role)>();

            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _authorRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(true);
            _workAuthorRepoMock
                .Setup(r => r.ExistsAssignment(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()))
                .Returns((int w, int a, string role) => assignedTriplets.Contains((w, a, role)));
            _workAuthorRepoMock
                .Setup(r => r.InsertWorkAuthor(It.IsAny<WorkAuthorDTO>()))
                .Returns((WorkAuthorDTO d) => assignedTriplets.Add((d.WorkId, d.AuthorId, d.Role)));

            var firstRole = new WorkAuthorDTO { WorkId = 10, AuthorId = 5, Role = "مؤلف" };
            var secondRole = new WorkAuthorDTO { WorkId = 10, AuthorId = 5, Role = "محقق" };
            var duplicateSecondRoleWithSpaces = new WorkAuthorDTO { WorkId = 10, AuthorId = 5, Role = "  محقق  " };

            // Act
            Result firstResult = _sut.AssignContributor(firstRole);
            Result secondResult = _sut.AssignContributor(secondRole);
            Result duplicateResult = _sut.AssignContributor(duplicateSecondRoleWithSpaces);

            // Assert
            Assert.True(firstResult.IsSuccess);
            Assert.True(secondResult.IsSuccess);
            Assert.True(duplicateResult.IsFailure);
            Assert.Equal("ERR_DUPLICATE_CONTRIBUTOR_ROLE", duplicateResult.ErrorCode);
            Assert.Equal(2, assignedTriplets.Count);
        }

        // =========================================================================
        // RemoveContributor Tests
        // =========================================================================

        [Theory]
        [InlineData(0, 5, "Author", "ERR_INVALID_WORK_ID")]
        [InlineData(10, 0, "Author", "ERR_INVALID_AUTHOR_ID")]
        [InlineData(10, 5, "   ", "ERR_INVALID_ROLE")]
        public void RemoveContributor_WhenInputIsInvalid_ShouldReturnFailureWithoutCallingDatabase(
            int workId, int authorId, string role, string expectedErrorCode)
        {
            // Act
            Result result = _sut.RemoveContributor(workId, authorId, role);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.ExistsAssignment(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
            _workAuthorRepoMock.Verify(r => r.DeleteWorkAuthor(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void RemoveContributor_WhenAssignmentDoesNotExist_ShouldReturnNotFoundError()
        {
            // Arrange
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Translator")).Returns(false);

            // Act
            Result result = _sut.RemoveContributor(10, 5, "  Translator  ");

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_ASSIGNMENT_NOT_FOUND", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.DeleteWorkAuthor(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void RemoveContributor_WhenDatabaseDeleteFails_ShouldReturnDbDeleteError()
        {
            // Arrange
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Translator")).Returns(true);
            _workAuthorRepoMock.Setup(r => r.DeleteWorkAuthor(10, 5, "Translator")).Returns(false);

            // Act
            Result result = _sut.RemoveContributor(10, 5, "Translator");

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_DELETE", result.ErrorCode);
        }

        [Fact]
        public void RemoveContributor_WhenAssignmentExists_ShouldNormalizeRoleAndDeleteSuccessfully()
        {
            // Arrange
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Co Author")).Returns(true);
            _workAuthorRepoMock.Setup(r => r.DeleteWorkAuthor(10, 5, "Co Author")).Returns(true);

            // Act
            Result result = _sut.RemoveContributor(10, 5, "  Co   Author  ");

            // Assert
            Assert.True(result.IsSuccess);
            _workAuthorRepoMock.Verify(r => r.DeleteWorkAuthor(10, 5, "Co Author"), Times.Once);
        }

        // =========================================================================
        // UpdateContributorRole Tests
        // =========================================================================

        [Theory]
        [InlineData(0, 5, "Author", "Editor", "ERR_INVALID_WORK_ID")]
        [InlineData(10, 0, "Author", "Editor", "ERR_INVALID_AUTHOR_ID")]
        [InlineData(10, 5, "  ", "Editor", "ERR_INVALID_ROLE")]
        [InlineData(10, 5, "Author", "  ", "ERR_INVALID_ROLE")]
        public void UpdateContributorRole_WhenInputIsInvalid_ShouldReturnFailureWithoutCallingDatabase(
            int workId, int authorId, string oldRole, string newRole, string expectedErrorCode)
        {
            // Act
            Result result = _sut.UpdateContributorRole(workId, authorId, oldRole, newRole);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _workRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdateContributorRole_WhenWorkIsInactiveOrMissing_ShouldReturnFailure()
        {
            // Arrange
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(false);

            // Act
            Result result = _sut.UpdateContributorRole(10, 5, "Author", "Editor");

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND_OR_INACTIVE", result.ErrorCode);
        }

        [Fact]
        public void UpdateContributorRole_WhenOldAssignmentDoesNotExist_ShouldReturnNotFoundError()
        {
            // Arrange
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Author")).Returns(false);

            // Act
            Result result = _sut.UpdateContributorRole(10, 5, "Author", "Editor");

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_ASSIGNMENT_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void UpdateContributorRole_WhenNormalizedRolesAreIdentical_ShouldReturnSuccessWithoutUpdatingDatabase()
        {
            // Arrange
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Lead Author")).Returns(true);

            // Act
            Result result = _sut.UpdateContributorRole(10, 5, "Lead Author", "  Lead   Author  ");

            // Assert
            Assert.True(result.IsSuccess);
            _workAuthorRepoMock.Verify(r => r.UpdateContributorRole(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void UpdateContributorRole_WhenTargetRoleAlreadyExists_ShouldReturnDuplicateError()
        {
            // Arrange
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Author")).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Editor")).Returns(true);

            // Act
            Result result = _sut.UpdateContributorRole(10, 5, "Author", "Editor");

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_CONTRIBUTOR_ROLE", result.ErrorCode);
            _workAuthorRepoMock.Verify(r => r.UpdateContributorRole(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void UpdateContributorRole_WhenChangingCaseOnly_ShouldNotTriggerFalseDuplicateAndShouldUpdate()
        {
            // Arrange
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "author")).Returns(true);
            _workAuthorRepoMock.Setup(r => r.UpdateContributorRole(10, 5, "author", "Author")).Returns(true);

            // Act
            Result result = _sut.UpdateContributorRole(10, 5, "author", "Author");

            // Assert
            Assert.True(result.IsSuccess);
            _workAuthorRepoMock.Verify(r => r.ExistsAssignment(10, 5, "Author"), Times.Never);
            _workAuthorRepoMock.Verify(r => r.UpdateContributorRole(10, 5, "author", "Author"), Times.Once);
        }

        [Fact]
        public void UpdateContributorRole_WhenValidDistinctRole_ShouldUpdateAndReturnSuccess()
        {
            // Arrange
            _workRepoMock.Setup(r => r.ExistsAndIsActive(10)).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Translator")).Returns(true);
            _workAuthorRepoMock.Setup(r => r.ExistsAssignment(10, 5, "Senior Editor")).Returns(false);
            _workAuthorRepoMock.Setup(r => r.UpdateContributorRole(10, 5, "Translator", "Senior Editor")).Returns(true);

            // Act
            Result result = _sut.UpdateContributorRole(10, 5, "  Translator ", "  Senior   Editor ");

            // Assert
            Assert.True(result.IsSuccess);
            _workAuthorRepoMock.Verify(r => r.UpdateContributorRole(10, 5, "Translator", "Senior Editor"), Times.Once);
        }

        // =========================================================================
        // Snapshot Reads, Lookups & Integrity Guards Tests
        // =========================================================================

        [Fact]
        public void GetWorkContributors_WhenWorkIdIsInvalid_ShouldReturnFailure()
        {
            // Act
            Result<IEnumerable<WorkContributorSnapshotDTO>> result = _sut.GetWorkContributors(0);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
        }

        [Fact]
        public void GetWorkContributors_WhenWorkDoesNotExist_ShouldReturnNotFoundError()
        {
            // Arrange
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns(((WorkContentType, bool)?)null);

            // Act
            Result<IEnumerable<WorkContributorSnapshotDTO>> result = _sut.GetWorkContributors(10);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetWorkContributors_WhenWorkExists_ShouldReturnContributorSnapshots()
        {
            // Arrange
            var expected = new List<WorkContributorSnapshotDTO>
            {
                new WorkContributorSnapshotDTO { WorkId = 10, AuthorId = 5, AuthorFullName = "Robert C. Martin", Role = "Author", IsAuthorActive = true }
            };
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _workAuthorRepoMock.Setup(r => r.GetContributorsByWorkId(10)).Returns(expected);

            // Act
            Result<IEnumerable<WorkContributorSnapshotDTO>> result = _sut.GetWorkContributors(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Fact]
        public void GetAuthorWorks_WhenAuthorIdIsInvalid_ShouldReturnFailure()
        {
            // Act
            Result<IEnumerable<AuthorWorkSnapshotDTO>> result = _sut.GetAuthorWorks(-1);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_AUTHOR_ID", result.ErrorCode);
        }

        [Fact]
        public void GetAuthorWorks_WhenAuthorDoesNotExist_ShouldReturnNotFoundError()
        {
            // Arrange
            _authorRepoMock.Setup(r => r.GetById(5)).Returns((AuthorDTO?)null);

            // Act
            Result<IEnumerable<AuthorWorkSnapshotDTO>> result = _sut.GetAuthorWorks(5);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_AUTHOR_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetAuthorWorks_WhenAuthorExists_ShouldForwardFlagAndReturnSnapshots()
        {
            // Arrange
            var expected = new List<AuthorWorkSnapshotDTO>
            {
                new AuthorWorkSnapshotDTO { WorkId = 10, Title = "Clean Code", ContentType = WorkContentType.BookPrint, IsWorkActive = true, AuthorId = 5, Role = "Author" }
            };
            _authorRepoMock.Setup(r => r.GetById(5)).Returns(new AuthorDTO { AuthorId = 5, FullName = "Robert C. Martin" });
            _workAuthorRepoMock.Setup(r => r.GetWorksByAuthorId(5, false)).Returns(expected);

            // Act
            Result<IEnumerable<AuthorWorkSnapshotDTO>> result = _sut.GetAuthorWorks(5, activeWorksOnly: false);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            _workAuthorRepoMock.Verify(r => r.GetWorksByAuthorId(5, false), Times.Once);
        }

        [Fact]
        public void GetDistinctRolesLookup_ShouldReturnRolesFromRepository()
        {
            // Arrange
            var expected = new[] { "Author", "Editor", "Translator" };
            _workAuthorRepoMock.Setup(r => r.GetDistinctRolesLookup()).Returns(expected);

            // Act
            IEnumerable<string> result = _sut.GetDistinctRolesLookup();

            // Assert
            Assert.Same(expected, result);
        }

        [Fact]
        public void HasContributors_WhenWorkIdIsInvalid_ShouldReturnFailure()
        {
            // Act
            Result<bool> result = _sut.HasContributors(0);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void HasContributors_WhenWorkIdIsValid_ShouldReturnRepositoryResult(bool hasContributors)
        {
            // Arrange
            _workAuthorRepoMock.Setup(r => r.HasAnyContributors(10)).Returns(hasContributors);

            // Act
            Result<bool> result = _sut.HasContributors(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(hasContributors, result.Value);
        }
    }
}
