namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class MemberTypeRepository
    {
        private const string GetAllQuery = @"
            SELECT 
                type_id, 
                type_name, 
                max_books_allowed, 
                loan_duration_days, 
                daily_fine_amount, 
                max_renewals
            FROM dbo.member_types
            ORDER BY type_id ASC;";

        private const string GetByIdQuery = @"
            SELECT 
                type_id, 
                type_name, 
                max_books_allowed, 
                loan_duration_days, 
                daily_fine_amount, 
                max_renewals
            FROM dbo.member_types
            WHERE type_id = @TypeId;";

        private const string InsertQuery = @"
            INSERT INTO dbo.member_types 
            (
                type_name, 
                max_books_allowed, 
                loan_duration_days, 
                daily_fine_amount, 
                max_renewals
            )
            VALUES 
            (
                @TypeName, 
                @MaxBooksAllowed, 
                @LoanDurationDays, 
                @DailyFineAmount, 
                @MaxRenewals
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        private const string UpdateQuery = @"
            UPDATE dbo.member_types
            SET 
                type_name = @TypeName,
                max_books_allowed = @MaxBooksAllowed,
                loan_duration_days = @LoanDurationDays,
                daily_fine_amount = @DailyFineAmount,
                max_renewals = @MaxRenewals
            WHERE type_id = @TypeId;";

        private const string DeleteQuery = @"
            DELETE FROM dbo.member_types
            WHERE type_id = @TypeId;";

        private const string ExistsByIdQuery = @"
            SELECT CASE 
                WHEN EXISTS (SELECT 1 FROM dbo.member_types WHERE type_id = @TypeId) 
                THEN 1 ELSE 0 
            END;";

        private const string IsNameTakenQuery = @"
            SELECT CASE 
                WHEN EXISTS (
                    SELECT 1 
                    FROM dbo.member_types 
                    WHERE type_name = @TypeName 
                      AND (@ExcludeId IS NULL OR type_id <> @ExcludeId)
                ) 
                THEN 1 ELSE 0 
            END;";

        private const string HasLinkedMembersQuery = @"
            SELECT CASE 
                WHEN EXISTS (SELECT 1 FROM dbo.members WHERE type_id = @TypeId) 
                THEN 1 ELSE 0 
            END;";
    }
}
