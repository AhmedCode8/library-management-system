namespace LibraryManagementSystem.DataAccess.Repositories
{

    public partial class PublisherRepository
    {
        //Core Write & Lifecycle — Strict No-DELETE
        private const string InsertPublisherQuery = @"
    INSERT INTO dbo.Publishers
    (
        publisher_name,
        establishment_year,
        country,
        address,
        website,
        contact_email,
        is_active,
        created_at
    )
    VALUES
    (
        @PublisherName,
        @EstablishmentYear,
        @Country,
        @Address,
        @Website,
        @ContactEmail,
        @IsActive,
        @CreatedAt
    );
    SELECT CAST(SCOPE_IDENTITY() AS INT);";
        private const string UpdatePublisherQuery = @"
    UPDATE dbo.Publishers
    SET
        publisher_name = @PublisherName,
        establishment_year = @EstablishmentYear,
        country = @Country,
        address = @Address,
        website = @Website,
        contact_email = @ContactEmail,
        updated_at = GETDATE()
    WHERE publisher_id = @PublisherId
      AND is_active = 1;";
        private const string SetPublisherActiveStatusQuery = @"
    UPDATE dbo.Publishers
    SET
        is_active = @IsActive,
        updated_at = GETDATE()
    WHERE publisher_id = @PublisherId
      AND is_active <> @IsActive;";


        //Defensive & Eligibility Guards
        private const string ExistsAndIsActiveQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.Publishers
            WHERE publisher_id = @PublisherId
              AND is_active = 1
        )
        THEN 1 ELSE 0
    END;";
        private const string IsPublisherIdentityTakenQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.Publishers
            WHERE publisher_name = @PublisherName
              AND ((@Country IS NULL AND country IS NULL) OR country = @Country)
              AND (@ExcludePublisherId IS NULL OR publisher_id <> @ExcludePublisherId)
        )
        THEN 1 ELSE 0
    END;";
        private const string ExistsByIdQuery = @"
    SELECT CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.Publishers
            WHERE publisher_id = @PublisherId
        )
        THEN 1 ELSE 0
    END;";


        //Direct Reads, Search & UI Lookups
        private const string GetByIdQuery = @"
    SELECT
        publisher_id,
        publisher_name,
        establishment_year,
        country,
        address,
        website,
        contact_email,
        is_active,
        created_at,
        updated_at
    FROM dbo.Publishers
    WHERE publisher_id = @PublisherId;";
        private const string SearchPublishersQuery = @"
    SELECT
        publisher_id,
        publisher_name,
        establishment_year,
        country,
        address,
        website,
        contact_email,
        is_active,
        created_at,
        updated_at
    FROM dbo.Publishers
    WHERE (@SearchTerm IS NULL
           OR publisher_name LIKE '%' + @SearchTerm + '%'
           OR country LIKE '%' + @SearchTerm + '%'
           OR contact_email LIKE '%' + @SearchTerm + '%')
      AND (@Country IS NULL OR country = @Country)
      AND (@IsActive IS NULL OR is_active = @IsActive)
    ORDER BY publisher_name ASC;";
        private const string GetActivePublishersLookupQuery = @"
    SELECT
        publisher_id,
        publisher_name,
        country
    FROM dbo.Publishers
    WHERE is_active = 1
      AND (@SearchTerm IS NULL
           OR publisher_name LIKE '%' + @SearchTerm + '%'
           OR country LIKE '%' + @SearchTerm + '%')
    ORDER BY publisher_name ASC;";

    }

}
