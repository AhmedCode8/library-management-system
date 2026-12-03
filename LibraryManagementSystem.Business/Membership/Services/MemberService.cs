using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class MemberService : IMemberService
    {
        private readonly IMemberRepository _memberRepo;
        private readonly IMemberTypeRepository _memberTypeRepo;

        // Constructor dependency injection
        public MemberService(IMemberRepository memberRepo, IMemberTypeRepository memberTypeRepo)
        {
            ArgumentNullException.ThrowIfNull(memberRepo, nameof(memberRepo));
            ArgumentNullException.ThrowIfNull(memberTypeRepo, nameof(memberTypeRepo));

            _memberRepo = memberRepo;
            _memberTypeRepo = memberTypeRepo;
        }

        // =========================================================================
        // OP-01: Register New Member (RegisterNewMember)
        // =========================================================================
        public Result<int> RegisterNewMember(MemberDTO dto)
        {
            if (dto == null)
                return Result<int>.Failure("Member payload cannot be null.", "ERR_NULL_DTO");

            DateTime now = DateTime.Now;

            // Step 1: Sanitize and validate input format and expiry date in memory
            MemberValidator.Sanitize(dto);
            Result validationResult = MemberValidator.ValidateForRegistration(dto, now);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Step 2: Referential integrity check - verify membership type exists
            if (!_memberTypeRepo.ExistsById(dto.TypeId))
            {
                return Result<int>.Failure("The selected membership type is invalid or does not exist.", "ERR_INVALID_TYPE_ID");
            }

            // Step 3: Enforce uniqueness on both UniversityId and Email
            string? conflictField = _memberRepo.IsUniversityIdOrEmailTaken(dto.UniversityId, dto.Email, null);
            if (conflictField != null)
            {
                string conflictMessage = conflictField == "UniversityIdOrEmail"
                    ? "University ID or email address is already registered to another member."
                    : "Member identity conflict detected.";
                return Result<int>.Failure(conflictMessage, "ERR_DUPLICATE_IDENTITY");
            }

            // Step 4: Enforce server-controlled defaults (override any client-supplied values)
            dto.Status = MembershipStatus.Active;
            dto.RegistrationDate = now.Date;
            dto.CreatedAt = now;
            dto.UpdatedAt = null;

            // Step 5: Persist member record
            int newMemberId = _memberRepo.InsertMember(dto);

            if (newMemberId > 0)
                return Result<int>.Success(newMemberId);
            else
                return Result<int>.Failure("An error occurred while saving the member to the database.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // OP-02: Lazy Membership Eligibility Check (ValidateAndRefreshEligibility)
        // =========================================================================
        public Result<MemberCreditSnapshotDTO> ValidateAndRefreshEligibility(int memberId)
        {
            if (memberId <= 0)
                return Result<MemberCreditSnapshotDTO>.Failure("Invalid member ID.", "ERR_INVALID_ID");

            // Step 1: Retrieve combined member and credit policy snapshot
            MemberCreditSnapshotDTO? snapshot = _memberRepo.GetMemberWithCreditPolicy(memberId);
            if (snapshot == null)
            {
                return Result<MemberCreditSnapshotDTO>.Failure("Member not found.", "ERR_MEMBER_NOT_FOUND");
            }

            // Step 2: Check suspension status (Suspended takes highest precedence)
            if (snapshot.Status == MembershipStatus.Suspended)
            {
                return Result<MemberCreditSnapshotDTO>.Failure("Member is administratively or financially suspended. Only book returns and fine payments are permitted.", "ERR_MEMBER_SUSPENDED");
            }

            // Step 3: Perform lazy expiration check and update status if overdue
            if (snapshot.ExpiryDate.Date < DateTime.Now.Date)
            {
                if (snapshot.Status != MembershipStatus.Expired)
                {
                    // Lazy status transition: persist Expired status to the database
                    _memberRepo.MarkMemberAsExpired(memberId);
                    snapshot.Status = MembershipStatus.Expired; // Sync in-memory snapshot status
                }

                return Result<MemberCreditSnapshotDTO>.Failure("Membership card has expired. Please renew to continue.", "ERR_MEMBERSHIP_EXPIRED");
            }

            // Step 4: Member is eligible
            return Result<MemberCreditSnapshotDTO>.Success(snapshot);
        }

        // =========================================================================
        // Administrative Management: Update Member Profile
        // =========================================================================
        public Result UpdateMemberProfile(MemberDTO dto)
        {
            if (dto == null || dto.MemberId <= 0)
                return Result.Failure("Member data is invalid or MemberId is missing.", "ERR_INVALID_DTO");

            // 1. Sanitize and validate input format (reusing registration validator; expiry check bypassed below)
            MemberValidator.Sanitize(dto);
            Result validationResult = MemberValidator.ValidateForRegistration(dto, DateTime.MinValue); // Bypass expiry validation for profile updates
            if (validationResult.IsFailure && validationResult.ErrorCode != "ERR_INVALID_EXPIRY_DATE")
            {
                return Result.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // 2. Verify member exists
            var existingMember = _memberRepo.GetById(dto.MemberId);
            if (existingMember == null)
                return Result.Failure("Member not found.", "ERR_MEMBER_NOT_FOUND");

            // 3. Verify membership type exists
            if (!_memberTypeRepo.ExistsById(dto.TypeId))
                return Result.Failure("The selected membership type is invalid.", "ERR_INVALID_TYPE_ID");

            // 4. Enforce UniversityId and Email uniqueness excluding current member
            string? conflictField = _memberRepo.IsUniversityIdOrEmailTaken(dto.UniversityId, dto.Email, dto.MemberId);
            if (conflictField != null)
                return Result.Failure("University ID or email address is already registered to another member.", "ERR_DUPLICATE_IDENTITY");

            // 5. Persist profile update
            bool isUpdated = _memberRepo.UpdateProfile(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("No member records were updated.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // Administrative Management: Renew Member Card (Edge Case Rule)
        // =========================================================================
        public Result RenewMemberCard(int memberId, DateTime newExpiryDate)
        {
            if (memberId <= 0)
                return Result.Failure("Invalid member ID.", "ERR_INVALID_ID");

            // Step 1: Validate new expiry date
            if (newExpiryDate.Date <= DateTime.Now.Date)
                return Result.Failure("New expiry date must be after today.", "ERR_INVALID_EXPIRY_DATE");

            // Step 2: Retrieve current member state
            var existingMember = _memberRepo.GetById(memberId);
            if (existingMember == null)
                return Result.Failure("Member not found.", "ERR_MEMBER_NOT_FOUND");

            // Step 3: Persist renewed expiry date
            bool isRenewed = _memberRepo.RenewMembership(memberId, newExpiryDate);
            if (!isRenewed)
                return Result.Failure("Failed to renew the membership card.", "ERR_DB_UPDATE");

            // Step 4: Manage status transition based on pre-renewal status
            //if (existingMember.Status == MembershipStatus.Expired)
            //{
            //    // Restore to Active only if the member was previously Expired
            //    _memberRepo.UpdateMemberStatus(memberId, MembershipStatus.Active.ToString());
            //}
            // Note: Suspended members retain Suspended status after expiry renewal per policy.

            return Result.Success();
        }

        // =========================================================================
        // Administrative Management: Manually Change Member Status
        // =========================================================================
        public Result ChangeMemberStatus(int memberId, MembershipStatus newStatus)
        {
            if (memberId <= 0 || !Enum.IsDefined(newStatus))
                return Result.Failure("Invalid member ID or status value.", "ERR_INVALID_DATA");

            if (_memberRepo.GetById(memberId) == null)
            {
                return Result.Failure("Member not found.", "ERR_MEMBER_NOT_FOUND");

            }
            // Additional status transition validation can be added here if needed
            bool isUpdated = _memberRepo.UpdateMemberStatus(memberId, newStatus);

            return isUpdated
               ? Result.Success()
               : Result.Failure("Failed to update member status.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // Catalog Search (SearchMembersCatalog)
        // =========================================================================
        public IEnumerable<MemberDTO> SearchMembersCatalog(string? searchTerm, string? statusFilter, int? typeIdFilter)
        {
            // Normalize optional search filters
            searchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            statusFilter = string.IsNullOrWhiteSpace(statusFilter) ? null : statusFilter.Trim();

            return _memberRepo.SearchMembers(searchTerm, statusFilter, typeIdFilter);
        }
    }
}