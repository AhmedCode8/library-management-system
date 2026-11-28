namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class ArticleRepository
    {
        // =========================================================================
        // 1. Core Manifestation Write Queries (OP-06)
        // =========================================================================

        // 1. Insert a new academic article manifestation linked to an intellectual work and journal (OP-06 core)
        private const string InsertArticleQuery = @"
            INSERT INTO dbo.article
            (
                work_id,
                journal_id,
                volume,
                issue,
                pages_range
            )
            VALUES
            (
                @WorkId,
                @JournalId,
                @Volume,
                @Issue,
                @PagesRange
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        // 2. Update article publication metadata (parent work_id is immutable)
        private const string UpdateArticleQuery = @"
            UPDATE dbo.article
            SET
                journal_id = @JournalId,
                volume = @Volume,
                issue = @Issue,
                pages_range = @PagesRange
            WHERE article_id = @ArticleId;";

        // 3. Delete an erroneously created article record (safe: no physical_item/loan/reservation FK)
        private const string DeleteArticleQuery = @"
            DELETE FROM dbo.article
            WHERE article_id = @ArticleId;";

        // =========================================================================
        // 2. Defensive & Integrity Guards
        // =========================================================================

        // 4. Fast existence check by primary key before update/delete
        private const string ExistsByIdQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.article
                    WHERE article_id = @ArticleId
                )
                THEN 1 ELSE 0
            END;";

        // 5. Prevent linking the same intellectual work (work_id) to the same journal (journal_id) more than once
        private const string IsWorkAlreadyLinkedToJournalQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.article
                    WHERE work_id = @WorkId
                      AND journal_id = @JournalId
                      AND (@ExcludeArticleId IS NULL OR article_id <> @ExcludeArticleId)
                )
                THEN 1 ELSE 0
            END;";

        // 6. Fast O(1) existence check to determine whether a work has any article manifestations (for OP-12/work guards)
        private const string HasArticlesForWorkQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.article
                    WHERE work_id = @WorkId
                )
                THEN 1 ELSE 0
            END;";

        // =========================================================================
        // 3. Direct Reads, 3-Way Joined Snapshots & Academic Catalog Search
        // =========================================================================

        // 7. Retrieve a single raw article manifestation by primary key (all 6 columns)
        private const string GetByIdQuery = @"
            SELECT
                article_id,
                work_id,
                journal_id,
                volume,
                issue,
                pages_range
            FROM dbo.article
            WHERE article_id = @ArticleId;";

        // 8. Retrieve all article manifestations linked to a specific intellectual work
        private const string GetByWorkIdQuery = @"
            SELECT
                article_id,
                work_id,
                journal_id,
                volume,
                issue,
                pages_range
            FROM dbo.article
            WHERE work_id = @WorkId
            ORDER BY article_id ASC;";

        // 9. Retrieve combined article + parent work + journal snapshot in a single 3-way INNER JOIN round-trip
        private const string GetArticleDetailsByIdQuery = @"
            SELECT
                a.article_id,
                a.work_id,
                a.journal_id,
                a.volume,
                a.issue,
                a.pages_range,
                w.title,
                w.publication_year,
                w.language,
                w.subject_classification,
                w.dewey_decimal,
                w.is_active AS is_work_active,
                j.journal_name,
                j.issn
            FROM dbo.article a
            INNER JOIN dbo.work w ON a.work_id = w.work_id
            INNER JOIN dbo.journals j ON a.journal_id = j.journal_id
            WHERE a.article_id = @ArticleId;";

        // 10. Search the academic articles catalog with optional term, journal, and work active-status filters
        private const string SearchArticlesCatalogQuery = @"
            SELECT
                a.article_id,
                a.work_id,
                a.journal_id,
                a.volume,
                a.issue,
                a.pages_range,
                w.title,
                w.publication_year,
                w.language,
                w.subject_classification,
                w.dewey_decimal,
                w.is_active AS is_work_active,
                j.journal_name,
                j.issn
            FROM dbo.article a
            INNER JOIN dbo.work w ON a.work_id = w.work_id
            INNER JOIN dbo.journals j ON a.journal_id = j.journal_id
            WHERE (@SearchTerm IS NULL
                   OR w.title LIKE '%' + @SearchTerm + '%'
                   OR j.journal_name LIKE '%' + @SearchTerm + '%'
                   OR j.issn LIKE '%' + @SearchTerm + '%'
                   OR w.subject_classification LIKE '%' + @SearchTerm + '%'
                   OR w.dewey_decimal LIKE '%' + @SearchTerm + '%')
              AND (@JournalId IS NULL OR a.journal_id = @JournalId)
              AND (@IsWorkActive IS NULL OR w.is_active = @IsWorkActive)
            ORDER BY w.title ASC, a.article_id ASC;";

        // 11. Retrieve the archive of articles published in a specific academic journal ordered by volume and issue
        private const string GetArticlesByJournalIdQuery = @"
            SELECT
                a.article_id,
                a.work_id,
                a.journal_id,
                a.volume,
                a.issue,
                a.pages_range,
                w.title,
                w.publication_year,
                w.language,
                w.subject_classification,
                w.dewey_decimal,
                w.is_active AS is_work_active,
                j.journal_name,
                j.issn
            FROM dbo.article a
            INNER JOIN dbo.work w ON a.work_id = w.work_id
            INNER JOIN dbo.journals j ON a.journal_id = j.journal_id
            WHERE a.journal_id = @JournalId
              AND (@ActiveWorksOnly = 0 OR w.is_active = 1)
            ORDER BY a.volume DESC, a.issue DESC, w.title ASC;";

        // 12. Count how many article manifestations are attached to a parent intellectual work
        private const string GetCountByWorkIdQuery = @"
            SELECT COUNT(*)
            FROM dbo.article
            WHERE work_id = @WorkId;";
    }
}
