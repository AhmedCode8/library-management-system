using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Validators

{
    // الكلاس static لأنه مجرد أداة فحص لا تخزن بيانات
    internal static class MemberTypeValidator
    {
        /// <summary>
        /// تطهير النصوص قبل أي عملية فحص
        /// </summary>
        public static void Sanitize(MemberTypeDTO dto)
        {
            if (dto == null) return;

            // إزالة المسافات الزائدة من البداية والنهاية
            dto.TypeName = dto.TypeName?.Trim() ?? string.Empty;
        }

        /// <summary>
        /// فحص الشروط الرياضية والنصية في الذاكرة (In-Memory Validation)
        /// </summary>
        public static Result Validate(MemberTypeDTO dto)
        {
            // 1. فحص اسم الفئة
            if (string.IsNullOrWhiteSpace(dto.TypeName) || dto.TypeName.Length > 255)
            {
                return Result.Failure("اسم الفئة الائتمانية يجب ألا يكون فارغاً ولا يتجاوز 255 حرفاً.", "ERR_INVALID_TYPENAME");
            }

            // 2. فحص الشروط الرياضية الموجبة قطعياً (> 0)
            if (dto.MaxBooksAllowed <= 0)
            {
                return Result.Failure("الحد الأقصى للكتب المسموح بها يجب أن يكون أكبر من صفر.", "ERR_INVALID_MAX_BOOKS");
            }

            if (dto.LoanDurationDays <= 0)
            {
                return Result.Failure("مدة الإعارة بالأيام يجب أن تكون أكبر من صفر.", "ERR_INVALID_LOAN_DURATION");
            }

            // 3. فحص الشروط الرياضية التي تقبل الصفر (>= 0)
            if (dto.DailyFineAmount < 0)
            {
                return Result.Failure("قيمة الغرامة اليومية لا يمكن أن تكون قيمة سالبة.", "ERR_INVALID_DAILY_FINE");
            }

            if (dto.MaxRenewals < 0)
            {
                return Result.Failure("الحد الأقصى لمرات التجديد لا يمكن أن يكون قيمة سالبة.", "ERR_INVALID_MAX_RENEWALS");
            }

            // إذا مرت كل الفحوصات بنجاح، نرجع صندوقاً أخضر
            return Result.Success();
        }
    }
}