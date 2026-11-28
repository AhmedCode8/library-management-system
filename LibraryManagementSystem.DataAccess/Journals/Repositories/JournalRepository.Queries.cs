namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class JournalRepository
    {
        // =========================================================================
        // 1. Core Write & Mutation Queries
        // =========================================================================

        // 1. Insert a new academic journal and return the generated JournalId
        private const string InsertJournalQuery = @"
            INSERT INTO dbo.journals
            (
                journal_name,
                issn
            )
            VALUES
            (
                @JournalName,
                @Issn
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        // 2. Update an existing academic journal's name and ISSN
        private const string UpdateJournalQuery = @"
            UPDATE dbo.journals
            SET
                journal_name = @JournalName,
                issn = @Issn
            WHERE journal_id = @JournalId;";

        // 3. Delete an academic journal that has no linked articles (guarded by HasLinkedArticles)
        private const string DeleteJournalQuery = @"
            DELETE FROM dbo.journals
            WHERE journal_id = @JournalId;";

        // =========================================================================
        // 2. Defensive & Integrity Guards
        // =========================================================================

        // 4. OP-06 gate: fast O(1) existence check by primary key before linking an article
        private const string ExistsByIdQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.journals
                    WHERE journal_id = @JournalId
                )
                THEN 1 ELSE 0
            END;";

        // 5. Proactively verify ISSN uniqueness before insert/update (called only when ISSN is non-empty)
        private const string IsIssnTakenQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.journals
                    WHERE issn = @Issn
                      AND (@ExcludeJournalId IS NULL OR journal_id <> @ExcludeJournalId)
                )
                THEN 1 ELSE 0
            END;";

        // 6. Proactively verify journal name uniqueness (especially important when ISSN is null)
        private const string IsJournalNameTakenQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.journals
                    WHERE journal_name = @JournalName
                      AND (@ExcludeJournalId IS NULL OR journal_id <> @ExcludeJournalId)
                )
                THEN 1 ELSE 0
            END;";

        // 7. Referential integrity guard before DeleteJournal (checks dbo.article references)
        private const string HasLinkedArticlesQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.article
                    WHERE journal_id = @JournalId
                )
                THEN 1 ELSE 0
            END;";

        // =========================================================================
        // 3. Direct Reads & Catalog Lookups
        // =========================================================================

        // 8. Retrieve a single academic journal by primary key
        private const string GetByIdQuery = @"
            SELECT
                journal_id,
                journal_name,
                issn
            FROM dbo.journals
            WHERE journal_id = @JournalId;";

        // 9. Search academic journals by name or ISSN (OP-06 article linking lookup)
        private const string SearchJournalsQuery = @"
            SELECT
                journal_id,
                journal_name,
                issn
            FROM dbo.journals
            WHERE (@SearchTerm IS NULL
                   OR journal_name LIKE '%' + @SearchTerm + '%'
                   OR issn LIKE '%' + @SearchTerm + '%')
            ORDER BY journal_name ASC;";

        // 10. Retrieve an academic journal directly via its standard ISSN (Index Seek)
        private const string GetByIssnQuery = @"
            SELECT
                journal_id,
                journal_name,
                issn
            FROM dbo.journals
            WHERE issn = @Issn;";

        // 11. Retrieve all academic journals ordered alphabetically for UI pickers/dropdowns
        private const string GetAllJournalsQuery = @"
            SELECT
                journal_id,
                journal_name,
                issn
            FROM dbo.journals
            ORDER BY journal_name ASC;";
    }
}
