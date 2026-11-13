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

        // حقن التبعية (Dependency Injection): هنا نستلم "أدوات المطبخ" (DAL)
        public MemberTypeService(IMemberTypeRepository memberTypeRepo)
        {
            ArgumentNullException.ThrowIfNull(memberTypeRepo, nameof(memberTypeRepo));
            _memberTypeRepo = memberTypeRepo;
        }

        // =========================================================================
        // 📖 1. قراءة السياسات (مباشرة بدون فحص لأنها قراءة فقط)
        // =========================================================================
        public IEnumerable<MemberTypeDTO> GetAllPolicies()
        {
            return _memberTypeRepo.GetAll();
        }

        // =========================================================================
        // ➕ 2. إنشاء سياسة جديدة (CreatePolicy)
        // =========================================================================
        public Result<int> CreatePolicy(MemberTypeDTO dto)
        {
            if (dto == null)
                return Result<int>.Failure("البيانات المرسلة فارغة.", "ERR_NULL_DTO");

            // الخطوة 1: التنسيق والتطهير (Sanitize) والفحص الشكلي (Validate)
            MemberTypeValidator.Sanitize(dto);
            Result validationResult = MemberTypeValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                // إذا فشل حارس الجمارك، نرجع رسالته فوراً للواجهة
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // الخطوة 2: الفحص العميق لحماية التفرد (Database Check)
            if (_memberTypeRepo.IsNameTaken(dto.TypeName, null))
            {
                return Result<int>.Failure($"الفئة الائتمانية بالاسم '{dto.TypeName}' موجودة مسبقاً.", "ERR_DUPLICATE_NAME");
            }

            // الخطوة 3: التنفيذ
            int newTypeId = _memberTypeRepo.Insert(dto);

            if (newTypeId > 0)
                return Result<int>.Success(newTypeId);
            else
                return Result<int>.Failure("حدث خطأ غير متوقع أثناء حفظ الفئة في قاعدة البيانات.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // ✏️ 3. تحديث سياسة موجودة (UpdatePolicy)
        // =========================================================================
        public Result UpdatePolicy(MemberTypeDTO dto)
        {
            if (dto == null || dto.TypeId <= 0)
                return Result.Failure("بيانات الفئة غير صالحة أو المعرف مفقود.", "ERR_INVALID_DTO");

            // الخطوة 1: التنسيق والفحص الشكلي
            MemberTypeValidator.Sanitize(dto);
            Result validationResult = MemberTypeValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                return Result.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // الخطوة 2: فحص الوجود (هل الفئة موجودة أصلاً؟)
            if (!_memberTypeRepo.ExistsById(dto.TypeId))
            {
                return Result.Failure("الفئة الائتمانية المراد تعديلها غير موجودة في النظام.", "ERR_TYPE_NOT_FOUND");
            }

            // الخطوة 3: حماية التفرد المتقدم (استثناء الفئة الحالية من الفحص)
            if (_memberTypeRepo.IsNameTaken(dto.TypeName, dto.TypeId))
            {
                return Result.Failure($"لا يمكن استخدام الاسم '{dto.TypeName}' لأنه مستخدم في فئة أخرى.", "ERR_DUPLICATE_NAME");
            }

            // الخطوة 4: التنفيذ
            bool isUpdated = _memberTypeRepo.Update(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("لم يتم تحديث أي بيانات. قد تكون الفئة قد حُذفت بواسطة مستخدم آخر.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 🗑️ 4. الحذف الآمن (DeletePolicy) - قانون حساس ⚠️
        // =========================================================================
        public Result DeletePolicy(int typeId)
        {
            if (typeId <= 0)
                return Result.Failure("معرف الفئة غير صالح.", "ERR_INVALID_ID");

            // الخطوة 1: فحص الوجود
            if (!_memberTypeRepo.ExistsById(typeId))
            {
                return Result.Failure("الفئة الائتمانية غير موجودة أساساً.", "ERR_TYPE_NOT_FOUND");
            }

            // الخطوة 2: حماية التكامل المرجعي (Referential Integrity Guard)
            if (_memberTypeRepo.HasLinkedMembers(typeId))
            {
                // الرفض القطعي إذا كان هناك أعضاء مرتبطون
                return Result.Failure("لا يمكن حذف هذه الفئة لوجود أعضاء (نشطين أو موقوفين) مرتبطين بها. يرجى تغيير فئاتهم أولاً.", "ERR_HAS_LINKED_MEMBERS");
            }

            // الخطوة 3: التنفيذ الآمن
            bool isDeleted = _memberTypeRepo.Delete(typeId);

            return isDeleted
                ? Result.Success()
                : Result.Failure("فشل حذف الفئة الائتمانية من قاعدة البيانات.", "ERR_DB_DELETE");
        }
    }
}