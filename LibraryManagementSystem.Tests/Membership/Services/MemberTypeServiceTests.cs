using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DTOs;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class MemberTypeServiceTests
    {
        private readonly Mock<IMemberTypeRepository> _memberTypeRepoMock;
        private readonly MemberTypeService _sut;

        public MemberTypeServiceTests()
        {
            _memberTypeRepoMock = new Mock<IMemberTypeRepository>();
            _sut = new MemberTypeService(_memberTypeRepoMock.Object);
        }

        private MemberTypeDTO CreateValidMemberTypeDto()
        {
            return new MemberTypeDTO
            {
                TypeId = 1,
                TypeName = "  طالب دراسات عليا  ",
                MaxBooksAllowed = 10,
                LoanDurationDays = 30,
                DailyFineAmount = 1.50m,
                MaxRenewals = 3
            };
        }

        // =========================================================================
        // 🏗️ اختبارات الباني والقراءة (Constructor & GetAllPolicies)
        // =========================================================================

        [Fact]
        public void Constructor_WhenRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            // Arrange
            IMemberTypeRepository? nullRepo = null;

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new MemberTypeService(nullRepo!));
        }

        [Fact]
        public void GetAllPolicies_WhenCalled_ShouldReturnAllPoliciesFromRepository()
        {
            // Arrange
            var policies = new List<MemberTypeDTO>
            {
                new MemberTypeDTO { TypeId = 1, TypeName = "طالب" },
                new MemberTypeDTO { TypeId = 2, TypeName = "أستاذ" }
            };
            _memberTypeRepoMock.Setup(r => r.GetAll()).Returns(policies);

            // Act
            IEnumerable<MemberTypeDTO> result = _sut.GetAllPolicies();

            // Assert
            Assert.Equal(2, result.Count());
            _memberTypeRepoMock.Verify(r => r.GetAll(), Times.Once);
        }

        // =========================================================================
        // ➕ اختبارات إنشاء سياسة جديدة (CreatePolicy)
        // =========================================================================

        [Fact]
        public void CreatePolicy_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Arrange
            MemberTypeDTO? dto = null;

            // Act
            Result<int> result = _sut.CreatePolicy(dto!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _memberTypeRepoMock.Verify(r => r.Insert(It.IsAny<MemberTypeDTO>()), Times.Never);
        }

        [Fact]
        public void CreatePolicy_WhenValidationFails_ShouldReturnFailureWithoutCallingDatabase()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.MaxBooksAllowed = 0;

            // Act
            Result<int> result = _sut.CreatePolicy(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_MAX_BOOKS", result.ErrorCode);
            _memberTypeRepoMock.Verify(r => r.IsNameTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _memberTypeRepoMock.Verify(r => r.Insert(It.IsAny<MemberTypeDTO>()), Times.Never);
        }

        [Fact]
        public void CreatePolicy_WhenTypeNameIsAlreadyTaken_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            _memberTypeRepoMock.Setup(r => r.IsNameTaken("طالب دراسات عليا", null)).Returns(true);

            // Act
            Result<int> result = _sut.CreatePolicy(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_NAME", result.ErrorCode);
            _memberTypeRepoMock.Verify(r => r.Insert(It.IsAny<MemberTypeDTO>()), Times.Never);
        }

        [Fact]
        public void CreatePolicy_WhenDatabaseInsertFails_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            _memberTypeRepoMock.Setup(r => r.IsNameTaken("طالب دراسات عليا", null)).Returns(false);
            _memberTypeRepoMock.Setup(r => r.Insert(dto)).Returns(0);

            // Act
            Result<int> result = _sut.CreatePolicy(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        [Fact]
        public void CreatePolicy_WhenDataIsValid_ShouldSanitizeInsertAndReturnSuccess()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            _memberTypeRepoMock.Setup(r => r.IsNameTaken("طالب دراسات عليا", null)).Returns(false);
            _memberTypeRepoMock.Setup(r => r.Insert(dto)).Returns(5);

            // Act
            Result<int> result = _sut.CreatePolicy(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(5, result.Value);
            Assert.Equal("طالب دراسات عليا", dto.TypeName);
            _memberTypeRepoMock.Verify(r => r.Insert(dto), Times.Once);
        }

        // =========================================================================
        // ✏️ اختبارات تحديث سياسة موجودة (UpdatePolicy)
        // =========================================================================

        [Fact]
        public void UpdatePolicy_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Arrange
            MemberTypeDTO? dto = null;

            // Act
            Result result = _sut.UpdatePolicy(dto!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void UpdatePolicy_WhenTypeIdIsZeroOrNegative_ShouldReturnFailure(int invalidTypeId)
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.TypeId = invalidTypeId;

            // Act
            Result result = _sut.UpdatePolicy(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DTO", result.ErrorCode);
        }

        [Fact]
        public void UpdatePolicy_WhenValidationFails_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            dto.DailyFineAmount = -1m;

            // Act
            Result result = _sut.UpdatePolicy(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DAILY_FINE", result.ErrorCode);
        }

        [Fact]
        public void UpdatePolicy_WhenTypeDoesNotExist_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(false);

            // Act
            Result result = _sut.UpdatePolicy(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_TYPE_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void UpdatePolicy_WhenTypeNameIsTakenByAnotherPolicy_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(true);
            _memberTypeRepoMock.Setup(r => r.IsNameTaken("طالب دراسات عليا", dto.TypeId)).Returns(true);

            // Act
            Result result = _sut.UpdatePolicy(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_NAME", result.ErrorCode);
            _memberTypeRepoMock.Verify(r => r.Update(It.IsAny<MemberTypeDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePolicy_WhenDatabaseUpdateReturnsFalse_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(true);
            _memberTypeRepoMock.Setup(r => r.IsNameTaken("طالب دراسات عليا", dto.TypeId)).Returns(false);
            _memberTypeRepoMock.Setup(r => r.Update(dto)).Returns(false);

            // Act
            Result result = _sut.UpdatePolicy(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        [Fact]
        public void UpdatePolicy_WhenDataIsValid_ShouldUpdateAndReturnSuccess()
        {
            // Arrange
            var dto = CreateValidMemberTypeDto();
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(true);
            _memberTypeRepoMock.Setup(r => r.IsNameTaken("طالب دراسات عليا", dto.TypeId)).Returns(false);
            _memberTypeRepoMock.Setup(r => r.Update(dto)).Returns(true);

            // Act
            Result result = _sut.UpdatePolicy(dto);

            // Assert
            Assert.True(result.IsSuccess);
            _memberTypeRepoMock.Verify(r => r.Update(dto), Times.Once);
        }

        // =========================================================================
        // 🗑️ اختبارات الحذف الآمن (DeletePolicy)
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void DeletePolicy_WhenTypeIdIsZeroOrNegative_ShouldReturnFailure(int invalidTypeId)
        {
            // Arrange & Act
            Result result = _sut.DeletePolicy(invalidTypeId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ID", result.ErrorCode);
            _memberTypeRepoMock.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeletePolicy_WhenTypeDoesNotExist_ShouldReturnFailure()
        {
            // Arrange
            int typeId = 10;
            _memberTypeRepoMock.Setup(r => r.ExistsById(typeId)).Returns(false);

            // Act
            Result result = _sut.DeletePolicy(typeId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_TYPE_NOT_FOUND", result.ErrorCode);
            _memberTypeRepoMock.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeletePolicy_WhenTypeHasLinkedMembers_ShouldReturnFailureAndPreventDeletion()
        {
            // Arrange
            int typeId = 3;
            _memberTypeRepoMock.Setup(r => r.ExistsById(typeId)).Returns(true);
            _memberTypeRepoMock.Setup(r => r.HasLinkedMembers(typeId)).Returns(true);

            // Act
            Result result = _sut.DeletePolicy(typeId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_HAS_LINKED_MEMBERS", result.ErrorCode);
            _memberTypeRepoMock.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void DeletePolicy_WhenDatabaseDeleteFails_ShouldReturnFailure()
        {
            // Arrange
            int typeId = 4;
            _memberTypeRepoMock.Setup(r => r.ExistsById(typeId)).Returns(true);
            _memberTypeRepoMock.Setup(r => r.HasLinkedMembers(typeId)).Returns(false);
            _memberTypeRepoMock.Setup(r => r.Delete(typeId)).Returns(false);

            // Act
            Result result = _sut.DeletePolicy(typeId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_DELETE", result.ErrorCode);
        }

        [Fact]
        public void DeletePolicy_WhenTypeExistsAndHasNoLinkedMembers_ShouldDeleteAndReturnSuccess()
        {
            // Arrange
            int typeId = 4;
            _memberTypeRepoMock.Setup(r => r.ExistsById(typeId)).Returns(true);
            _memberTypeRepoMock.Setup(r => r.HasLinkedMembers(typeId)).Returns(false);
            _memberTypeRepoMock.Setup(r => r.Delete(typeId)).Returns(true);

            // Act
            Result result = _sut.DeletePolicy(typeId);

            // Assert
            Assert.True(result.IsSuccess);
            _memberTypeRepoMock.Verify(r => r.Delete(typeId), Times.Once);
        }
    }
}
