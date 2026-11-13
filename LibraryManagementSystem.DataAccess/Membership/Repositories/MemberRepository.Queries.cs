namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class MemberRepository
    {
        private const string InsertMemberQuery = @"
            INSERT INTO dbo.members 
            (
                university_id, 
                full_name, 
                email, 
                phone_number, 
                address, 
                gender, 
                type_id, 
                status, 
                registration_date, 
                expiry_date, 
                created_at
            )
            VALUES 
            (
                @UniversityId, 
                @FullName, 
                @Email, 
                @PhoneNumber, 
                @Address, 
                @Gender, 
                @TypeId, 
                @Status, 
                @RegistrationDate, 
                @ExpiryDate, 
                @CreatedAt
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        private const string GetByIdQuery = @"
            SELECT 
                member_id, 
                university_id, 
                full_name, 
                email, 
                phone_number, 
                address, 
                gender, 
                type_id, 
                status, 
                registration_date, 
                expiry_date, 
                created_at, 
                updated_at
            FROM dbo.members
            WHERE member_id = @MemberId;";

        private const string GetByUniversityIdQuery = @"
            SELECT 
                member_id, 
                university_id, 
                full_name, 
                email, 
                phone_number, 
                address, 
                gender, 
                type_id, 
                status, 
                registration_date, 
                expiry_date, 
                created_at, 
                updated_at
            FROM dbo.members
            WHERE university_id = @UniversityId;";

        private const string SearchMembersQuery = @"
            SELECT 
                member_id, 
                university_id, 
                full_name, 
                email, 
                phone_number, 
                address, 
                gender, 
                type_id, 
                status, 
                registration_date, 
                expiry_date, 
                created_at, 
                updated_at
            FROM dbo.members
            WHERE (@SearchTerm IS NULL OR full_name LIKE '%' + @SearchTerm + '%' OR university_id LIKE '%' + @SearchTerm + '%' OR email LIKE '%' + @SearchTerm + '%')
              AND (@Status IS NULL OR status = @Status)
              AND (@TypeId IS NULL OR type_id = @TypeId);";

        private const string UpdateProfileQuery = @"
            UPDATE dbo.members
            SET 
                full_name = @FullName,
                email = @Email,
                phone_number = @PhoneNumber,
                address = @Address,
                gender = @Gender,
                type_id = @TypeId,
                updated_at = GETDATE()
            WHERE member_id = @MemberId;";

        private const string RenewMembershipQuery = @"
            UPDATE dbo.members
            SET 
                expiry_date = @NewExpiryDate,
                status = CASE 
                            WHEN status = 'EXPIRED' THEN 'ACTIVE' 
                            ELSE status 
                         END,
                updated_at = @UpdatedAt
            WHERE member_id = @MemberId;";

        // Split joined queries by lookup key (MemberId vs UniversityId) to ensure Index Seek execution
        private const string GetMemberWithCreditPolicyByIdQuery = @"
            SELECT 
                m.member_id, m.university_id, m.full_name, m.email, m.phone_number, 
                m.address, m.gender, m.type_id, m.status, m.registration_date, 
                m.expiry_date, m.created_at, m.updated_at,
                t.type_name, t.max_books_allowed, t.loan_duration_days, 
                t.daily_fine_amount, t.max_renewals
            FROM dbo.members m
            INNER JOIN dbo.member_types t ON m.type_id = t.type_id
            WHERE m.member_id = @MemberId;";

        private const string GetMemberWithCreditPolicyByUniversityIdQuery = @"
            SELECT 
                m.member_id, m.university_id, m.full_name, m.email, m.phone_number, 
                m.address, m.gender, m.type_id, m.status, m.registration_date, 
                m.expiry_date, m.created_at, m.updated_at,
                t.type_name, t.max_books_allowed, t.loan_duration_days, 
                t.daily_fine_amount, t.max_renewals
            FROM dbo.members m
            INNER JOIN dbo.member_types t ON m.type_id = t.type_id
            WHERE m.university_id = @UniversityId;";

        // Guard against redundant updates and set updated_at directly via GETDATE()
        private const string MarkMemberAsExpiredQuery = @"
            UPDATE dbo.members
            SET 
                status = 'EXPIRED',
                updated_at = GETDATE()
            WHERE member_id = @MemberId 
              AND status <> 'EXPIRED';";

        private const string UpdateMemberStatusQuery = @"
            UPDATE dbo.members
            SET 
                status = @NewStatus,
                updated_at = GETDATE()
            WHERE member_id = @MemberId;";

        private const string IsUniversityIdOrEmailTakenQuery = @"
            SELECT CASE 
                WHEN EXISTS (
                    SELECT 1 
                    FROM dbo.members 
                    WHERE (university_id = @UniversityId OR email = @Email) 
                      AND (@ExcludeId IS NULL OR member_id <> @ExcludeId)
                ) 
                THEN 1 ELSE 0 
            END;";
    }
}