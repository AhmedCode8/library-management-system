using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class MemberService : IMemberService
    {
        private readonly IMemberRepository _memberRepo;
        private readonly IMemberTypeRepository _memberTypeRepo;

        // حقن التبعيات (Dependency Injection)
        public MemberService(IMemberRepository memberRepo, IMemberTypeRepository memberTypeRepo)
        {
            ArgumentNullException.ThrowIfNull(memberRepo, nameof(memberRepo));
            ArgumentNullException.ThrowIfNull(memberTypeRepo, nameof(memberTypeRepo));

            _memberRepo = memberRepo;
            _memberTypeRepo = memberTypeRepo;
        }

        // =========================================================================
        // ➕ OP-01: تسجيل عضو جديد (RegisterNewMember)
        // =========================================================================
        public Result<int> RegisterNewMember(MemberDTO dto)
        {
            if (dto == null)
                return Result<int>.Failure("بيانات العضو المرسلة فارغة.", "ERR_NULL_DTO");

            DateTime now = DateTime.Now;

            // الخطوة 1: التطهير والفحص الشكلي والزمني في الذاكرة
            MemberValidator.Sanitize(dto);
            Result validationResult = MemberValidator.ValidateForRegistration(dto, now);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // الخطوة 2: الشرط العلائقي (الإلزام الفئوي) - هل الفئة موجودة؟
            if (!_memberTypeRepo.ExistsById(dto.TypeId))
            {
                return Result<int>.Failure("الفئة الائتمانية المختارة غير صالحة أو غير موجودة.", "ERR_INVALID_TYPE_ID");
            }

            // الخطوة 3: حماية تفرد الهوية المزدوج (فحص الإيميل والرقم الجامعي)
            string? conflictField = _memberRepo.IsUniversityIdOrEmailTaken(dto.UniversityId, dto.Email, null);
            if (conflictField != null)
            {
                string conflictMessage = conflictField == "UniversityIdOrEmail"
                    ? "الرقم الجامعي أو البريد الإلكتروني مستخدم مسبقاً لعضو آخر."
                    : "يوجد تعارض في بيانات الهوية.";
                return Result<int>.Failure(conflictMessage, "ERR_DUPLICATE_IDENTITY");
            }

            // الخطوة 4: فرض القيم السيادية (تجاهل واجهة المستخدم)
            dto.Status = MembershipStatus.Active;
            dto.RegistrationDate = now.Date;
            dto.CreatedAt = now;
            dto.UpdatedAt = null;

            // الخطوة 5: التنفيذ
            int newMemberId = _memberRepo.InsertMember(dto);

            if (newMemberId > 0)
                return Result<int>.Success(newMemberId);
            else
                return Result<int>.Failure("حدث خطأ أثناء حفظ العضو في قاعدة البيانات.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // ⚡ OP-02: الفحص الكسول لصلاحية العضوية (ValidateAndRefreshEligibility)
        // =========================================================================
        public Result<MemberCreditSnapshotDTO> ValidateAndRefreshEligibility(int memberId)
        {
            if (memberId <= 0)
                return Result<MemberCreditSnapshotDTO>.Failure("معرف العضو غير صالح.", "ERR_INVALID_ID");

            // الخطوة 1: جلب البيانات المدمجة
            MemberCreditSnapshotDTO? snapshot = _memberRepo.GetMemberWithCreditPolicy(memberId);
            if (snapshot == null)
            {
                return Result<MemberCreditSnapshotDTO>.Failure("العضو غير موجود في النظام.", "ERR_MEMBER_NOT_FOUND");
            }

            // الخطوة 2: فحص الإيقاف (الأولوية القصوى للـ Suspended)
            if (snapshot.Status == MembershipStatus.Suspended)
            {
                return Result<MemberCreditSnapshotDTO>.Failure("العضو موقوف إدارياً/مالياً. يُسمح له فقط بإرجاع الكتب وتسديد الغرامات.", "ERR_MEMBER_SUSPENDED");
            }

            // الخطوة 3: الفحص الزمني الكسول وتحديث الحالة إن لزم الأمر
            if (snapshot.ExpiryDate.Date < DateTime.Now.Date)
            {
                if (snapshot.Status != MembershipStatus.Expired)
                {
                    // التدخل الذكي: تحديث الحالة في قاعدة البيانات إلى منتهي
                    _memberRepo.MarkMemberAsExpired(memberId);
                    snapshot.Status = MembershipStatus.Expired; // تحديث النسخة في الذاكرة أيضاً
                }

                return Result<MemberCreditSnapshotDTO>.Failure("بطاقة العضوية منتهية الصلاحية. يرجى التجديد.", "ERR_MEMBERSHIP_EXPIRED");
            }

            // الخطوة 4: العبور الآمن
            return Result<MemberCreditSnapshotDTO>.Success(snapshot);
        }

        // =========================================================================
        // ✏️ الإدارة الرقابية: تحديث الملف الشخصي
        // =========================================================================
        public Result UpdateMemberProfile(MemberDTO dto)
        {
            if (dto == null || dto.MemberId <= 0)
                return Result.Failure("بيانات العضو غير صالحة أو المعرف مفقود.", "ERR_INVALID_DTO");

            // 1. التطهير والفحص الشكلي (سنستخدم نفس دالة التسجيل مؤقتاً، أو يمكنك إنشاء ValidateForUpdate لاحقاً)
            MemberValidator.Sanitize(dto);
            Result validationResult = MemberValidator.ValidateForRegistration(dto, DateTime.MinValue); // تجاوز فحص التاريخ هنا لأنه تحديث
            if (validationResult.IsFailure && validationResult.ErrorCode != "ERR_INVALID_EXPIRY_DATE")
            {
                return Result.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // 2. التحقق من وجود العضو
            var existingMember = _memberRepo.GetById(dto.MemberId);
            if (existingMember == null)
                return Result.Failure("العضو غير موجود.", "ERR_MEMBER_NOT_FOUND");

            // 3. التحقق من وجود الفئة
            if (!_memberTypeRepo.ExistsById(dto.TypeId))
                return Result.Failure("الفئة الائتمانية المختارة غير صالحة.", "ERR_INVALID_TYPE_ID");

            // 4. حماية تفرد الهوية المزدوج (مع استثناء العضو الحالي)
            string? conflictField = _memberRepo.IsUniversityIdOrEmailTaken(dto.UniversityId, dto.Email, dto.MemberId);
            if (conflictField != null)
                return Result.Failure("الرقم الجامعي أو البريد الإلكتروني مستخدم مسبقاً لعضو آخر.", "ERR_DUPLICATE_IDENTITY");

            // 5. التنفيذ
            bool isUpdated = _memberRepo.UpdateProfile(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("لم يتم تحديث أي بيانات.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // ✏️ الإدارة الرقابية: تجديد بطاقة العضوية (Edge Case Rule)
        // =========================================================================
        public Result RenewMemberCard(int memberId, DateTime newExpiryDate)
        {
            if (memberId <= 0)
                return Result.Failure("معرف العضو غير صالح.", "ERR_INVALID_ID");

            // الخطوة 1: الفحص الزمني
            if (newExpiryDate.Date <= DateTime.Now.Date)
                return Result.Failure("تاريخ الانتهاء الجديد يجب أن يكون أكبر من تاريخ اليوم.", "ERR_INVALID_EXPIRY_DATE");

            // الخطوة 2: فحص الحالة الحالية (التدخل الذكي)
            var existingMember = _memberRepo.GetById(memberId);
            if (existingMember == null)
                return Result.Failure("العضو غير موجود.", "ERR_MEMBER_NOT_FOUND");

            // الخطوة 3: التنفيذ (تحديث التاريخ)
            bool isRenewed = _memberRepo.RenewMembership(memberId, newExpiryDate);
            if (!isRenewed)
                return Result.Failure("حدث خطأ أثناء تجديد البطاقة.", "ERR_DB_UPDATE");

            // الخطوة 4: إدارة الحالة بناءً على حالة العضو قبل التجديد
            if (existingMember.Status == MembershipStatus.Expired)
            {
                // إذا كان منتهياً فقط، نعيده نشطاً
                _memberRepo.UpdateMemberStatus(memberId, MembershipStatus.Active.ToString());
            }
            // ملاحظة: إذا كان Suspended، سيتجدد تاريخه لكن سيبقى Suspended كما نصت الوثيقة.

            return Result.Success();
        }

        // =========================================================================
        // ✏️ الإدارة الرقابية: تغيير حالة العضو يدوياً
        // =========================================================================
        public Result ChangeMemberStatus(int memberId, string newStatus)
        {
            if (memberId <= 0 || string.IsNullOrWhiteSpace(newStatus))
                return Result.Failure("بيانات غير صالحة.", "ERR_INVALID_DATA");

            // يمكن إضافة فحوصات إضافية هنا (مثلاً التأكد أن الحالة الجديدة صالحة)
            bool isUpdated = _memberRepo.UpdateMemberStatus(memberId, newStatus);

            return isUpdated
               ? Result.Success()
               : Result.Failure("حدث خطأ أثناء تغيير الحالة.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 🔍 البحث (SearchMembersCatalog)
        // =========================================================================
        public IEnumerable<MemberDTO> SearchMembersCatalog(string? searchTerm, string? statusFilter, int? typeIdFilter)
        {
            // تنظيف نص البحث
            searchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            statusFilter = string.IsNullOrWhiteSpace(statusFilter) ? null : statusFilter.Trim();

            return _memberRepo.SearchMembers(searchTerm, statusFilter, typeIdFilter);
        }
    }
}