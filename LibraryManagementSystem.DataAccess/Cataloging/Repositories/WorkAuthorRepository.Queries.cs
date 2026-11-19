namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class WorkAuthorRepository
    {
        // =========================================================================
        // 1. Core Assignment Write Queries (OP-04)
        // =========================================================================

        // 1. Assign a contributor to an intellectual work with a specific role (OP-04 core)
        private const string InsertWorkAuthorQuery = @"
            INSERT INTO dbo.work_authors
            (
                work_id,
                author_id,
                role
            )
            VALUES
            (
                @WorkId,
                @AuthorId,
                @Role
            );";

        // 2. Remove a specific composite work-author-role assignment
        private const string DeleteWorkAuthorQuery = @"
            DELETE FROM dbo.work_authors
            WHERE work_id = @WorkId
              AND author_id = @AuthorId
              AND role = @Role;";

        // 3. Update an existing contributor's role in place
        private const string UpdateContributorRoleQuery = @"
            UPDATE dbo.work_authors
            SET role = @NewRole
            WHERE work_id = @WorkId
              AND author_id = @AuthorId
              AND role = @OldRole;";

        // =========================================================================
        // 2. Triplet & Referential Integrity Guards
        // =========================================================================

        // 4. Proactively check whether the composite triplet (work_id, author_id, role) already exists
        private const string ExistsAssignmentQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.work_authors
                    WHERE work_id = @WorkId
                      AND author_id = @AuthorId
                      AND role = @Role
                )
                THEN 1 ELSE 0
            END;";

        // 5. Check whether an intellectual work has at least one assigned contributor (used by OP-06 & OP-07)
        private const string HasAnyContributorsQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.work_authors
                    WHERE work_id = @WorkId
                )
                THEN 1 ELSE 0
            END;";

        // 6. Check whether an author is linked to any active intellectual works before deactivation
        private const string HasLinkedActiveWorksQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.work_authors wa
                    INNER JOIN dbo.work w ON wa.work_id = w.work_id
                    WHERE wa.author_id = @AuthorId AND w.is_active = 1
                )
                THEN 1 ELSE 0
            END;";

        // =========================================================================
        // 3. Joined Snapshot Reads & Lookups
        // =========================================================================

        // 7. Retrieve all contributors for a work via a single INNER JOIN with dbo.authors
        private const string GetContributorsByWorkIdQuery = @"
            SELECT
                wa.work_id,
                wa.author_id,
                a.full_name,
                a.nationality,
                a.is_active AS is_author_active,
                wa.role
            FROM dbo.work_authors wa
            INNER JOIN dbo.authors a ON wa.author_id = a.author_id
            WHERE wa.work_id = @WorkId
            ORDER BY a.full_name ASC, wa.role ASC;";

        // 8. Retrieve all intellectual works for an author with their roles via a reverse INNER JOIN with dbo.work
        private const string GetWorksByAuthorIdQuery = @"
            SELECT
                wa.work_id,
                w.title,
                w.publication_year,
                w.content_type,
                w.is_active AS is_work_active,
                wa.author_id,
                wa.role
            FROM dbo.work_authors wa
            INNER JOIN dbo.work w ON wa.work_id = w.work_id
            WHERE wa.author_id = @AuthorId
              AND (@ActiveWorksOnly = 0 OR w.is_active = 1)
            ORDER BY w.title ASC, wa.role ASC;";

        // 9. Retrieve distinct contributor roles for UI auto-complete lookups
        private const string GetDistinctRolesLookupQuery = @"
            SELECT DISTINCT role
            FROM dbo.work_authors
            ORDER BY role ASC;";
    }
}
