namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class BookElecRepository
    {
        // =========================================================================
        // 1. Core Manifestation Write Queries (OP-05)
        // =========================================================================

        // 1. Insert a new electronic book manifestation for an existing intellectual work (OP-05 core)
        private const string InsertBookElecQuery = @"
            INSERT INTO dbo.book_elec
            (
                work_id,
                isbn,
                file_format,
                file_size_mb,
                access_url,
                drm_protection
            )
            VALUES
            (
                @WorkId,
                @Isbn,
                @FileFormat,
                @FileSizeMb,
                @AccessUrl,
                @DrmProtection
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        // 2. Insert a parent intellectual work inside the atomic transaction (content_type locked to BOOK_ELEC)
        private const string InsertWorkForAtomicBookElecQuery = @"
            INSERT INTO dbo.work
            (
                title,
                parent_work_id,
                publication_year,
                language,
                description,
                subject_classification,
                dewey_decimal,
                content_type,
                is_active,
                created_at
            )
            VALUES
            (
                @Title,
                @ParentWorkId,
                @PublicationYear,
                @Language,
                @Description,
                @SubjectClassification,
                @DeweyDecimal,
                @ContentType,
                @IsActive,
                @CreatedAt
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        // 3. Update an existing electronic book manifestation (parent work_id is immutable)
        private const string UpdateBookElecQuery = @"
            UPDATE dbo.book_elec
            SET
                isbn = @Isbn,
                file_format = @FileFormat,
                file_size_mb = @FileSizeMb,
                access_url = @AccessUrl,
                drm_protection = @DrmProtection
            WHERE elec_id = @ElecId;";

        // 4. Delete an erroneously created electronic book manifestation (safe: no physical_item/loan/reservation FK)
        private const string DeleteBookElecQuery = @"
            DELETE FROM dbo.book_elec
            WHERE elec_id = @ElecId;";

        // 5. Surgically update only the access URL when relocating a digital file
        private const string UpdateAccessUrlQuery = @"
            UPDATE dbo.book_elec
            SET access_url = @AccessUrl
            WHERE elec_id = @ElecId;";

        // =========================================================================
        // 2. Defensive & Uniqueness Guards
        // =========================================================================

        // 6. Proactively verify ISBN uniqueness before insert/update (guards UNIQUE NONCLUSTERED constraint)
        private const string IsIsbnTakenQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.book_elec
                    WHERE isbn = @Isbn
                      AND (@ExcludeElecId IS NULL OR elec_id <> @ExcludeElecId)
                )
                THEN 1 ELSE 0
            END;";

        // 7. Fast existence check by primary key before update/delete
        private const string ExistsByIdQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.book_elec
                    WHERE elec_id = @ElecId
                )
                THEN 1 ELSE 0
            END;";

        // 8. Check whether the same file format or access URL is already registered for the same parent work
        private const string IsFormatOrUrlDuplicateForWorkQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.book_elec
                    WHERE work_id = @WorkId
                      AND (
                          (@FileFormat IS NOT NULL AND file_format = @FileFormat)
                          OR (@AccessUrl IS NOT NULL AND access_url = @AccessUrl)
                      )
                      AND (@ExcludeElecId IS NULL OR elec_id <> @ExcludeElecId)
                )
                THEN 1 ELSE 0
            END;";

        // 9. Proactively verify global access URL uniqueness across all electronic books
        private const string IsAccessUrlTakenQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.book_elec
                    WHERE access_url = @AccessUrl
                      AND (@ExcludeElecId IS NULL OR elec_id <> @ExcludeElecId)
                )
                THEN 1 ELSE 0
            END;";

        // 10. Fast O(1) existence check to determine whether a work has any electronic manifestations (for OP-12/work guards)
        private const string HasManifestationsForWorkQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.book_elec
                    WHERE work_id = @WorkId
                )
                THEN 1 ELSE 0
            END;";

        // =========================================================================
        // 3. Direct Reads, Joined Snapshots & Digital Catalog Search
        // =========================================================================

        // 11. Retrieve a single electronic book manifestation by primary key (all 7 columns)
        private const string GetByIdQuery = @"
            SELECT
                elec_id,
                work_id,
                isbn,
                file_format,
                file_size_mb,
                access_url,
                drm_protection
            FROM dbo.book_elec
            WHERE elec_id = @ElecId;";

        // 12. Retrieve all electronic book manifestations linked to a specific intellectual work
        private const string GetByWorkIdQuery = @"
            SELECT
                elec_id,
                work_id,
                isbn,
                file_format,
                file_size_mb,
                access_url,
                drm_protection
            FROM dbo.book_elec
            WHERE work_id = @WorkId
            ORDER BY file_format ASC, elec_id ASC;";

        // 13. Retrieve combined electronic book + parent work details in a single INNER JOIN round-trip
        private const string GetBookElecWithWorkByIdQuery = @"
            SELECT
                be.elec_id,
                be.work_id,
                be.isbn,
                be.file_format,
                be.file_size_mb,
                be.access_url,
                be.drm_protection,
                w.title,
                w.publication_year,
                w.language,
                w.subject_classification,
                w.dewey_decimal,
                w.is_active AS is_work_active
            FROM dbo.book_elec be
            INNER JOIN dbo.work w ON be.work_id = w.work_id
            WHERE be.elec_id = @ElecId;";

        // 14. Retrieve an electronic book manifestation directly via its unique ISBN (Index Seek)
        private const string GetByIsbnQuery = @"
            SELECT
                elec_id,
                work_id,
                isbn,
                file_format,
                file_size_mb,
                access_url,
                drm_protection
            FROM dbo.book_elec
            WHERE isbn = @Isbn;";

        // 15. Search the digital library catalog with optional term, format, DRM, and work active-status filters
        private const string SearchElectronicBooksCatalogQuery = @"
            SELECT
                be.elec_id,
                be.work_id,
                be.isbn,
                be.file_format,
                be.file_size_mb,
                be.access_url,
                be.drm_protection,
                w.title,
                w.publication_year,
                w.language,
                w.subject_classification,
                w.dewey_decimal,
                w.is_active AS is_work_active
            FROM dbo.book_elec be
            INNER JOIN dbo.work w ON be.work_id = w.work_id
            WHERE (@SearchTerm IS NULL
                   OR w.title LIKE '%' + @SearchTerm + '%'
                   OR be.isbn LIKE '%' + @SearchTerm + '%'
                   OR w.subject_classification LIKE '%' + @SearchTerm + '%'
                   OR w.dewey_decimal LIKE '%' + @SearchTerm + '%')
              AND (@FileFormat IS NULL OR be.file_format = @FileFormat)
              AND (@DrmProtection IS NULL OR be.drm_protection = @DrmProtection)
              AND (@IsWorkActive IS NULL OR w.is_active = @IsWorkActive)
            ORDER BY w.title ASC, be.file_format ASC, be.elec_id ASC;";

        // 16. Count how many electronic manifestations are attached to a parent intellectual work
        private const string GetCountByWorkIdQuery = @"
            SELECT COUNT(*)
            FROM dbo.book_elec
            WHERE work_id = @WorkId;";
    }
}
