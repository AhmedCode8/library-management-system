using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Business.Validators

{
    internal static class MemberValidator
    {
        /// <summary>
        /// تطهير وتوحيد المدخلات القياسية (Data Normalization & Sanitization)
        /// </summary>
        public static void Sanitize(MemberDTO dto)
        {
            if (dto == null) return;

            // تحويل الرقم الجامعي لأحرف كبيرة وإزالة المسافات
            dto.UniversityId = dto.UniversityId?.Trim().ToUpperInvariant() ?? string.Empty;

            // تنظيف الاسم
            dto.FullName = dto.FullName?.Trim() ?? string.Empty;

            // تحويل البريد الإلكتروني لأحرف صغيرة لمنع التكرار الخفي
            dto.Email = dto.Email?.Trim().ToLowerInvariant() ?? string.Empty;

            // تحويل النصوص الفارغة اختيارياً إلى null صريح كما نصت الوثيقة
            dto.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
            dto.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
        }

        /// <summary>
        /// حارس السقوف النصية والتنسيق والتسلسل الزمني (In-Memory Validation)
        /// </summary>
        public static Result ValidateForRegistration(MemberDTO dto, DateTime today)
        {
            // 1. فحص الرقم الجامعي (إجباري، الحد الأقصى 100)
            if (string.IsNullOrWhiteSpace(dto.UniversityId) || dto.UniversityId.Length > 100)
            {
                return Result.Failure("الرقم الجامعي إجباري ولا يمكن أن يتجاوز 100 حرف.", "ERR_INVALID_UNIV_ID");
            }

            // 2. فحص الاسم الكامل (إجباري، الحد الأقصى 255)
            if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Length > 255)
            {
                return Result.Failure("الاسم الكامل إجباري ولا يمكن أن يتجاوز 255 حرفاً.", "ERR_INVALID_NAME");
            }

            // 3. فحص البريد الإلكتروني (إجباري، الحد الأقصى 255، صيغة صحيحة)
            if (string.IsNullOrWhiteSpace(dto.Email) || dto.Email.Length > 255 || !IsValidEmail(dto.Email))
            {
                return Result.Failure("البريد الإلكتروني المدخل غير صالح أو يتجاوز 255 حرفاً.", "ERR_INVALID_EMAIL");
            }

            // 4. فحص رقم الهاتف (اختياري، وإن وُجد لا يتجاوز 50)
            if (dto.PhoneNumber != null && dto.PhoneNumber.Length > 50)
            {
                return Result.Failure("رقم الهاتف لا يمكن أن يتجاوز 50 حرفاً.", "ERR_INVALID_PHONE");
            }

            // 5. فحص العنوان (اختياري، وإن وُجد لا يتجاوز 500)
            if (dto.Address != null && dto.Address.Length > 500)
            {
                return Result.Failure("العنوان لا يمكن أن يتجاوز 500 حرف.", "ERR_INVALID_ADDRESS");
            }

            // 6. فحص مبدئي للفئة الائتمانية (يجب إرسال رقم موجب قبل فحص وجوده في قاعدة البيانات)
            if (dto.TypeId <= 0)
            {
                return Result.Failure("يجب اختيار فئة ائتمانية صالحة للعضو.", "ERR_INVALID_TYPE_ID");
            }

            // 7. قاعدة التسلسل الزمني للصلاحية: يجب أن يكون الانتهاء في المستقبل
            if (dto.ExpiryDate.Date <= today.Date)
            {
                return Result.Failure("تاريخ انتهاء الصلاحية يجب أن يكون في المستقبل (أكبر من تاريخ اليوم).", "ERR_INVALID_EXPIRY_DATE");
            }

            return Result.Success();
        }

        /// <summary>
        /// دالة مساعدة لفحص صيغة البريد الإلكتروني بسرعة في الذاكرة
        /// </summary>
        private static bool IsValidEmail(string email)
        {
            // فحص سريع ومباشر لصيغة البريد الإلكتروني
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }
    }
}