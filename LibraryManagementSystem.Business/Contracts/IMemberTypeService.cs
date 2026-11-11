using LibraryManagementSystem.BusinessLogic.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IMemberTypeService
    {
        // 📖 قراءة السياسات (للواجهات والقوائم المنسدلة)
        IEnumerable<MemberTypeDTO> GetAllPolicies();

        // ➕ إنشاء سياسة جديدة (يعيد TypeId الجديد)
        Result<int> CreatePolicy(MemberTypeDTO dto);

        // ✏️ تحديث سياسة
        Result UpdatePolicy(MemberTypeDTO dto);

        // 🗑️ حذف سياسة (سيرفض الحذف إذا كان هناك أعضاء مرتبطون)
        Result DeletePolicy(int typeId);
    }
}
