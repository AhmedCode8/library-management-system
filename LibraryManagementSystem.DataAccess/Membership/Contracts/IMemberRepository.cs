using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Extensions.Contracts
{
    public interface IMemberRepository
    {
        // Create (OP-01)
        int InsertMember(MemberDTO dto);

        // Read & Search
        MemberDTO? GetById(int memberId);
        MemberDTO? GetByUniversityId(string universityId);
        IEnumerable<MemberDTO> SearchMembers(string? searchTerm, string? statusFilter, int? typeIdFilter);

        // Administrative Updates
        bool UpdateProfile(MemberDTO dto);
        bool RenewMembership(int memberId, DateTime newExpiryDate);

        // OP-02 Operations (Lazy Eligibility Validation)
        // Uses MemberCreditSnapshotDTO to represent the joined member and credit policy result
        MemberCreditSnapshotDTO? GetMemberWithCreditPolicy(int memberId);
        MemberCreditSnapshotDTO? GetMemberWithCreditPolicyByUniversityId(string universityId);
        bool MarkMemberAsExpired(int memberId);

        // Status & Integrity Checks
        // bool UpdateMemberStatus(int memberId, string newStatus);
        bool UpdateMemberStatus(int memberId, MembershipStatus newStatus);

        // Checks uniqueness of UniversityId and Email (excluding optional excludeId).
        // Returns the conflicting field identifier ("UniversityIdOrEmail") if taken, or null otherwise.
        string? IsUniversityIdOrEmailTaken(string universityId, string email, int? excludeId = null);
    }
}
