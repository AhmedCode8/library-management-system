namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class AuthorRepository
    {
        // =========================================================================
        // 1. Core Write & Lifecycle Queries
        // =========================================================================

        // 1. Insert a new author record and return the generated identity
        private const string InsertAuthorQuery = @"
            INSERT INTO dbo.authors
            (
                full_name,
                nationality,
                bio,
                is_active,
                created_at
            )
            VALUES
            (
                @FullName,
                @Nationality,
                @Bio,
                @IsActive,
                @CreatedAt
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        // 2. Update active author metadata and stamp updated_at
        private const string UpdateAuthorQuery = @"
            UPDATE dbo.authors
            SET
                full_name = @FullName,
                nationality = @Nationality,
                bio = @Bio,
                updated_at = GETDATE()
            WHERE author_id = @AuthorId
              AND is_active = 1;";

        // 3. Soft-deactivate or reactivate an author (Strict No-DELETE Policy)
        private const string SetAuthorActiveStatusQuery = @"
            UPDATE dbo.authors
            SET
                is_active = @IsActive,
                updated_at = GETDATE()
            WHERE author_id = @AuthorId
              AND is_active <> @IsActive;";

        // =========================================================================
        // 2. Defensive & OP-04 Eligibility Guards
        // =========================================================================

        // 4. Verify author existence and active status (mandatory OP-04 gate)
        private const string ExistsAndIsActiveQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.authors
                    WHERE author_id = @AuthorId AND is_active = 1
                )
                THEN 1 ELSE 0
            END;";

        // 5. Check for duplicate author identity (FullName + Nationality)
        private const string IsAuthorIdentityTakenQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.authors
                    WHERE full_name = @FullName
                      AND ((@Nationality IS NULL AND nationality IS NULL) OR nationality = @Nationality)
                      AND (@ExcludeAuthorId IS NULL OR author_id <> @ExcludeAuthorId)
                )
                THEN 1 ELSE 0
            END;";

        // =========================================================================
        // 3. Read & Catalog Search Queries
        // =========================================================================

        // 6. Retrieve a single author by primary key
        private const string GetByIdQuery = @"
            SELECT
                author_id, full_name, nationality, bio,
                is_active, created_at, updated_at
            FROM dbo.authors
            WHERE author_id = @AuthorId;";

        // 7. Search authors catalog with optional name, nationality, and active filters
        private const string SearchAuthorsQuery = @"
            SELECT
                author_id, full_name, nationality, bio,
                is_active, created_at, updated_at
            FROM dbo.authors
            WHERE (@SearchTerm IS NULL OR full_name LIKE '%' + @SearchTerm + '%')
              AND (@Nationality IS NULL OR nationality = @Nationality)
              AND (@IsActive IS NULL OR is_active = @IsActive)
            ORDER BY full_name ASC;";
    }
}
