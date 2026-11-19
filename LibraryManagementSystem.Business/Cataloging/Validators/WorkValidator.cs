using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Validators
{
    internal static class WorkValidator
    {
        private const int MaxTitleLength = 500;
        private const int MaxLanguageLength = 100;
        private const int MaxSubjectClassificationLength = 255;
        private const int MaxDeweyDecimalLength = 100;
        private const int MinPublicationYear = 1;

        /// <summary>
        /// Sanitizes and normalizes intellectual work input fields in memory.
        /// </summary>
        public static void Sanitize(WorkDTO dto)
        {
            if (dto == null) return;

            dto.Title = dto.Title?.Trim() ?? string.Empty;
            dto.Language = string.IsNullOrWhiteSpace(dto.Language) ? null : dto.Language.Trim();
            dto.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            dto.SubjectClassification = string.IsNullOrWhiteSpace(dto.SubjectClassification) ? null : dto.SubjectClassification.Trim();
            dto.DeweyDecimal = string.IsNullOrWhiteSpace(dto.DeweyDecimal) ? null : dto.DeweyDecimal.Trim();
        }

        /// <summary>
        /// Validates field lengths, publication year bounds, parent ID, and content type in memory.
        /// </summary>
        public static Result Validate(WorkDTO dto, int currentYear)
        {
            if (dto == null)
            {
                return Result.Failure("Work payload cannot be null.", "ERR_NULL_DTO");
            }

            if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Length > MaxTitleLength)
            {
                return Result.Failure($"Work title is required and must not exceed {MaxTitleLength} characters.", "ERR_INVALID_TITLE");
            }

            if (dto.ParentWorkId.HasValue && dto.ParentWorkId.Value <= 0)
            {
                return Result.Failure("Parent work ID must be a positive integer.", "ERR_INVALID_PARENT_ID");
            }

            if (dto.PublicationYear.HasValue && (dto.PublicationYear.Value < MinPublicationYear || dto.PublicationYear.Value > currentYear + 1))
            {
                return Result.Failure($"Publication year must be between {MinPublicationYear} and {currentYear + 1}.", "ERR_INVALID_PUBLICATION_YEAR");
            }

            if (dto.Language != null && dto.Language.Length > MaxLanguageLength)
            {
                return Result.Failure($"Language must not exceed {MaxLanguageLength} characters.", "ERR_INVALID_LANGUAGE");
            }

            if (dto.SubjectClassification != null && dto.SubjectClassification.Length > MaxSubjectClassificationLength)
            {
                return Result.Failure($"Subject classification must not exceed {MaxSubjectClassificationLength} characters.", "ERR_INVALID_SUBJECT_CLASSIFICATION");
            }

            if (dto.DeweyDecimal != null && dto.DeweyDecimal.Length > MaxDeweyDecimalLength)
            {
                return Result.Failure($"Dewey decimal classification must not exceed {MaxDeweyDecimalLength} characters.", "ERR_INVALID_DEWEY_DECIMAL");
            }

            if (!Enum.IsDefined(dto.ContentType))
            {
                return Result.Failure("The specified content type is invalid.", "ERR_INVALID_CONTENT_TYPE");
            }

            return Result.Success();
        }
    }
}
