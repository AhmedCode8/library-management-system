using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class MemberTypeService : IMemberTypeService
    {
        private readonly IMemberTypeRepository _memberTypeRepo;

        // Constructor dependency injection
        public MemberTypeService(IMemberTypeRepository memberTypeRepo)
        {
            ArgumentNullException.ThrowIfNull(memberTypeRepo, nameof(memberTypeRepo));
            _memberTypeRepo = memberTypeRepo;
        }

        // =========================================================================
        // 1. Read Policies (read-only retrieval without validation)
        // =========================================================================
        public IEnumerable<MemberTypeDTO> GetAllPolicies()
        {
            return _memberTypeRepo.GetAll();
        }

        // =========================================================================
        // 2. Create Policy (CreatePolicy)
        // =========================================================================
        public Result<int> CreatePolicy(MemberTypeDTO dto)
        {
            if (dto == null)
                return Result<int>.Failure("Membership type payload cannot be null.", "ERR_NULL_DTO");

            // Step 1: Sanitize and validate input in memory
            MemberTypeValidator.Sanitize(dto);
            Result validationResult = MemberTypeValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                // Return validation failure immediately without hitting the database
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Step 2: Check uniqueness in the database
            if (_memberTypeRepo.IsNameTaken(dto.TypeName, null))
            {
                return Result<int>.Failure($"A membership type named '{dto.TypeName}' already exists.", "ERR_DUPLICATE_NAME");
            }

            // Step 3: Persist new policy
            int newTypeId = _memberTypeRepo.Insert(dto);

            if (newTypeId > 0)
                return Result<int>.Success(newTypeId);
            else
                return Result<int>.Failure("An unexpected error occurred while saving the membership type to the database.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // 3. Update Policy (UpdatePolicy)
        // =========================================================================
        public Result UpdatePolicy(MemberTypeDTO dto)
        {
            if (dto == null || dto.TypeId <= 0)
                return Result.Failure("Membership type data is invalid or TypeId is missing.", "ERR_INVALID_DTO");

            // Step 1: Sanitize and validate input
            MemberTypeValidator.Sanitize(dto);
            Result validationResult = MemberTypeValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                return Result.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Step 2: Verify the target policy exists
            if (!_memberTypeRepo.ExistsById(dto.TypeId))
            {
                return Result.Failure("The requested membership type was not found.", "ERR_TYPE_NOT_FOUND");
            }

            // Step 3: Check name uniqueness excluding the current policy
            if (_memberTypeRepo.IsNameTaken(dto.TypeName, dto.TypeId))
            {
                return Result.Failure($"The name '{dto.TypeName}' is already assigned to another membership type.", "ERR_DUPLICATE_NAME");
            }

            // Step 4: Persist updates
            bool isUpdated = _memberTypeRepo.Update(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("No records were updated; the membership type may have been deleted concurrently.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 4. Safe Delete (DeletePolicy)
        // =========================================================================
        public Result DeletePolicy(int typeId)
        {
            if (typeId <= 0)
                return Result.Failure("Invalid membership type ID.", "ERR_INVALID_ID");

            // Step 1: Verify the target policy exists
            if (!_memberTypeRepo.ExistsById(typeId))
            {
                return Result.Failure("Membership type does not exist.", "ERR_TYPE_NOT_FOUND");
            }

            // Step 2: Referential integrity guard
            if (_memberTypeRepo.HasLinkedMembers(typeId))
            {
                // Reject deletion if any members are linked to this policy
                return Result.Failure("Cannot delete this membership type because active or suspended members are still linked to it. Reassign those members first.", "ERR_HAS_LINKED_MEMBERS");
            }

            // Step 3: Execute deletion
            bool isDeleted = _memberTypeRepo.Delete(typeId);

            return isDeleted
                ? Result.Success()
                : Result.Failure("Failed to delete the membership type from the database.", "ERR_DB_DELETE");
        }
    }
}