using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Extensions.Contracts
{
    public interface IMemberTypeRepository
    {
        // Read
        IEnumerable<MemberTypeDTO> GetAll();
        MemberTypeDTO? GetById(int typeId);

        // Create
        int Insert(MemberTypeDTO dto);

        // Update
        bool Update(MemberTypeDTO dto);

        // Delete
        bool Delete(int typeId);

        // Integrity & Validation Checks
        bool ExistsById(int typeId);
        bool IsNameTaken(string typeName, int? excludeId = null);
        bool HasLinkedMembers(int typeId);
    }
}
