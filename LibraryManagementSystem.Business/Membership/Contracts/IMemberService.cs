using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IMemberService
    {
        // OP-01: Registers a new member and returns the generated member ID on success.
        Result<int> RegisterNewMember(MemberDTO dto);

        // OP-02: Performs lazy eligibility validation and returns the member credit snapshot.
        Result<MemberCreditSnapshotDTO> ValidateAndRefreshEligibility(int memberId);

        // Administrative & lifecycle management
        Result UpdateMemberProfile(MemberDTO dto);
        Result RenewMemberCard(int memberId, DateTime newExpiryDate);
        // Result ChangeMemberStatus(int memberId, string newStatus);
        Result ChangeMemberStatus(int memberId, MembershipStatus newStatus);

        // Catalog search
        IEnumerable<MemberDTO> SearchMembersCatalog(string? searchTerm, string? statusFilter, int? typeIdFilter);
    }
}
