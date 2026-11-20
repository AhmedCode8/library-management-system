using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs.Cataloging;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class AuthorServiceTests
    {
        private readonly Mock<IAuthorRepository> _authorRepoMock;
        private readonly Mock<IWorkAuthorRepository> _workAuthorRepoMock;
        private readonly AuthorService _sut;

        public AuthorServiceTests()
        {
            _authorRepoMock = new Mock<IAuthorRepository>();
            _workAuthorRepoMock = new Mock<IWorkAuthorRepository>();
            _sut = new AuthorService(_authorRepoMock.Object, _workAuthorRepoMock.Object);
        }

        private static AuthorDTO CreateValidAuthorDto()
        {
            return new AuthorDTO
            {
                AuthorId = 5,
                FullName = "  Robert   C. Martin  ",
                Nationality = "  American  ",
                Bio = "  Author of Clean Architecture.  ",
                IsActive = true
            };
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenAuthorRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new AuthorService(null!, _workAuthorRepoMock.Object));
        }

        [Fact]
        public void Constructor_WhenWorkAuthorRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new AuthorService(_authorRepoMock.Object, null!));
        }

        // =========================================================================
        // CreateAuthor Tests
        // =========================================================================

        [Fact]
        public void CreateAuthor_WhenDtoIsNull_ShouldReturnFailureWithoutCallingDatabase()
        {
            // Act
            Result<int> result = _sut.CreateAuthor(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _authorRepoMock.Verify(r => r.InsertAuthor(It.IsAny<AuthorDTO>()), Times.Never);
        }

        [Fact]
        public void CreateAuthor_WhenValidationFails_ShouldReturnFailureWithoutCallingDatabase()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.FullName = "   ";

            // Act
            Result<int> result = _sut.CreateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_AUTHOR_NAME", result.ErrorCode);
            _authorRepoMock.Verify(r => r.IsAuthorIdentityTaken(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int?>()), Times.Never);
            _authorRepoMock.Verify(r => r.InsertAuthor(It.IsAny<AuthorDTO>()), Times.Never);
        }

        [Fact]
        public void CreateAuthor_WhenAuthorIdentityIsTaken_ShouldReturnDuplicateError()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            _authorRepoMock
                .Setup(r => r.IsAuthorIdentityTaken("Robert C. Martin", "American", null))
                .Returns(true);

            // Act
            Result<int> result = _sut.CreateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_AUTHOR", result.ErrorCode);
            _authorRepoMock.Verify(r => r.InsertAuthor(It.IsAny<AuthorDTO>()), Times.Never);
        }

        [Fact]
        public void CreateAuthor_WhenDatabaseInsertReturnsZero_ShouldReturnDbInsertError()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            _authorRepoMock
                .Setup(r => r.IsAuthorIdentityTaken("Robert C. Martin", "American", null))
                .Returns(false);
            _authorRepoMock
                .Setup(r => r.InsertAuthor(It.IsAny<AuthorDTO>()))
                .Returns(0);

            // Act
            Result<int> result = _sut.CreateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        [Fact]
        public void CreateAuthor_WhenValid_ShouldSanitizeEnforceDefaultsAndReturnNewId()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.IsActive = false;
            dto.UpdatedAt = DateTime.Now;

            _authorRepoMock
                .Setup(r => r.IsAuthorIdentityTaken("Robert C. Martin", "American", null))
                .Returns(false);
            _authorRepoMock
                .Setup(r => r.InsertAuthor(It.IsAny<AuthorDTO>()))
                .Returns(42);

            // Act
            Result<int> result = _sut.CreateAuthor(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            Assert.Equal("Robert C. Martin", dto.FullName);
            Assert.Equal("American", dto.Nationality);
            Assert.Equal("Author of Clean Architecture.", dto.Bio);
            Assert.True(dto.IsActive);
            Assert.Null(dto.UpdatedAt);
            Assert.NotEqual(default, dto.CreatedAt);
            _authorRepoMock.Verify(r => r.InsertAuthor(dto), Times.Once);
        }

        // =========================================================================
        // UpdateAuthor Tests
        // =========================================================================

        [Fact]
        public void UpdateAuthor_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Act
            Result result = _sut.UpdateAuthor(null!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void UpdateAuthor_WhenAuthorIdIsInvalid_ShouldReturnFailureWithoutCallingDatabase(int invalidId)
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.AuthorId = invalidId;

            // Act
            Result result = _sut.UpdateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_AUTHOR_ID", result.ErrorCode);
            _authorRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdateAuthor_WhenValidationFails_ShouldReturnFailureWithoutCallingDatabase()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            dto.Nationality = new string('X', 101);

            // Act
            Result result = _sut.UpdateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_NATIONALITY", result.ErrorCode);
            _authorRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdateAuthor_WhenAuthorDoesNotExist_ShouldReturnNotFoundError()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            _authorRepoMock.Setup(r => r.GetById(dto.AuthorId)).Returns((AuthorDTO?)null);

            // Act
            Result result = _sut.UpdateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_AUTHOR_NOT_FOUND", result.ErrorCode);
            _authorRepoMock.Verify(r => r.UpdateAuthor(It.IsAny<AuthorDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateAuthor_WhenAuthorIsInactive_ShouldReturnInactiveError()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            _authorRepoMock.Setup(r => r.GetById(dto.AuthorId)).Returns(new AuthorDTO
            {
                AuthorId = dto.AuthorId,
                FullName = "Existing Author",
                IsActive = false
            });

            // Act
            Result result = _sut.UpdateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_AUTHOR_INACTIVE", result.ErrorCode);
            _authorRepoMock.Verify(r => r.UpdateAuthor(It.IsAny<AuthorDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateAuthor_WhenIdentityConflictsWithAnotherAuthor_ShouldReturnDuplicateError()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            _authorRepoMock.Setup(r => r.GetById(dto.AuthorId)).Returns(new AuthorDTO
            {
                AuthorId = dto.AuthorId,
                FullName = "Old Name",
                IsActive = true
            });
            _authorRepoMock
                .Setup(r => r.IsAuthorIdentityTaken("Robert C. Martin", "American", dto.AuthorId))
                .Returns(true);

            // Act
            Result result = _sut.UpdateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_AUTHOR", result.ErrorCode);
            _authorRepoMock.Verify(r => r.UpdateAuthor(It.IsAny<AuthorDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateAuthor_WhenDatabaseUpdateReturnsFalse_ShouldReturnDbUpdateError()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            _authorRepoMock.Setup(r => r.GetById(dto.AuthorId)).Returns(new AuthorDTO
            {
                AuthorId = dto.AuthorId,
                FullName = "Old Name",
                IsActive = true
            });
            _authorRepoMock
                .Setup(r => r.IsAuthorIdentityTaken("Robert C. Martin", "American", dto.AuthorId))
                .Returns(false);
            _authorRepoMock.Setup(r => r.UpdateAuthor(dto)).Returns(false);

            // Act
            Result result = _sut.UpdateAuthor(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        [Fact]
        public void UpdateAuthor_WhenValid_ShouldSanitizeAndReturnSuccess()
        {
            // Arrange
            var dto = CreateValidAuthorDto();
            _authorRepoMock.Setup(r => r.GetById(dto.AuthorId)).Returns(new AuthorDTO
            {
                AuthorId = dto.AuthorId,
                FullName = "Old Name",
                IsActive = true
            });
            _authorRepoMock
                .Setup(r => r.IsAuthorIdentityTaken("Robert C. Martin", "American", dto.AuthorId))
                .Returns(false);
            _authorRepoMock.Setup(r => r.UpdateAuthor(dto)).Returns(true);

            // Act
            Result result = _sut.UpdateAuthor(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal("Robert C. Martin", dto.FullName);
            _authorRepoMock.Verify(r => r.UpdateAuthor(dto), Times.Once);
        }

        // =========================================================================
        // ChangeAuthorStatus Tests (Strict No-DELETE Lifecycle)
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ChangeAuthorStatus_WhenAuthorIdIsInvalid_ShouldReturnFailure(int invalidId)
        {
            // Act
            Result result = _sut.ChangeAuthorStatus(invalidId, false);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_AUTHOR_ID", result.ErrorCode);
        }

        [Fact]
        public void ChangeAuthorStatus_WhenAuthorDoesNotExist_ShouldReturnNotFoundError()
        {
            // Arrange
            _authorRepoMock.Setup(r => r.GetById(10)).Returns((AuthorDTO?)null);

            // Act
            Result result = _sut.ChangeAuthorStatus(10, false);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_AUTHOR_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void ChangeAuthorStatus_WhenAlreadyInRequestedStatus_ShouldReturnSuccessWithoutUpdatingDatabase()
        {
            // Arrange
            _authorRepoMock.Setup(r => r.GetById(10)).Returns(new AuthorDTO { AuthorId = 10, IsActive = true });

            // Act
            Result result = _sut.ChangeAuthorStatus(10, true);

            // Assert
            Assert.True(result.IsSuccess);
            _authorRepoMock.Verify(r => r.SetAuthorActiveStatus(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [Fact]
        public void ChangeAuthorStatus_WhenDeactivatingAuthorWithLinkedActiveWorks_ShouldReturnFailure()
        {
            // Arrange
            _authorRepoMock.Setup(r => r.GetById(10)).Returns(new AuthorDTO { AuthorId = 10, IsActive = true });
            _workAuthorRepoMock.Setup(r => r.HasLinkedActiveWorks(10)).Returns(true);

            // Act
            Result result = _sut.ChangeAuthorStatus(10, false);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_AUTHOR_HAS_ACTIVE_WORKS", result.ErrorCode);
            _authorRepoMock.Verify(r => r.SetAuthorActiveStatus(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [Fact]
        public void ChangeAuthorStatus_WhenDeactivatingAuthorWithNoLinkedActiveWorks_ShouldReturnSuccess()
        {
            // Arrange
            _authorRepoMock.Setup(r => r.GetById(10)).Returns(new AuthorDTO { AuthorId = 10, IsActive = true });
            _workAuthorRepoMock.Setup(r => r.HasLinkedActiveWorks(10)).Returns(false);
            _authorRepoMock.Setup(r => r.SetAuthorActiveStatus(10, false)).Returns(true);

            // Act
            Result result = _sut.ChangeAuthorStatus(10, false);

            // Assert
            Assert.True(result.IsSuccess);
            _authorRepoMock.Verify(r => r.SetAuthorActiveStatus(10, false), Times.Once);
        }

        [Fact]
        public void ChangeAuthorStatus_WhenReactivatingInactiveAuthor_ShouldSkipActiveWorksCheckAndReturnSuccess()
        {
            // Arrange
            _authorRepoMock.Setup(r => r.GetById(10)).Returns(new AuthorDTO { AuthorId = 10, IsActive = false });
            _authorRepoMock.Setup(r => r.SetAuthorActiveStatus(10, true)).Returns(true);

            // Act
            Result result = _sut.ChangeAuthorStatus(10, true);

            // Assert
            Assert.True(result.IsSuccess);
            _workAuthorRepoMock.Verify(r => r.HasLinkedActiveWorks(It.IsAny<int>()), Times.Never);
            _authorRepoMock.Verify(r => r.SetAuthorActiveStatus(10, true), Times.Once);
        }

        // =========================================================================
        // Read & Search Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void GetAuthorById_WhenIdIsInvalid_ShouldReturnFailure(int invalidId)
        {
            // Act
            Result<AuthorDTO> result = _sut.GetAuthorById(invalidId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_AUTHOR_ID", result.ErrorCode);
        }

        [Fact]
        public void GetAuthorById_WhenAuthorNotFound_ShouldReturnNotFoundError()
        {
            // Arrange
            _authorRepoMock.Setup(r => r.GetById(99)).Returns((AuthorDTO?)null);

            // Act
            Result<AuthorDTO> result = _sut.GetAuthorById(99);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_AUTHOR_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void GetAuthorById_WhenAuthorExists_ShouldReturnSuccessWithDto()
        {
            // Arrange
            var expected = new AuthorDTO { AuthorId = 5, FullName = "Martin Fowler", IsActive = true };
            _authorRepoMock.Setup(r => r.GetById(5)).Returns(expected);

            // Act
            Result<AuthorDTO> result = _sut.GetAuthorById(5);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Fact]
        public void SearchAuthorsCatalog_ShouldTrimFiltersAndConvertWhitespaceToNull()
        {
            // Arrange
            var expected = new List<AuthorDTO> { new AuthorDTO { AuthorId = 1, FullName = "Martin Fowler" } };
            _authorRepoMock
                .Setup(r => r.SearchAuthors("Martin", null, true))
                .Returns(expected);

            // Act
            IEnumerable<AuthorDTO> result = _sut.SearchAuthorsCatalog("  Martin  ", "   ", true);

            // Assert
            Assert.Same(expected, result);
            _authorRepoMock.Verify(r => r.SearchAuthors("Martin", null, true), Times.Once);
        }
    }
}
