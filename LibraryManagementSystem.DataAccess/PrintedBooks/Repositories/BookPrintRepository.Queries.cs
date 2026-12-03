namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class BookPrintRepository
    {
        //Core Manifestation Write Queries
        private const string InsertBookPrintQuery = @"
    INSERT INTO dbo.book_print
    (
        work_id,
        edition_name,
        isbn,
        page_count,
        publisher_id,
        cover_type
    )
    VALUES
    (
        @WorkId,
        @EditionName,
        @Isbn,
        @PageCount,
        @PublisherId,
        @CoverType
    );
    SELECT CAST(SCOPE_IDENTITY() AS INT);";
        private const string UpdateBookPrintQuery = @"
    UPDATE dbo.book_print
    SET
        edition_name = @EditionName,
        isbn = @Isbn,
        page_count = @PageCount,
        publisher_id = @PublisherId,
        cover_type = @CoverType
    WHERE book_print_id = @BookPrintId;";
        private const string DeleteBookPrintQuery = @"
    DELETE FROM dbo.book_print
    WHERE book_print_id = @BookPrintId;";

        //Defensive & Downstream Guards
        private const string IsIsbnTakenQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.book_print
            WHERE isbn = @Isbn
              AND (@ExcludeBookPrintId IS NULL OR book_print_id <> @ExcludeBookPrintId)
        )
        THEN 1 ELSE 0
    END;";
        private const string GetProvisioningSnapshotQuery = @"
    SELECT
        bp.work_id,
        w.is_active AS is_work_active
    FROM dbo.book_print bp
    INNER JOIN dbo.work w ON bp.work_id = w.work_id
    WHERE bp.book_print_id = @BookPrintId;";
        private const string HasLinkedPhysicalItemsQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.physical_item
            WHERE book_print_id = @BookPrintId
        )
        THEN 1 ELSE 0
    END;";
        private const string HasLinkedActiveWorksForPublisherQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.book_print bp
            INNER JOIN dbo.work w ON bp.work_id = w.work_id
            WHERE bp.publisher_id = @PublisherId
              AND w.is_active = 1
        )
        THEN 1 ELSE 0
    END;";
        private const string ExistsByIdQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.book_print
            WHERE book_print_id = @BookPrintId
        )
        THEN 1 ELSE 0
    END;";
        private const string IsEditionDuplicateForWorkQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.book_print
            WHERE work_id = @WorkId
              AND ((@EditionName IS NULL AND edition_name IS NULL) OR edition_name = @EditionName)
              AND ((@PublisherId IS NULL AND publisher_id IS NULL) OR publisher_id = @PublisherId)
              AND (@ExcludeBookPrintId IS NULL OR book_print_id <> @ExcludeBookPrintId)
        )
        THEN 1 ELSE 0
    END;";
        private const string HasPrintEditionsForWorkQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.book_print
            WHERE work_id = @WorkId
        )
        THEN 1 ELSE 0
    END;";

        //Reads, 3-Way Snapshots & Search
        private const string GetByIdQuery = @"
    SELECT
        book_print_id,
        work_id,
        edition_name,
        isbn,
        page_count,
        publisher_id,
        cover_type
    FROM dbo.book_print
    WHERE book_print_id = @BookPrintId;";
        private const string GetByWorkIdQuery = @"
    SELECT
        book_print_id,
        work_id,
        edition_name,
        isbn,
        page_count,
        publisher_id,
        cover_type
    FROM dbo.book_print
    WHERE work_id = @WorkId
    ORDER BY book_print_id ASC;";
        private const string GetEditionsByWorkIdWithDetailsQuery = @"
    SELECT
        bp.book_print_id,
        bp.work_id,
        bp.edition_name,
        bp.isbn,
        bp.page_count,
        bp.publisher_id,
        bp.cover_type,
        w.title,
        w.publication_year,
        w.language,
        w.subject_classification,
        w.dewey_decimal,
        w.is_active AS is_work_active,
        p.publisher_name,
        p.country AS publisher_country,
        p.is_active AS is_publisher_active
    FROM dbo.book_print bp
    INNER JOIN dbo.work w ON bp.work_id = w.work_id
    LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
    WHERE bp.work_id = @WorkId
    ORDER BY bp.book_print_id ASC;";
        private const string GetBookPrintDetailsByIdQuery = @"
    SELECT
        bp.book_print_id,
        bp.work_id,
        bp.edition_name,
        bp.isbn,
        bp.page_count,
        bp.publisher_id,
        bp.cover_type,
        w.title,
        w.publication_year,
        w.language,
        w.subject_classification,
        w.dewey_decimal,
        w.is_active AS is_work_active,
        p.publisher_name,
        p.country AS publisher_country,
        p.is_active AS is_publisher_active
    FROM dbo.book_print bp
    INNER JOIN dbo.work w ON bp.work_id = w.work_id
    LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
    WHERE bp.book_print_id = @BookPrintId;";
        private const string GetByIsbnQuery = @"
    SELECT
        book_print_id,
        work_id,
        edition_name,
        isbn,
        page_count,
        publisher_id,
        cover_type
    FROM dbo.book_print
    WHERE isbn = @Isbn;";
        private const string SearchPrintedBooksCatalogQuery = @"
    SELECT
        bp.book_print_id,
        bp.work_id,
        bp.edition_name,
        bp.isbn,
        bp.page_count,
        bp.publisher_id,
        bp.cover_type,
        w.title,
        w.publication_year,
        w.language,
        w.subject_classification,
        w.dewey_decimal,
        w.is_active AS is_work_active,
        p.publisher_name,
        p.country AS publisher_country,
        p.is_active AS is_publisher_active
    FROM dbo.book_print bp
    INNER JOIN dbo.work w ON bp.work_id = w.work_id
    LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
    WHERE (@SearchTerm IS NULL
           OR w.title LIKE '%' + @SearchTerm + '%'
           OR bp.isbn LIKE '%' + @SearchTerm + '%'
           OR bp.edition_name LIKE '%' + @SearchTerm + '%'
           OR p.publisher_name LIKE '%' + @SearchTerm + '%'
           OR w.subject_classification LIKE '%' + @SearchTerm + '%'
           OR w.dewey_decimal LIKE '%' + @SearchTerm + '%')
      AND (@PublisherId IS NULL OR bp.publisher_id = @PublisherId)
      AND (@CoverType IS NULL OR bp.cover_type = @CoverType)
      AND (@IsWorkActive IS NULL OR w.is_active = @IsWorkActive)
    ORDER BY w.title ASC, bp.book_print_id ASC;";
        private const string GetEditionsByPublisherIdQuery = @"
    SELECT
        bp.book_print_id,
        bp.work_id,
        bp.edition_name,
        bp.isbn,
        bp.page_count,
        bp.publisher_id,
        bp.cover_type,
        w.title,
        w.publication_year,
        w.language,
        w.subject_classification,
        w.dewey_decimal,
        w.is_active AS is_work_active,
        p.publisher_name,
        p.country AS publisher_country,
        p.is_active AS is_publisher_active
    FROM dbo.book_print bp
    INNER JOIN dbo.work w ON bp.work_id = w.work_id
    LEFT JOIN dbo.Publishers p ON bp.publisher_id = p.publisher_id
    WHERE bp.publisher_id = @PublisherId
      AND (@ActiveWorksOnly = 0 OR w.is_active = 1)
    ORDER BY w.title ASC, bp.book_print_id ASC;";
        private const string GetCountByWorkIdQuery = @"
    SELECT COUNT(*)
    FROM dbo.book_print
    WHERE work_id = @WorkId;";
    }
}
