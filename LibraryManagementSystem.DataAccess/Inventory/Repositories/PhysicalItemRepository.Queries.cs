namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class PhysicalItemRepository
    {
        // =========================================================================
        // 1. Core Provisioning & Metadata Write Queries (OP-08 — Strict No-DELETE)
        // =========================================================================

        // 1. [Required] Provision a new physical item copy into inventory and return generated item_id (OP-08 core).
        // Note: updated_at is explicitly left NULL on initial provisioning per Rule 1.3.
        private const string InsertPhysicalItemQuery = @"
            INSERT INTO dbo.physical_item
            (
                barcode,
                book_print_id,
                status,
                shelf_location,
                condition_notes,
                price,
                source,
                is_active,
                added_date
            )
            VALUES
            (
                @Barcode,
                @BookPrintId,
                @Status,
                @ShelfLocation,
                @ConditionNotes,
                @Price,
                @Source,
                @IsActive,
                @AddedDate
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        // 2. [High Priority] Update mutable inventory metadata for an active copy
        // (isolating barcode, book_print_id, status, and is_active).
        private const string UpdatePhysicalItemMetadataQuery = @"
            UPDATE dbo.physical_item
            SET
                shelf_location = @ShelfLocation,
                condition_notes = @ConditionNotes,
                price = @Price,
                source = @Source,
                updated_at = GETDATE()
            WHERE item_id = @ItemId
              AND is_active = 1;";

        // =========================================================================
        // 2. Defensive & Uniqueness Guards
        // =========================================================================

        // 3. [Required] Proactive barcode uniqueness guard (supports UNIQUE NONCLUSTERED constraint for OP-08 & OP-09).
        private const string IsBarcodeTakenQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.physical_item
                    WHERE barcode = @Barcode
                      AND (@ExcludeItemId IS NULL OR item_id <> @ExcludeItemId)
                )
                THEN 1 ELSE 0
            END;";

        // 4. [High Priority] O(1) existence check by primary key (item_id).
        private const string ExistsByIdQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.physical_item
                    WHERE item_id = @ItemId
                )
                THEN 1 ELSE 0
            END;";

        // 5. [Medium Priority] O(1) existence and active-status check by primary key (item_id).
        private const string ExistsAndIsActiveQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.physical_item
                    WHERE item_id = @ItemId
                      AND is_active = 1
                )
                THEN 1 ELSE 0
            END;";

        // =========================================================================
        // 3. Direct Reads, Barcode Scans, 4-Way Joined Snapshots & Inventory Search
        // =========================================================================

        // 6. [Required] Retrieve raw physical item record (all 11 columns) by primary key.
        private const string GetByIdQuery = @"
            SELECT
                item_id,
                barcode,
                book_print_id,
                status,
                shelf_location,
                condition_notes,
                price,
                source,
                is_active,
                added_date,
                updated_at
            FROM dbo.physical_item
            WHERE item_id = @ItemId;";

        // 7. [Required] Retrieve raw physical item record directly via barcode (Unique Index Seek).
        private const string GetByBarcodeQuery = @"
            SELECT
                item_id,
                barcode,
                book_print_id,
                status,
                shelf_location,
                condition_notes,
                price,
                source,
                is_active,
                added_date,
                updated_at
            FROM dbo.physical_item
            WHERE barcode = @Barcode;";

        // 8. [Required] Retrieve all physical copies provisioned under a specific print edition (OP-08 screen).
        private const string GetByBookPrintIdQuery = @"
            SELECT
                item_id,
                barcode,
                book_print_id,
                status,
                shelf_location,
                condition_notes,
                price,
                source,
                is_active,
                added_date,
                updated_at
            FROM dbo.physical_item
            WHERE book_print_id = @BookPrintId
              AND (@ActiveOnly = 0 OR is_active = 1)
            ORDER BY added_date DESC, item_id DESC;";

        // 9. [High Priority] Retrieve 4-table joined detail snapshot for a physical item by primary key.
        private const string GetItemDetailsByIdQuery = @"
            SELECT
                pi.item_id,
                pi.barcode,
                pi.book_print_id,
                pi.status,
                pi.shelf_location,
                pi.condition_notes,
                pi.price,
                pi.source,
                pi.is_active,
                pi.added_date,
                pi.updated_at,
                bp.work_id,
                bp.edition_name,
                bp.isbn,
                bp.cover_type,
                w.title AS work_title,
                w.dewey_decimal,
                w.is_active AS is_work_active,
                bp.publisher_id,
                p.publisher_name
            FROM dbo.physical_item pi
            INNER JOIN dbo.book_print bp ON pi.book_print_id = bp.book_print_id
            INNER JOIN dbo.work w ON bp.work_id = w.work_id
            LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
            WHERE pi.item_id = @ItemId;";

        // 10. [High Priority] Retrieve 4-table joined detail snapshot directly via barcode scan (OP-08/OP-09/OP-17).
        private const string GetItemDetailsByBarcodeQuery = @"
            SELECT
                pi.item_id,
                pi.barcode,
                pi.book_print_id,
                pi.status,
                pi.shelf_location,
                pi.condition_notes,
                pi.price,
                pi.source,
                pi.is_active,
                pi.added_date,
                pi.updated_at,
                bp.work_id,
                bp.edition_name,
                bp.isbn,
                bp.cover_type,
                w.title AS work_title,
                w.dewey_decimal,
                w.is_active AS is_work_active,
                bp.publisher_id,
                p.publisher_name
            FROM dbo.physical_item pi
            INNER JOIN dbo.book_print bp ON pi.book_print_id = bp.book_print_id
            INNER JOIN dbo.work w ON bp.work_id = w.work_id
            LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
            WHERE pi.barcode = @Barcode;";

        // 11. [High Priority] Comprehensive physical inventory search with optional filters.
        private const string SearchPhysicalItemsInventoryQuery = @"
            SELECT
                pi.item_id,
                pi.barcode,
                pi.book_print_id,
                pi.status,
                pi.shelf_location,
                pi.condition_notes,
                pi.price,
                pi.source,
                pi.is_active,
                pi.added_date,
                pi.updated_at,
                bp.work_id,
                bp.edition_name,
                bp.isbn,
                bp.cover_type,
                w.title AS work_title,
                w.dewey_decimal,
                w.is_active AS is_work_active,
                bp.publisher_id,
                p.publisher_name
            FROM dbo.physical_item pi
            INNER JOIN dbo.book_print bp ON pi.book_print_id = bp.book_print_id
            INNER JOIN dbo.work w ON bp.work_id = w.work_id
            LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
            WHERE (@SearchTerm IS NULL
                   OR pi.barcode LIKE '%' + @SearchTerm + '%'
                   OR pi.shelf_location LIKE '%' + @SearchTerm + '%'
                   OR pi.source LIKE '%' + @SearchTerm + '%'
                   OR w.title LIKE '%' + @SearchTerm + '%'
                   OR bp.isbn LIKE '%' + @SearchTerm + '%'
                   OR p.publisher_name LIKE '%' + @SearchTerm + '%')
              AND (@BookPrintId IS NULL OR pi.book_print_id = @BookPrintId)
              AND (@WorkId IS NULL OR bp.work_id = @WorkId)
              AND (@Status IS NULL OR pi.status = @Status)
              AND (@IsActive IS NULL OR pi.is_active = @IsActive)
            ORDER BY pi.added_date DESC, pi.item_id DESC;";

        // 12. [Medium Priority] Retrieve all physical copies across all print editions of a specific intellectual work.
        private const string GetByWorkIdQuery = @"
            SELECT
                pi.item_id,
                pi.barcode,
                pi.book_print_id,
                pi.status,
                pi.shelf_location,
                pi.condition_notes,
                pi.price,
                pi.source,
                pi.is_active,
                pi.added_date,
                pi.updated_at,
                bp.work_id,
                bp.edition_name,
                bp.isbn,
                bp.cover_type,
                w.title AS work_title,
                w.dewey_decimal,
                w.is_active AS is_work_active,
                bp.publisher_id,
                p.publisher_name
            FROM dbo.physical_item pi
            INNER JOIN dbo.book_print bp ON pi.book_print_id = bp.book_print_id
            INNER JOIN dbo.work w ON bp.work_id = w.work_id
            LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
            WHERE bp.work_id = @WorkId
              AND (@ActiveOnly = 0 OR pi.is_active = 1)
            ORDER BY bp.book_print_id ASC, pi.item_id ASC;";

        // =========================================================================
        // 4. Inventory Counts & Availability Metrics (Ready for OP-08 UI & OP-13)
        // =========================================================================

        // 13. [Medium Priority] Count physical copies belonging to a specific print edition.
        private const string GetCountByBookPrintIdQuery = @"
            SELECT COUNT(*)
            FROM dbo.physical_item
            WHERE book_print_id = @BookPrintId
              AND (@ActiveOnly = 0 OR is_active = 1);";

        // 14. [High Priority for OP-13] Count active and shelf-available copies across all editions of a work (Zero Availability Check).
        private const string GetAvailableCountByWorkIdQuery = @"
            SELECT COUNT(pi.item_id)
            FROM dbo.physical_item pi
            INNER JOIN dbo.book_print bp ON pi.book_print_id = bp.book_print_id
            WHERE bp.work_id = @WorkId
              AND pi.is_active = 1
              AND pi.status = 'AVAILABLE';";

        // =========================================================================
        // 5. Damaged Barcode Replacement & Surrogate Identity Context Queries (OP-09)
        // =========================================================================

        // 15. [Required] Surgically replace damaged barcode with surrogate identity isolation and updated_at stamp.
        private const string ReplaceBarcodeQuery = @"
            UPDATE dbo.physical_item
            SET
                barcode = @NewBarcode,
                updated_at = GETDATE()
            WHERE item_id = @ItemId
              AND is_active = 1
              AND barcode <> @NewBarcode;";

        // 16. [High Priority] Retrieve barcode replacement context and circulation linkage proof by item_id.
        private const string GetBarcodeContextByIdQuery = @"
            SELECT
                pi.item_id,
                pi.barcode,
                pi.book_print_id,
                pi.status,
                pi.shelf_location,
                pi.is_active,
                pi.added_date,
                pi.updated_at,
                bp.work_id,
                w.title AS work_title,
                bp.edition_name,
                bp.isbn,
                p.publisher_name,
                (
                    SELECT COUNT(*)
                    FROM dbo.loans lh
                    WHERE lh.item_id = pi.item_id
                ) AS total_loans_count,
                l.loan_id AS active_loan_id,
                l.member_id AS active_loan_member_id,
                m.full_name AS active_loan_member_name,
                l.loan_date AS active_loan_date,
                l.due_date AS active_loan_due_date,
                res.res_id AS active_reservation_id,
                res.member_id AS active_reservation_member_id
            FROM dbo.physical_item pi
            INNER JOIN dbo.book_print bp ON pi.book_print_id = bp.book_print_id
            INNER JOIN dbo.work w ON bp.work_id = w.work_id
            LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
            LEFT JOIN dbo.loans l ON l.item_id = pi.item_id AND l.return_date IS NULL
            LEFT JOIN dbo.members m ON l.member_id = m.member_id
            OUTER APPLY (
                SELECT TOP (1)
                    r.res_id,
                    r.member_id
                FROM dbo.reservations r
                WHERE r.reserved_item_id = pi.item_id
                  AND r.status = 'READY'
                ORDER BY r.res_id ASC
            ) res
            WHERE pi.item_id = @ItemId;";

        // 17. [High Priority] Retrieve barcode replacement context and circulation linkage proof by barcode (Unique Index Seek).
        private const string GetBarcodeContextByBarcodeQuery = @"
            SELECT
                pi.item_id,
                pi.barcode,
                pi.book_print_id,
                pi.status,
                pi.shelf_location,
                pi.is_active,
                pi.added_date,
                pi.updated_at,
                bp.work_id,
                w.title AS work_title,
                bp.edition_name,
                bp.isbn,
                p.publisher_name,
                (
                    SELECT COUNT(*)
                    FROM dbo.loans lh
                    WHERE lh.item_id = pi.item_id
                ) AS total_loans_count,
                l.loan_id AS active_loan_id,
                l.member_id AS active_loan_member_id,
                m.full_name AS active_loan_member_name,
                l.loan_date AS active_loan_date,
                l.due_date AS active_loan_due_date,
                res.res_id AS active_reservation_id,
                res.member_id AS active_reservation_member_id
            FROM dbo.physical_item pi
            INNER JOIN dbo.book_print bp ON pi.book_print_id = bp.book_print_id
            INNER JOIN dbo.work w ON bp.work_id = w.work_id
            LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
            LEFT JOIN dbo.loans l ON l.item_id = pi.item_id AND l.return_date IS NULL
            LEFT JOIN dbo.members m ON l.member_id = m.member_id
            OUTER APPLY (
                SELECT TOP (1)
                    r.res_id,
                    r.member_id
                FROM dbo.reservations r
                WHERE r.reserved_item_id = pi.item_id
                  AND r.status = 'READY'
                ORDER BY r.res_id ASC
            ) res
            WHERE pi.barcode = @Barcode;";
    }
}
