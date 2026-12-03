using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class BookPrintRepository : IBookPrintRepository
    {
        private readonly string _connectionString;

        public BookPrintRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Core Manifestation Write Operations (OP-07)
        // =========================================================================

        public int InsertBookPrint(BookPrintDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertBookPrintQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = dto.WorkId;
            AddBookPrintMetadataParameters(command, dto);

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public bool UpdateBookPrint(BookPrintDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateBookPrintQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = dto.BookPrintId;
            AddBookPrintMetadataParameters(command, dto);

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool DeleteBookPrint(int bookPrintId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(DeleteBookPrintQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = bookPrintId;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Defensive, Uniqueness & Downstream (OP-08 / Publisher) Guards
        // =========================================================================

        public bool IsIsbnTaken(string isbn, int? excludeBookPrintId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(isbn, nameof(isbn));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsIsbnTakenQuery, connection);

            command.Parameters.Add("@Isbn", SqlDbType.NVarChar, 50).Value = isbn;
            command.Parameters.Add("@ExcludeBookPrintId", SqlDbType.Int).Value = excludeBookPrintId.HasValue ? excludeBookPrintId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool ExistsById(int bookPrintId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsByIdQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = bookPrintId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public (int WorkId, bool IsWorkActive)? GetProvisioningSnapshot(int bookPrintId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetProvisioningSnapshotQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = bookPrintId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                int workIdOrd = reader.GetOrdinal("work_id");
                int isWorkActiveOrd = reader.GetOrdinal("is_work_active");

                return (reader.GetInt32(workIdOrd), reader.GetBoolean(isWorkActiveOrd));
            }

            return null;
        }

        public bool HasLinkedPhysicalItems(int bookPrintId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasLinkedPhysicalItemsQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = bookPrintId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool HasLinkedActiveWorksForPublisher(int publisherId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasLinkedActiveWorksForPublisherQuery, connection);

            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = publisherId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsEditionDuplicateForWork(int workId, string? editionName, int? publisherId, int? excludeBookPrintId = null)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsEditionDuplicateForWorkQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;
            command.Parameters.Add("@EditionName", SqlDbType.NVarChar, 255).Value = string.IsNullOrWhiteSpace(editionName) ? DBNull.Value : editionName;
            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = publisherId.HasValue ? publisherId.Value : DBNull.Value;
            command.Parameters.Add("@ExcludeBookPrintId", SqlDbType.Int).Value = excludeBookPrintId.HasValue ? excludeBookPrintId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool HasPrintEditionsForWork(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasPrintEditionsForWorkQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Direct Reads, 3-Way Joined Snapshots & Printed Catalog Search
        // =========================================================================

        public BookPrintDTO? GetById(int bookPrintId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = bookPrintId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToBookPrintDTO(reader);
            }

            return null;
        }

        public IEnumerable<BookPrintDTO> GetByWorkId(int workId)
        {
            var editions = new List<BookPrintDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByWorkIdQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return editions;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int bookPrintIdOrd = reader.GetOrdinal("book_print_id");
            int workIdOrd = reader.GetOrdinal("work_id");
            int editionNameOrd = reader.GetOrdinal("edition_name");
            int isbnOrd = reader.GetOrdinal("isbn");
            int pageCountOrd = reader.GetOrdinal("page_count");
            int publisherIdOrd = reader.GetOrdinal("publisher_id");
            int coverTypeOrd = reader.GetOrdinal("cover_type");

            while (reader.Read())
            {
                editions.Add(MapReaderToBookPrintDTO(
                    reader,
                    bookPrintIdOrd,
                    workIdOrd,
                    editionNameOrd,
                    isbnOrd,
                    pageCountOrd,
                    publisherIdOrd,
                    coverTypeOrd));
            }

            return editions;
        }

        public BookPrintDTO? GetByIsbn(string isbn)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(isbn, nameof(isbn));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIsbnQuery, connection);

            command.Parameters.Add("@Isbn", SqlDbType.NVarChar, 50).Value = isbn;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToBookPrintDTO(reader);
            }

            return null;
        }

        public BookPrintDetailsSnapshotDTO? GetBookPrintDetailsById(int bookPrintId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetBookPrintDetailsByIdQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = bookPrintId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToBookPrintDetailsSnapshotDTO(reader);
            }

            return null;
        }

        public IEnumerable<BookPrintDetailsSnapshotDTO> GetEditionsByWorkIdWithDetails(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetEditionsByWorkIdWithDetailsQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadBookPrintDetailsSnapshots(reader);
        }

        public IEnumerable<BookPrintDetailsSnapshotDTO> GetEditionsByPublisherId(int publisherId, bool activeWorksOnly = true)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetEditionsByPublisherIdQuery, connection);

            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = publisherId;
            command.Parameters.Add("@ActiveWorksOnly", SqlDbType.Bit).Value = activeWorksOnly;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadBookPrintDetailsSnapshots(reader);
        }

        public IEnumerable<BookPrintDetailsSnapshotDTO> SearchPrintedBooksCatalog(string? searchTerm = null, int? publisherId = null, string? coverType = null, bool? isWorkActive = null)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchPrintedBooksCatalogQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;
            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = publisherId.HasValue ? publisherId.Value : DBNull.Value;
            command.Parameters.Add("@CoverType", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(coverType) ? DBNull.Value : coverType;
            command.Parameters.Add("@IsWorkActive", SqlDbType.Bit).Value = isWorkActive.HasValue ? isWorkActive.Value : DBNull.Value;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadBookPrintDetailsSnapshots(reader);
        }

        public int GetCountByWorkId(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetCountByWorkIdQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        // =========================================================================
        // 4. Parameter & Mapping Helpers
        // =========================================================================

        private static void AddBookPrintMetadataParameters(SqlCommand command, BookPrintDTO dto)
        {
            command.Parameters.Add("@EditionName", SqlDbType.NVarChar, 255).Value = (object?)dto.EditionName ?? DBNull.Value;
            command.Parameters.Add("@Isbn", SqlDbType.NVarChar, 50).Value = (object?)dto.Isbn ?? DBNull.Value;
            command.Parameters.Add("@PageCount", SqlDbType.Int).Value = dto.PageCount.HasValue ? dto.PageCount.Value : DBNull.Value;
            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = dto.PublisherId.HasValue ? dto.PublisherId.Value : DBNull.Value;
            command.Parameters.Add("@CoverType", SqlDbType.NVarChar, 100).Value = (object?)dto.CoverType ?? DBNull.Value;
        }

        private static List<BookPrintDetailsSnapshotDTO> ReadBookPrintDetailsSnapshots(SqlDataReader reader)
        {
            var snapshots = new List<BookPrintDetailsSnapshotDTO>();

            if (!reader.HasRows)
            {
                return snapshots;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int bookPrintIdOrd = reader.GetOrdinal("book_print_id");
            int workIdOrd = reader.GetOrdinal("work_id");
            int editionNameOrd = reader.GetOrdinal("edition_name");
            int isbnOrd = reader.GetOrdinal("isbn");
            int pageCountOrd = reader.GetOrdinal("page_count");
            int publisherIdOrd = reader.GetOrdinal("publisher_id");
            int coverTypeOrd = reader.GetOrdinal("cover_type");
            int titleOrd = reader.GetOrdinal("title");
            int pubYearOrd = reader.GetOrdinal("publication_year");
            int languageOrd = reader.GetOrdinal("language");
            int subjectClassOrd = reader.GetOrdinal("subject_classification");
            int deweyOrd = reader.GetOrdinal("dewey_decimal");
            int isWorkActiveOrd = reader.GetOrdinal("is_work_active");
            int publisherNameOrd = reader.GetOrdinal("publisher_name");
            int publisherCountryOrd = reader.GetOrdinal("publisher_country");
            int isPublisherActiveOrd = reader.GetOrdinal("is_publisher_active");

            while (reader.Read())
            {
                snapshots.Add(MapReaderToBookPrintDetailsSnapshotDTO(
                    reader,
                    bookPrintIdOrd,
                    workIdOrd,
                    editionNameOrd,
                    isbnOrd,
                    pageCountOrd,
                    publisherIdOrd,
                    coverTypeOrd,
                    titleOrd,
                    pubYearOrd,
                    languageOrd,
                    subjectClassOrd,
                    deweyOrd,
                    isWorkActiveOrd,
                    publisherNameOrd,
                    publisherCountryOrd,
                    isPublisherActiveOrd));
            }

            return snapshots;
        }

        private static BookPrintDTO MapReaderToBookPrintDTO(SqlDataReader reader)
        {
            return MapReaderToBookPrintDTO(
                reader,
                reader.GetOrdinal("book_print_id"),
                reader.GetOrdinal("work_id"),
                reader.GetOrdinal("edition_name"),
                reader.GetOrdinal("isbn"),
                reader.GetOrdinal("page_count"),
                reader.GetOrdinal("publisher_id"),
                reader.GetOrdinal("cover_type"));
        }

        private static BookPrintDTO MapReaderToBookPrintDTO(
            SqlDataReader reader,
            int bookPrintIdOrd,
            int workIdOrd,
            int editionNameOrd,
            int isbnOrd,
            int pageCountOrd,
            int publisherIdOrd,
            int coverTypeOrd)
        {
            return new BookPrintDTO
            {
                BookPrintId = reader.GetInt32(bookPrintIdOrd),
                WorkId = reader.GetInt32(workIdOrd),
                EditionName = reader.IsDBNull(editionNameOrd) ? null : reader.GetString(editionNameOrd),
                Isbn = reader.IsDBNull(isbnOrd) ? null : reader.GetString(isbnOrd),
                PageCount = reader.IsDBNull(pageCountOrd) ? null : reader.GetInt32(pageCountOrd),
                PublisherId = reader.IsDBNull(publisherIdOrd) ? null : reader.GetInt32(publisherIdOrd),
                CoverType = reader.IsDBNull(coverTypeOrd) ? null : reader.GetString(coverTypeOrd)
            };
        }

        private static BookPrintDetailsSnapshotDTO MapReaderToBookPrintDetailsSnapshotDTO(SqlDataReader reader)
        {
            return MapReaderToBookPrintDetailsSnapshotDTO(
                reader,
                reader.GetOrdinal("book_print_id"),
                reader.GetOrdinal("work_id"),
                reader.GetOrdinal("edition_name"),
                reader.GetOrdinal("isbn"),
                reader.GetOrdinal("page_count"),
                reader.GetOrdinal("publisher_id"),
                reader.GetOrdinal("cover_type"),
                reader.GetOrdinal("title"),
                reader.GetOrdinal("publication_year"),
                reader.GetOrdinal("language"),
                reader.GetOrdinal("subject_classification"),
                reader.GetOrdinal("dewey_decimal"),
                reader.GetOrdinal("is_work_active"),
                reader.GetOrdinal("publisher_name"),
                reader.GetOrdinal("publisher_country"),
                reader.GetOrdinal("is_publisher_active"));
        }

        private static BookPrintDetailsSnapshotDTO MapReaderToBookPrintDetailsSnapshotDTO(
            SqlDataReader reader,
            int bookPrintIdOrd,
            int workIdOrd,
            int editionNameOrd,
            int isbnOrd,
            int pageCountOrd,
            int publisherIdOrd,
            int coverTypeOrd,
            int titleOrd,
            int pubYearOrd,
            int languageOrd,
            int subjectClassOrd,
            int deweyOrd,
            int isWorkActiveOrd,
            int publisherNameOrd,
            int publisherCountryOrd,
            int isPublisherActiveOrd)
        {
            return new BookPrintDetailsSnapshotDTO
            {
                BookPrintId = reader.GetInt32(bookPrintIdOrd),
                WorkId = reader.GetInt32(workIdOrd),
                EditionName = reader.IsDBNull(editionNameOrd) ? null : reader.GetString(editionNameOrd),
                Isbn = reader.IsDBNull(isbnOrd) ? null : reader.GetString(isbnOrd),
                PageCount = reader.IsDBNull(pageCountOrd) ? null : reader.GetInt32(pageCountOrd),
                PublisherId = reader.IsDBNull(publisherIdOrd) ? null : reader.GetInt32(publisherIdOrd),
                CoverType = reader.IsDBNull(coverTypeOrd) ? null : reader.GetString(coverTypeOrd),
                Title = reader.GetString(titleOrd),
                PublicationYear = reader.IsDBNull(pubYearOrd) ? null : reader.GetInt32(pubYearOrd),
                Language = reader.IsDBNull(languageOrd) ? null : reader.GetString(languageOrd),
                SubjectClassification = reader.IsDBNull(subjectClassOrd) ? null : reader.GetString(subjectClassOrd),
                DeweyDecimal = reader.IsDBNull(deweyOrd) ? null : reader.GetString(deweyOrd),
                IsWorkActive = reader.GetBoolean(isWorkActiveOrd),
                PublisherName = reader.IsDBNull(publisherNameOrd) ? null : reader.GetString(publisherNameOrd),
                PublisherCountry = reader.IsDBNull(publisherCountryOrd) ? null : reader.GetString(publisherCountryOrd),
                IsPublisherActive = reader.IsDBNull(isPublisherActiveOrd) ? null : reader.GetBoolean(isPublisherActiveOrd)
            };
        }
    }
}
