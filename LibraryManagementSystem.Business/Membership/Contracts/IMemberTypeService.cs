using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IMemberTypeService
    {
        // Retrieves all membership policies (e.g., for UI lists and dropdowns).
        IEnumerable<MemberTypeDTO> GetAllPolicies();

        // Creates a new membership policy and returns the generated TypeId.
        Result<int> CreatePolicy(MemberTypeDTO dto);

        // Updates an existing membership policy.
        Result UpdatePolicy(MemberTypeDTO dto);

        // Deletes a membership policy (rejected if any members are still linked to it).
        Result DeletePolicy(int typeId);
    }
}
