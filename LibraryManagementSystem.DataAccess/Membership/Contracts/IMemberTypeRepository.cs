using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Extensions.Contracts
{
    public interface IMemberTypeRepository
    {
        // 📖 القراءة (Read)
        IEnumerable<MemberTypeDTO> GetAll();
        MemberTypeDTO? GetById(int typeId);

        // ➕ الإنشاء (Create)
        int Insert(MemberTypeDTO dto);

        // ✏️ التحديث (Update)
        bool Update(MemberTypeDTO dto);

        // 🗑️ الحذف المحمي (Delete)
        bool Delete(int typeId);

        // 🛡️ التحقق المخصص
        bool ExistsById(int typeId);
        bool IsNameTaken(string typeName, int? excludeId = null);
        bool HasLinkedMembers(int typeId);
    }
}
