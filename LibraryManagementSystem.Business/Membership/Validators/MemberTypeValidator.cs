using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Validators

{
    // Static utility class for stateless validation
    internal static class MemberTypeValidator
    {
        /// <summary>
        /// Sanitizes string inputs prior to validation.
        /// </summary>
        public static void Sanitize(MemberTypeDTO dto)
        {
            if (dto == null) return;

            // Trim leading and trailing whitespace
            dto.TypeName = dto.TypeName?.Trim() ?? string.Empty;
        }

        /// <summary>
        /// Performs in-memory validation of membership policy constraints and numeric bounds.
        /// </summary>
        public static Result Validate(MemberTypeDTO dto)
        {
            // 1. Validate policy type name
            if (string.IsNullOrWhiteSpace(dto.TypeName) || dto.TypeName.Length > 255)
            {
                return Result.Failure("Membership type name is required and must not exceed 255 characters.", "ERR_INVALID_TYPENAME");
            }

            // 2. Validate strictly positive numeric bounds (> 0)
            if (dto.MaxBooksAllowed <= 0)
            {
                return Result.Failure("Maximum allowed books must be greater than zero.", "ERR_INVALID_MAX_BOOKS");
            }

            if (dto.LoanDurationDays <= 0)
            {
                return Result.Failure("Loan duration in days must be greater than zero.", "ERR_INVALID_LOAN_DURATION");
            }

            // 3. Validate non-negative numeric bounds (>= 0)
            if (dto.DailyFineAmount < 0)
            {
                return Result.Failure("Daily fine amount cannot be negative.", "ERR_INVALID_DAILY_FINE");
            }

            if (dto.MaxRenewals < 0)
            {
                return Result.Failure("Maximum renewals cannot be negative.", "ERR_INVALID_MAX_RENEWALS");
            }

            // All validation checks passed
            return Result.Success();
        }
    }
}