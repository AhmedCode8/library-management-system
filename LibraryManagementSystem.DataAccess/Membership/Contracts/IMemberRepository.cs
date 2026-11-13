using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Extensions.Contracts
{
    public interface IMemberRepository
    {
        // ➕ الإنشاء (OP-01)
        int InsertMember(MemberDTO dto);

        // 📖 القراءة الأساسية والمتقدمة
        MemberDTO? GetById(int memberId);
        MemberDTO? GetByUniversityId(string universityId);
        IEnumerable<MemberDTO> SearchMembers(string? searchTerm, string? statusFilter, int? typeIdFilter);

        // ✏️ التحديث الإداري
        bool UpdateProfile(MemberDTO dto);
        bool RenewMembership(int memberId, DateTime newExpiryDate);

        // ⚡ عمليات OP-02 (الفحص الكسول)
        // يجب إنشاء كلاس MemberCreditSnapshotDTO لاحقاً لتمثيل ناتج القراءة المدمجة
        MemberCreditSnapshotDTO? GetMemberWithCreditPolicy(int memberId);
        MemberCreditSnapshotDTO? GetMemberWithCreditPolicyByUniversityId(string universityId);
        bool MarkMemberAsExpired(int memberId);

        // 🛡️ عمليات الحالة والتحقق الدفاعي
        bool UpdateMemberStatus(int memberId, string newStatus);

        // قد يعيد هذا التوقيع bool أو tuple بحسب تصميمك الدقيق لاحقاً، لكن الوثيقة ذكرت تفصيل الحقل
        // للاحتفاظ بالبساطة في الـ DAL يمكن إرجاع string يحمل اسم الحقل المكرر أو null
        string? IsUniversityIdOrEmailTaken(string universityId, string email, int? excludeId = null);
    }
}
