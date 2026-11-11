using LibraryManagementSystem.BusinessLogic.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IMemberService
    {
        // ➕ OP-01: تسجيل عضو جديد (تعيد رقم العضو الجديد إذا نجحت)
        Result<int> RegisterNewMember(MemberDTO dto);

        // ⚡ OP-02: الفحص الكسول وإرجاع الأهلية (تعيد بيانات العضو مع فئته)
        Result<MemberCreditSnapshotDTO> ValidateAndRefreshEligibility(int memberId);

        // ✏️ الإدارة الرقابية
        Result UpdateMemberProfile(MemberDTO dto);
        Result RenewMemberCard(int memberId, DateTime newExpiryDate);
        Result ChangeMemberStatus(int memberId, string newStatus);

        // 🔍 البحث
        IEnumerable<MemberDTO> SearchMembersCatalog(string? searchTerm, string? statusFilter, int? typeIdFilter);
    }
}
