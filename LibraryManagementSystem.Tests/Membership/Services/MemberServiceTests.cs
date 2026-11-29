using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DTOs;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class MemberServiceTests
    {
        private readonly Mock<IMemberRepository> _memberRepoMock;
        private readonly Mock<IMemberTypeRepository> _memberTypeRepoMock;
        private readonly MemberService _sut;

        public MemberServiceTests()
        {
            _memberRepoMock = new Mock<IMemberRepository>();
            _memberTypeRepoMock = new Mock<IMemberTypeRepository>();
            _sut = new MemberService(_memberRepoMock.Object, _memberTypeRepoMock.Object);
        }

        private MemberDTO CreateValidMemberDto()
        {
            return new MemberDTO
            {
                MemberId = 1,
                UniversityId = " u2026001 ",
                FullName = " Sara Abdullah ",
                Email = " Sara@University.edu ",
                PhoneNumber = "0551234567",
                Address = "Jeddah",
                TypeId = 2,
                ExpiryDate = DateTime.Now.Date.AddDays(180)
            };
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenMemberRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            // Arrange
            IMemberRepository? nullMemberRepo = null;

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new MemberService(nullMemberRepo!, _memberTypeRepoMock.Object));
        }

        [Fact]
        public void Constructor_WhenMemberTypeRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            // Arrange
            IMemberTypeRepository? nullTypeRepo = null;

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new MemberService(_memberRepoMock.Object, nullTypeRepo!));
        }

        // =========================================================================
        // OP-01: RegisterNewMember Tests
        // =========================================================================

        [Fact]
        public void RegisterNewMember_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Arrange
            MemberDTO? dto = null;

            // Act
            Result<int> result = _sut.RegisterNewMember(dto!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _memberRepoMock.Verify(r => r.InsertMember(It.IsAny<MemberDTO>()), Times.Never);
        }

        [Fact]
        public void RegisterNewMember_WhenValidationFails_ShouldReturnFailureWithoutCallingDatabase()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.Email = "invalid-email-format";

            // Act
            Result<int> result = _sut.RegisterNewMember(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_EMAIL", result.ErrorCode);
            _memberTypeRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
            _memberRepoMock.Verify(r => r.InsertMember(It.IsAny<MemberDTO>()), Times.Never);
        }

        [Fact]
        public void RegisterNewMember_WhenExpiryDateIsInPast_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.ExpiryDate = DateTime.Now.Date.AddDays(-1);

            // Act
            Result<int> result = _sut.RegisterNewMember(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_EXPIRY_DATE", result.ErrorCode);
            _memberRepoMock.Verify(r => r.InsertMember(It.IsAny<MemberDTO>()), Times.Never);
        }

        [Fact]
        public void RegisterNewMember_WhenMemberTypeDoesNotExist_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(false);

            // Act
            Result<int> result = _sut.RegisterNewMember(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_TYPE_ID", result.ErrorCode);
            _memberRepoMock.Verify(r => r.IsUniversityIdOrEmailTaken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _memberRepoMock.Verify(r => r.InsertMember(It.IsAny<MemberDTO>()), Times.Never);
        }

        [Fact]
        public void RegisterNewMember_WhenEmailOrUniversityIdIsTaken_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(true);
            _memberRepoMock.Setup(r => r.IsUniversityIdOrEmailTaken("U2026001", "sara@university.edu", null))
                           .Returns("UniversityIdOrEmail");

            // Act
            Result<int> result = _sut.RegisterNewMember(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_IDENTITY", result.ErrorCode);
            _memberRepoMock.Verify(r => r.InsertMember(It.IsAny<MemberDTO>()), Times.Never);
        }

        [Fact]
        public void RegisterNewMember_WhenDatabaseInsertFails_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(true);
            _memberRepoMock.Setup(r => r.IsUniversityIdOrEmailTaken("U2026001", "sara@university.edu", null))
                           .Returns((string?)null);
            _memberRepoMock.Setup(r => r.InsertMember(dto)).Returns(0);

            // Act
            Result<int> result = _sut.RegisterNewMember(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        [Fact]
        public void RegisterNewMember_WhenDataIsValid_ShouldEnforceSovereignDefaultsAndReturnSuccess()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.Status = MembershipStatus.Suspended; // Simulate client-side status tampering
            dto.UpdatedAt = DateTime.Now;

            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(true);
            _memberRepoMock.Setup(r => r.IsUniversityIdOrEmailTaken("U2026001", "sara@university.edu", null))
                           .Returns((string?)null);
            _memberRepoMock.Setup(r => r.InsertMember(dto)).Returns(42);

            // Act
            Result<int> result = _sut.RegisterNewMember(dto);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            Assert.Equal("U2026001", dto.UniversityId);
            Assert.Equal("sara@university.edu", dto.Email);
            Assert.Equal(MembershipStatus.Active, dto.Status);
            Assert.Equal(DateTime.Now.Date, dto.RegistrationDate);
            Assert.Null(dto.UpdatedAt);
            _memberRepoMock.Verify(r => r.InsertMember(dto), Times.Once);
        }

        // =========================================================================
        // OP-02: ValidateAndRefreshEligibility Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void ValidateAndRefreshEligibility_WhenMemberIdIsInvalid_ShouldReturnFailure(int invalidId)
        {
            // Arrange & Act
            Result<MemberCreditSnapshotDTO> result = _sut.ValidateAndRefreshEligibility(invalidId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ID", result.ErrorCode);
            _memberRepoMock.Verify(r => r.GetMemberWithCreditPolicy(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ValidateAndRefreshEligibility_WhenMemberDoesNotExist_ShouldReturnFailure()
        {
            // Arrange
            int memberId = 99;
            _memberRepoMock.Setup(r => r.GetMemberWithCreditPolicy(memberId))
                           .Returns((MemberCreditSnapshotDTO?)null);

            // Act
            Result<MemberCreditSnapshotDTO> result = _sut.ValidateAndRefreshEligibility(memberId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_MEMBER_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void ValidateAndRefreshEligibility_WhenMemberIsSuspendedEvenIfExpired_ShouldReturnSuspendedFailureWithoutMarkingExpired()
        {
            // Arrange
            int memberId = 10;
            var snapshot = new MemberCreditSnapshotDTO
            {
                MemberId = memberId,
                Status = MembershipStatus.Suspended,
                ExpiryDate = DateTime.Now.Date.AddDays(-10) // Expired by date, but administrative suspension takes precedence
            };
            _memberRepoMock.Setup(r => r.GetMemberWithCreditPolicy(memberId)).Returns(snapshot);

            // Act
            Result<MemberCreditSnapshotDTO> result = _sut.ValidateAndRefreshEligibility(memberId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_MEMBER_SUSPENDED", result.ErrorCode);
            _memberRepoMock.Verify(r => r.MarkMemberAsExpired(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ValidateAndRefreshEligibility_WhenActiveMemberHasPastExpiryDate_ShouldMarkAsExpiredAndReturnFailure()
        {
            // Arrange
            int memberId = 15;
            var snapshot = new MemberCreditSnapshotDTO
            {
                MemberId = memberId,
                Status = MembershipStatus.Active,
                ExpiryDate = DateTime.Now.Date.AddDays(-1)
            };
            _memberRepoMock.Setup(r => r.GetMemberWithCreditPolicy(memberId)).Returns(snapshot);

            // Act
            Result<MemberCreditSnapshotDTO> result = _sut.ValidateAndRefreshEligibility(memberId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_MEMBERSHIP_EXPIRED", result.ErrorCode);
            Assert.Equal(MembershipStatus.Expired, snapshot.Status);
            _memberRepoMock.Verify(r => r.MarkMemberAsExpired(memberId), Times.Once);
        }

        [Fact]
        public void ValidateAndRefreshEligibility_WhenAlreadyExpiredMemberHasPastExpiryDate_ShouldReturnFailureWithoutCallingMarkAsExpiredAgain()
        {
            // Arrange
            int memberId = 16;
            var snapshot = new MemberCreditSnapshotDTO
            {
                MemberId = memberId,
                Status = MembershipStatus.Expired,
                ExpiryDate = DateTime.Now.Date.AddDays(-5)
            };
            _memberRepoMock.Setup(r => r.GetMemberWithCreditPolicy(memberId)).Returns(snapshot);

            // Act
            Result<MemberCreditSnapshotDTO> result = _sut.ValidateAndRefreshEligibility(memberId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_MEMBERSHIP_EXPIRED", result.ErrorCode);
            _memberRepoMock.Verify(r => r.MarkMemberAsExpired(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ValidateAndRefreshEligibility_WhenMemberIsActiveAndExpiryDateIsTodayOrFuture_ShouldReturnSuccessWithSnapshot()
        {
            // Arrange
            int memberId = 20;
            var snapshot = new MemberCreditSnapshotDTO
            {
                MemberId = memberId,
                FullName = "Khalid Al-Otaibi",
                Status = MembershipStatus.Active,
                ExpiryDate = DateTime.Now.Date, // Valid through end of today
                MaxBooksAllowed = 5
            };
            _memberRepoMock.Setup(r => r.GetMemberWithCreditPolicy(memberId)).Returns(snapshot);

            // Act
            Result<MemberCreditSnapshotDTO> result = _sut.ValidateAndRefreshEligibility(memberId);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Value);
            Assert.Equal(memberId, result.Value.MemberId);
            Assert.Equal(5, result.Value.MaxBooksAllowed);
            _memberRepoMock.Verify(r => r.MarkMemberAsExpired(It.IsAny<int>()), Times.Never);
        }

        // =========================================================================
        // UpdateMemberProfile Tests
        // =========================================================================

        [Fact]
        public void UpdateMemberProfile_WhenDtoIsNull_ShouldReturnFailure()
        {
            // Arrange
            MemberDTO? dto = null;

            // Act
            Result result = _sut.UpdateMemberProfile(dto!);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DTO", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void UpdateMemberProfile_WhenMemberIdIsZeroOrNegative_ShouldReturnFailure(int invalidId)
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.MemberId = invalidId;

            // Act
            Result result = _sut.UpdateMemberProfile(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DTO", result.ErrorCode);
        }

        [Fact]
        public void UpdateMemberProfile_WhenValidationFails_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            dto.FullName = "";

            // Act
            Result result = _sut.UpdateMemberProfile(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_NAME", result.ErrorCode);
        }

        [Fact]
        public void UpdateMemberProfile_WhenMemberDoesNotExist_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            _memberRepoMock.Setup(r => r.GetById(dto.MemberId)).Returns((MemberDTO?)null);

            // Act
            Result result = _sut.UpdateMemberProfile(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_MEMBER_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void UpdateMemberProfile_WhenMemberTypeDoesNotExist_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            _memberRepoMock.Setup(r => r.GetById(dto.MemberId)).Returns(dto);
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(false);

            // Act
            Result result = _sut.UpdateMemberProfile(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_TYPE_ID", result.ErrorCode);
        }

        [Fact]
        public void UpdateMemberProfile_WhenUniversityIdOrEmailIsTakenByAnotherMember_ShouldReturnFailure()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            _memberRepoMock.Setup(r => r.GetById(dto.MemberId)).Returns(dto);
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(true);
            _memberRepoMock.Setup(r => r.IsUniversityIdOrEmailTaken("U2026001", "sara@university.edu", dto.MemberId))
                           .Returns("UniversityIdOrEmail");

            // Act
            Result result = _sut.UpdateMemberProfile(dto);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_IDENTITY", result.ErrorCode);
        }

        [Fact]
        public void UpdateMemberProfile_WhenDataIsValid_ShouldUpdateAndReturnSuccess()
        {
            // Arrange
            var dto = CreateValidMemberDto();
            _memberRepoMock.Setup(r => r.GetById(dto.MemberId)).Returns(dto);
            _memberTypeRepoMock.Setup(r => r.ExistsById(dto.TypeId)).Returns(true);
            _memberRepoMock.Setup(r => r.IsUniversityIdOrEmailTaken("U2026001", "sara@university.edu", dto.MemberId))
                           .Returns((string?)null);
            _memberRepoMock.Setup(r => r.UpdateProfile(dto)).Returns(true);

            // Act
            Result result = _sut.UpdateMemberProfile(dto);

            // Assert
            Assert.True(result.IsSuccess);
            _memberRepoMock.Verify(r => r.UpdateProfile(dto), Times.Once);
        }

        // =========================================================================
        // RenewMemberCard Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void RenewMemberCard_WhenMemberIdIsInvalid_ShouldReturnFailure(int invalidId)
        {
            // Arrange & Act
            Result result = _sut.RenewMemberCard(invalidId, DateTime.Now.Date.AddDays(30));

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ID", result.ErrorCode);
        }

        [Fact]
        public void RenewMemberCard_WhenNewExpiryDateIsTodayOrPast_ShouldReturnFailure()
        {
            // Arrange & Act
            Result result = _sut.RenewMemberCard(1, DateTime.Now.Date);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_EXPIRY_DATE", result.ErrorCode);
        }

        [Fact]
        public void RenewMemberCard_WhenMemberDoesNotExist_ShouldReturnFailure()
        {
            // Arrange
            int memberId = 50;
            _memberRepoMock.Setup(r => r.GetById(memberId)).Returns((MemberDTO?)null);

            // Act
            Result result = _sut.RenewMemberCard(memberId, DateTime.Now.Date.AddDays(30));

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_MEMBER_NOT_FOUND", result.ErrorCode);
        }

        [Fact]
        public void RenewMemberCard_WhenMemberWasExpired_ShouldRenewViaRepositoryWithoutCallingUpdateMemberStatus()
        {
            // Arrange
            int memberId = 5;
            DateTime newExpiry = DateTime.Now.Date.AddDays(365);
            var existingMember = new MemberDTO { MemberId = memberId, Status = MembershipStatus.Expired };

            _memberRepoMock.Setup(r => r.GetById(memberId)).Returns(existingMember);
            _memberRepoMock.Setup(r => r.RenewMembership(memberId, newExpiry)).Returns(true);

            // Act
            Result result = _sut.RenewMemberCard(memberId, newExpiry);

            // Assert
            Assert.True(result.IsSuccess);
            _memberRepoMock.Verify(r => r.RenewMembership(memberId, newExpiry), Times.Once);
            _memberRepoMock.Verify(r => r.UpdateMemberStatus(It.IsAny<int>(), It.IsAny<MembershipStatus>()), Times.Never);
        }

        [Fact]
        public void RenewMemberCard_WhenMemberWasSuspended_ShouldRenewDateWithoutChangingStatusToActive()
        {
            // Arrange
            int memberId = 6;
            DateTime newExpiry = DateTime.Now.Date.AddDays(365);
            var existingMember = new MemberDTO { MemberId = memberId, Status = MembershipStatus.Suspended };

            _memberRepoMock.Setup(r => r.GetById(memberId)).Returns(existingMember);
            _memberRepoMock.Setup(r => r.RenewMembership(memberId, newExpiry)).Returns(true);

            // Act
            Result result = _sut.RenewMemberCard(memberId, newExpiry);

            // Assert
            Assert.True(result.IsSuccess);
            _memberRepoMock.Verify(r => r.RenewMembership(memberId, newExpiry), Times.Once);
            _memberRepoMock.Verify(r => r.UpdateMemberStatus(It.IsAny<int>(), It.IsAny<MembershipStatus>()), Times.Never);
        }

        [Fact]
        public void RenewMemberCard_WhenDatabaseUpdateFails_ShouldReturnFailure()
        {
            // Arrange
            int memberId = 7;
            DateTime newExpiry = DateTime.Now.Date.AddDays(365);
            var existingMember = new MemberDTO { MemberId = memberId, Status = MembershipStatus.Expired };

            _memberRepoMock.Setup(r => r.GetById(memberId)).Returns(existingMember);
            _memberRepoMock.Setup(r => r.RenewMembership(memberId, newExpiry)).Returns(false);

            // Act
            Result result = _sut.RenewMemberCard(memberId, newExpiry);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
            _memberRepoMock.Verify(r => r.UpdateMemberStatus(It.IsAny<int>(), It.IsAny<MembershipStatus>()), Times.Never);
        }

        // =========================================================================
        // ChangeMemberStatus Tests
        // =========================================================================

        [Theory]
        [InlineData(0, MembershipStatus.Active)]
        [InlineData(-1, MembershipStatus.Active)]
        [InlineData(1, (MembershipStatus)999)]
        [InlineData(1, (MembershipStatus)(-1))]
        public void ChangeMemberStatus_WhenInputsAreInvalid_ShouldReturnFailure(int memberId, MembershipStatus status)
        {
            // Arrange & Act
            Result result = _sut.ChangeMemberStatus(memberId, status);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_DATA", result.ErrorCode);
            _memberRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
            _memberRepoMock.Verify(r => r.UpdateMemberStatus(It.IsAny<int>(), It.IsAny<MembershipStatus>()), Times.Never);
        }

        [Fact]
        public void ChangeMemberStatus_WhenMemberDoesNotExist_ShouldReturnFailure()
        {
            // Arrange
            int memberId = 99;
            _memberRepoMock.Setup(r => r.GetById(memberId)).Returns((MemberDTO?)null);

            // Act
            Result result = _sut.ChangeMemberStatus(memberId, MembershipStatus.Suspended);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_MEMBER_NOT_FOUND", result.ErrorCode);
            _memberRepoMock.Verify(r => r.GetById(memberId), Times.Once);
            _memberRepoMock.Verify(r => r.UpdateMemberStatus(It.IsAny<int>(), It.IsAny<MembershipStatus>()), Times.Never);
        }

        [Fact]
        public void ChangeMemberStatus_WhenDatabaseUpdateFails_ShouldReturnFailure()
        {
            // Arrange
            var existingMember = CreateValidMemberDto();
            _memberRepoMock.Setup(r => r.GetById(existingMember.MemberId)).Returns(existingMember);
            _memberRepoMock.Setup(r => r.UpdateMemberStatus(existingMember.MemberId, MembershipStatus.Suspended)).Returns(false);

            // Act
            Result result = _sut.ChangeMemberStatus(existingMember.MemberId, MembershipStatus.Suspended);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
            _memberRepoMock.Verify(r => r.UpdateMemberStatus(existingMember.MemberId, MembershipStatus.Suspended), Times.Once);
        }

        [Fact]
        public void ChangeMemberStatus_WhenValidInputsAndMemberExists_ShouldCallRepositoryAndReturnSuccess()
        {
            // Arrange
            var existingMember = CreateValidMemberDto();
            _memberRepoMock.Setup(r => r.GetById(existingMember.MemberId)).Returns(existingMember);
            _memberRepoMock.Setup(r => r.UpdateMemberStatus(existingMember.MemberId, MembershipStatus.Suspended)).Returns(true);

            // Act
            Result result = _sut.ChangeMemberStatus(existingMember.MemberId, MembershipStatus.Suspended);

            // Assert
            Assert.True(result.IsSuccess);
            _memberRepoMock.Verify(r => r.GetById(existingMember.MemberId), Times.Once);
            _memberRepoMock.Verify(r => r.UpdateMemberStatus(existingMember.MemberId, MembershipStatus.Suspended), Times.Once);
        }

        // =========================================================================
        // SearchMembersCatalog Tests
        // =========================================================================

        [Fact]
        public void SearchMembersCatalog_WhenFiltersHaveWhitespace_ShouldTrimAndPassToRepository()
        {
            // Arrange
            var expectedList = new List<MemberDTO> { CreateValidMemberDto() };
            _memberRepoMock.Setup(r => r.SearchMembers("Ahmed", "Active", 1)).Returns(expectedList);

            // Act
            IEnumerable<MemberDTO> result = _sut.SearchMembersCatalog("  Ahmed  ", "  Active  ", 1);

            // Assert
            Assert.Single(result);
            _memberRepoMock.Verify(r => r.SearchMembers("Ahmed", "Active", 1), Times.Once);
        }
    }
}
