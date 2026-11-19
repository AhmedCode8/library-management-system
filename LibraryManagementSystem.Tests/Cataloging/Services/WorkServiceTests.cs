using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class WorkServiceTests
    {
        private readonly Mock<IWorkRepository> _workRepoMock;
        private readonly WorkService _sut;

        public WorkServiceTests()
        {
            _workRepoMock = new Mock<IWorkRepository>();
            _sut = new WorkService(_workRepoMock.Object);
        }

        private static WorkDTO CreateValidWorkDto()
        {
            return new WorkDTO
            {
                WorkId = 10,
                Title = "  Volume 1: Foundations  ",
                ParentWorkId = 1,
                PublicationYear = 2024,
                Language = "  English  ",
                Description = "  Introductory volume  ",
                SubjectClassification = "  Computer Science  ",
                DeweyDecimal = "  005.1  ",
                ContentType = WorkContentType.BookPrint,
                IsActive = true
            };
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenWorkRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            // Arrange
            IWorkRepository? nullRepo = null;

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new WorkService(nullRepo!));
        }

        // =========================================================================
        // OP-03: CreateWork Tests
        // =========================================================================

        [Fact]
        public void CreateWork_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Arrange
            WorkDTO? dto = null;

            // Act
            Result<int> result = _sut.CreateWork(dto!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _workRepoMock.Verify(r => r.InsertWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void CreateWork_WhenValidationFails_ShouldReturnFailureWithoutCallingDatabase()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.Title = "   ";

            // Act
            Result<int> result = _sut.CreateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_TITLE", result.ErrorCode);
            _workRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
            _workRepoMock.Verify(r => r.InsertWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void CreateWork_WhenParentDoesNotExistOrIsInactive_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            _workRepoMock.Setup(r => r.ExistsAndIsActive(1)).Returns(false);

            // Act
            Result<int> result = _sut.CreateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PARENT_WORK", result.ErrorCode);
            _workRepoMock.Verify(r => r.IsTitleTakenUnderParent(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<WorkContentType>(), It.IsAny<int?>()), Times.Never);
            _workRepoMock.Verify(r => r.InsertWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void CreateWork_WhenTitleIsDuplicateUnderParent_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            _workRepoMock.Setup(r => r.ExistsAndIsActive(1)).Returns(true);
            _workRepoMock.Setup(r => r.IsTitleTakenUnderParent("Volume 1: Foundations", 1, WorkContentType.BookPrint, null))
                         .Returns(true);

            // Act
            Result<int> result = _sut.CreateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_TITLE", result.ErrorCode);
            _workRepoMock.Verify(r => r.InsertWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void CreateWork_WhenDatabaseInsertFails_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ParentWorkId = null;
            _workRepoMock.Setup(r => r.IsTitleTakenUnderParent("Volume 1: Foundations", null, WorkContentType.BookPrint, null))
                         .Returns(false);
            _workRepoMock.Setup(r => r.InsertWork(dto)).Returns(0);

            // Act
            Result<int> result = _sut.CreateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        [Fact]
        public void CreateWork_WhenValidRootWork_ShouldEnforceDefaultsAndReturnGeneratedId()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ParentWorkId = null;
            dto.IsActive = false; // Client-supplied value must be overridden by server
            dto.UpdatedAt = DateTime.Now;

            _workRepoMock.Setup(r => r.IsTitleTakenUnderParent("Volume 1: Foundations", null, WorkContentType.BookPrint, null))
                         .Returns(false);
            _workRepoMock.Setup(r => r.InsertWork(dto)).Returns(42);

            // Act
            Result<int> result = _sut.CreateWork(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            Assert.Equal("Volume 1: Foundations", dto.Title);
            Assert.Equal("English", dto.Language);
            Assert.True(dto.IsActive);
            Assert.Null(dto.UpdatedAt);
            Assert.True(dto.CreatedAt > DateTime.MinValue);
            _workRepoMock.Verify(r => r.ExistsAndIsActive(It.IsAny<int>()), Times.Never);
            _workRepoMock.Verify(r => r.InsertWork(dto), Times.Once);
        }

        // =========================================================================
        // OP-03: UpdateWork & Circular Reference Tests
        // =========================================================================

        [Fact]
        public void UpdateWork_WhenDtoIsNullOrWorkIdInvalid_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.WorkId = 0;

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DTO", result.ErrorCode);
            _workRepoMock.Verify(r => r.UpdateWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateWork_WhenWorkNotFound_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(dto.WorkId))
                         .Returns(((WorkContentType, bool)?)null);

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
            _workRepoMock.Verify(r => r.UpdateWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateWork_WhenWorkIsInactive_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(dto.WorkId))
                         .Returns((WorkContentType.BookPrint, false));

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _workRepoMock.Verify(r => r.UpdateWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateWork_WhenContentTypeIsMutated_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ContentType = WorkContentType.BookElec;
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(dto.WorkId))
                         .Returns((WorkContentType.BookPrint, true));

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_IMMUTABLE_CONTENT_TYPE", result.ErrorCode);
            _workRepoMock.Verify(r => r.UpdateWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateWork_WhenParentIsSelf_ShouldReturnFailureWithoutCallingCircularCte()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ParentWorkId = dto.WorkId;
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(dto.WorkId))
                         .Returns((WorkContentType.BookPrint, true));

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_SELF_PARENT", result.ErrorCode);
            _workRepoMock.Verify(r => r.CreatesCircularReference(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
            _workRepoMock.Verify(r => r.UpdateWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateWork_WhenTargetParentIsInactiveOrMissing_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ParentWorkId = 5;
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(dto.WorkId))
                         .Returns((WorkContentType.BookPrint, true));
            _workRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(false);

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_PARENT_WORK", result.ErrorCode);
            _workRepoMock.Verify(r => r.CreatesCircularReference(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
            _workRepoMock.Verify(r => r.UpdateWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateWork_WhenMovingUnderDescendantCreatesCircularReference_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ParentWorkId = 25;
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(dto.WorkId))
                         .Returns((WorkContentType.BookPrint, true));
            _workRepoMock.Setup(r => r.ExistsAndIsActive(25)).Returns(true);
            _workRepoMock.Setup(r => r.CreatesCircularReference(dto.WorkId, 25)).Returns(true);

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_CIRCULAR_REFERENCE", result.ErrorCode);
            _workRepoMock.Verify(r => r.UpdateWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateWork_WhenTitleDuplicatesAnotherWorkUnderSameParent_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ParentWorkId = 5;
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(dto.WorkId))
                         .Returns((WorkContentType.BookPrint, true));
            _workRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(true);
            _workRepoMock.Setup(r => r.CreatesCircularReference(dto.WorkId, 5)).Returns(false);
            _workRepoMock.Setup(r => r.IsTitleTakenUnderParent("Volume 1: Foundations", 5, WorkContentType.BookPrint, dto.WorkId))
                         .Returns(true);

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_TITLE", result.ErrorCode);
            _workRepoMock.Verify(r => r.UpdateWork(It.IsAny<WorkDTO>()), Times.Never);
        }

        [Fact]
        public void UpdateWork_WhenValidHierarchyMove_ShouldUpdateWorkSuccessfully()
        {
            // Arrange
            var dto = CreateValidWorkDto();
            dto.ParentWorkId = 5;
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(dto.WorkId))
                         .Returns((WorkContentType.BookPrint, true));
            _workRepoMock.Setup(r => r.ExistsAndIsActive(5)).Returns(true);
            _workRepoMock.Setup(r => r.CreatesCircularReference(dto.WorkId, 5)).Returns(false);
            _workRepoMock.Setup(r => r.IsTitleTakenUnderParent("Volume 1: Foundations", 5, WorkContentType.BookPrint, dto.WorkId))
                         .Returns(false);
            _workRepoMock.Setup(r => r.UpdateWork(dto)).Returns(true);

            // Act
            Result result = _sut.UpdateWork(dto);

            // Assert
            Assert.True(result.IsSuccess);
            _workRepoMock.Verify(r => r.UpdateWork(dto), Times.Once);
        }

        // =========================================================================
        // DetachFromParent Tests
        // =========================================================================

        [Fact]
        public void DetachFromParent_WhenWorkAlreadyRoot_ShouldReturnSuccessWithoutDatabaseUpdate()
        {
            // Arrange
            var rootWork = CreateValidWorkDto();
            rootWork.ParentWorkId = null;
            _workRepoMock.Setup(r => r.GetById(10)).Returns(rootWork);

            // Act
            Result result = _sut.DetachFromParent(10);

            // Assert
            Assert.True(result.IsSuccess);
            _workRepoMock.Verify(r => r.DetachFromParent(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DetachFromParent_WhenRootTitleConflicts_ShouldReturnFailure()
        {
            // Arrange
            var childWork = CreateValidWorkDto();
            childWork.Title = "Volume 1";
            childWork.ParentWorkId = 2;
            _workRepoMock.Setup(r => r.GetById(10)).Returns(childWork);
            _workRepoMock.Setup(r => r.IsTitleTakenUnderParent("Volume 1", null, WorkContentType.BookPrint, 10))
                         .Returns(true);

            // Act
            Result result = _sut.DetachFromParent(10);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_TITLE", result.ErrorCode);
            _workRepoMock.Verify(r => r.DetachFromParent(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DetachFromParent_WhenValidChildWork_ShouldDetachSuccessfully()
        {
            // Arrange
            var childWork = CreateValidWorkDto();
            childWork.Title = "Volume 1";
            childWork.ParentWorkId = 2;
            _workRepoMock.Setup(r => r.GetById(10)).Returns(childWork);
            _workRepoMock.Setup(r => r.IsTitleTakenUnderParent("Volume 1", null, WorkContentType.BookPrint, 10))
                         .Returns(false);
            _workRepoMock.Setup(r => r.DetachFromParent(10)).Returns(true);

            // Act
            Result result = _sut.DetachFromParent(10);

            // Assert
            Assert.True(result.IsSuccess);
            _workRepoMock.Verify(r => r.DetachFromParent(10), Times.Once);
        }

        // =========================================================================
        // Read, Tree Traversal, Search & Lookup Tests
        // =========================================================================

        [Fact]
        public void GetWorkById_WhenWorkExists_ShouldReturnSuccessWithWork()
        {
            // Arrange
            var expected = CreateValidWorkDto();
            _workRepoMock.Setup(r => r.GetById(10)).Returns(expected);

            // Act
            Result<WorkDTO> result = _sut.GetWorkById(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Fact]
        public void GetChildWorks_WhenParentNotFound_ShouldReturnFailure()
        {
            // Arrange
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(99))
                         .Returns(((WorkContentType, bool)?)null);

            // Act
            Result<IEnumerable<WorkDTO>> result = _sut.GetChildWorks(99);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
            _workRepoMock.Verify(r => r.GetChildWorks(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [Fact]
        public void GetWorkAncestorsBreadcrumb_WhenWorkExists_ShouldReturnAncestors()
        {
            // Arrange
            var path = new List<(int, string, int)> { (1, "Encyclopedia", 1), (10, "Volume 1", 0) };
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                         .Returns((WorkContentType.BookPrint, true));
            _workRepoMock.Setup(r => r.GetWorkAncestorsBreadcrumb(10)).Returns(path);

            // Act
            var result = _sut.GetWorkAncestorsBreadcrumb(10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Value!.Count());
        }

        [Fact]
        public void SearchWorksCatalog_ShouldTrimSearchTermBeforeQueryingRepository()
        {
            // Arrange
            _workRepoMock.Setup(r => r.SearchWorks("Clean", WorkContentType.BookPrint, true))
                         .Returns(new List<WorkDTO> { CreateValidWorkDto() });

            // Act
            var results = _sut.SearchWorksCatalog("  Clean  ", WorkContentType.BookPrint, true);

            // Assert
            Assert.Single(results);
            _workRepoMock.Verify(r => r.SearchWorks("Clean", WorkContentType.BookPrint, true), Times.Once);
        }

        [Fact]
        public void GetEligibleParentsLookup_WhenExcludeIdIsNonPositive_ShouldPassNullToRepository()
        {
            // Arrange
            _workRepoMock.Setup(r => r.GetEligibleParentsLookup(null, "Encyclopedia"))
                         .Returns(new List<(int, string, WorkContentType)>());

            // Act
            _sut.GetEligibleParentsLookup(0, "  Encyclopedia  ");

            // Assert
            _workRepoMock.Verify(r => r.GetEligibleParentsLookup(null, "Encyclopedia"), Times.Once);
        }

        // =========================================================================
        // Defensive & Exclusive Routing Guard Tests
        // =========================================================================

        [Fact]
        public void HasActiveChildWorks_WhenIdValid_ShouldReturnRepositoryResult()
        {
            // Arrange
            _workRepoMock.Setup(r => r.HasActiveChildWorks(1)).Returns(true);

            // Act
            Result<bool> result = _sut.HasActiveChildWorks(1);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.True(result.Value);
        }

        [Fact]
        public void ValidateWorkRouting_WhenWorkInactive_ShouldReturnFailure()
        {
            // Arrange
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                         .Returns((WorkContentType.BookPrint, false));

            // Act
            Result result = _sut.ValidateWorkRouting(10, WorkContentType.BookPrint);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
        }

        [Fact]
        public void ValidateWorkRouting_WhenContentTypeMismatches_ShouldReturnFailure()
        {
            // Arrange
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                         .Returns((WorkContentType.BookPrint, true));

            // Act
            Result result = _sut.ValidateWorkRouting(10, WorkContentType.Article);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_CONTENT_TYPE_MISMATCH", result.ErrorCode);
        }

        [Fact]
        public void ValidateWorkRouting_WhenWorkIsActiveAndTypeMatches_ShouldReturnSuccess()
        {
            // Arrange
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10))
                         .Returns((WorkContentType.BookElec, true));

            // Act
            Result result = _sut.ValidateWorkRouting(10, WorkContentType.BookElec);

            // Assert
            Assert.True(result.IsSuccess);
        }
    }
}
