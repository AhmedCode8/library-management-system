using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DataAccess.Extensions;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.ElectronicBooks;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class BookElecRepository : IBookElecRepository
    {
        private readonly string _connectionString;

        public BookElecRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Core Manifestation Write Operations (OP-05)
        // =========================================================================

        public int InsertBookElec(BookElecDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertBookElecQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = dto.WorkId;
            AddBookElecMetadataParameters(command, dto);

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public (int WorkId, int ElecId) InsertWorkWithBookElecAtomic(WorkDTO workDto, BookElecDTO bookElecDto)
        {
            ArgumentNullException.ThrowIfNull(workDto, nameof(workDto));
            ArgumentNullException.ThrowIfNull(bookElecDto, nameof(bookElecDto));

            if (workDto.ContentType != WorkContentType.BookElec)
            {
                throw new ArgumentException(
                    $"Atomic electronic book creation requires {nameof(WorkDTO.ContentType)} to be {nameof(WorkContentType.BookElec)}.",
                    nameof(workDto));
            }

            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            using var transaction = connection.BeginTransaction();
            try
            {
                int newWorkId;
                using (var workCommand = new SqlCommand(InsertWorkForAtomicBookElecQuery, connection, transaction))
                {
                    workCommand.Parameters.Add("@Title", SqlDbType.NVarChar, 500).Value = workDto.Title;
                    workCommand.Parameters.Add("@ParentWorkId", SqlDbType.Int).Value = workDto.ParentWorkId.HasValue ? workDto.ParentWorkId.Value : DBNull.Value;
                    workCommand.Parameters.Add("@PublicationYear", SqlDbType.Int).Value = workDto.PublicationYear.HasValue ? workDto.PublicationYear.Value : DBNull.Value;
                    workCommand.Parameters.Add("@Language", SqlDbType.NVarChar, 100).Value = (object?)workDto.Language ?? DBNull.Value;
                    workCommand.Parameters.Add("@Description", SqlDbType.NVarChar, -1).Value = (object?)workDto.Description ?? DBNull.Value;
                    workCommand.Parameters.Add("@SubjectClassification", SqlDbType.NVarChar, 255).Value = (object?)workDto.SubjectClassification ?? DBNull.Value;
                    workCommand.Parameters.Add("@DeweyDecimal", SqlDbType.NVarChar, 100).Value = (object?)workDto.DeweyDecimal ?? DBNull.Value;
                    workCommand.Parameters.Add("@ContentType", SqlDbType.VarChar, 50).Value = WorkContentType.BookElec.ToSqlString();
                    workCommand.Parameters.Add("@IsActive", SqlDbType.Bit).Value = workDto.IsActive;
                    workCommand.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = workDto.CreatedAt;

                    object? workResult = workCommand.ExecuteScalar();
                    newWorkId = workResult != null && workResult != DBNull.Value ? Convert.ToInt32(workResult) : 0;
                }

                if (newWorkId <= 0)
                {
                    throw new InvalidOperationException("Failed to generate a valid work_id during atomic electronic book creation.");
                }

                int newElecId;
                using (var elecCommand = new SqlCommand(InsertBookElecQuery, connection, transaction))
                {
                    elecCommand.Parameters.Add("@WorkId", SqlDbType.Int).Value = newWorkId;
                    AddBookElecMetadataParameters(elecCommand, bookElecDto);

                    object? elecResult = elecCommand.ExecuteScalar();
                    newElecId = elecResult != null && elecResult != DBNull.Value ? Convert.ToInt32(elecResult) : 0;
                }

                if (newElecId <= 0)
                {
                    throw new InvalidOperationException("Failed to generate a valid elec_id during atomic electronic book creation.");
                }

                transaction.Commit();
                return (newWorkId, newElecId);
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool UpdateBookElec(BookElecDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateBookElecQuery, connection);

            command.Parameters.Add("@ElecId", SqlDbType.Int).Value = dto.ElecId;
            AddBookElecMetadataParameters(command, dto);

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool DeleteBookElec(int elecId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(DeleteBookElecQuery, connection);

            command.Parameters.Add("@ElecId", SqlDbType.Int).Value = elecId;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool UpdateAccessUrl(int elecId, string newAccessUrl)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(newAccessUrl, nameof(newAccessUrl));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateAccessUrlQuery, connection);

            command.Parameters.Add("@ElecId", SqlDbType.Int).Value = elecId;
            command.Parameters.Add("@AccessUrl", SqlDbType.NVarChar, 1000).Value = newAccessUrl;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Defensive & Uniqueness Guards
        // =========================================================================

        public bool IsIsbnTaken(string isbn, int? excludeElecId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(isbn, nameof(isbn));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsIsbnTakenQuery, connection);

            command.Parameters.Add("@Isbn", SqlDbType.NVarChar, 50).Value = isbn;
            command.Parameters.Add("@ExcludeElecId", SqlDbType.Int).Value = excludeElecId.HasValue ? excludeElecId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool ExistsById(int elecId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsByIdQuery, connection);

            command.Parameters.Add("@ElecId", SqlDbType.Int).Value = elecId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsFormatOrUrlDuplicateForWork(int workId, string? fileFormat, string? accessUrl, int? excludeElecId = null)
        {
            bool hasFormat = !string.IsNullOrWhiteSpace(fileFormat);
            bool hasUrl = !string.IsNullOrWhiteSpace(accessUrl);

            if (!hasFormat && !hasUrl)
            {
                return false;
            }

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsFormatOrUrlDuplicateForWorkQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;
            command.Parameters.Add("@FileFormat", SqlDbType.NVarChar, 50).Value = hasFormat ? fileFormat! : DBNull.Value;
            command.Parameters.Add("@AccessUrl", SqlDbType.NVarChar, 1000).Value = hasUrl ? accessUrl! : DBNull.Value;
            command.Parameters.Add("@ExcludeElecId", SqlDbType.Int).Value = excludeElecId.HasValue ? excludeElecId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsAccessUrlTaken(string accessUrl, int? excludeElecId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(accessUrl, nameof(accessUrl));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsAccessUrlTakenQuery, connection);

            command.Parameters.Add("@AccessUrl", SqlDbType.NVarChar, 1000).Value = accessUrl;
            command.Parameters.Add("@ExcludeElecId", SqlDbType.Int).Value = excludeElecId.HasValue ? excludeElecId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool HasManifestationsForWork(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasManifestationsForWorkQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Direct Reads, Joined Snapshots & Digital Catalog Search
        // =========================================================================

        public BookElecDTO? GetById(int elecId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@ElecId", SqlDbType.Int).Value = elecId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToBookElecDTO(reader);
            }

            return null;
        }

        public IEnumerable<BookElecDTO> GetByWorkId(int workId)
        {
            var manifestations = new List<BookElecDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByWorkIdQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return manifestations;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int elecIdOrd = reader.GetOrdinal("elec_id");
            int workIdOrd = reader.GetOrdinal("work_id");
            int isbnOrd = reader.GetOrdinal("isbn");
            int fileFormatOrd = reader.GetOrdinal("file_format");
            int fileSizeMbOrd = reader.GetOrdinal("file_size_mb");
            int accessUrlOrd = reader.GetOrdinal("access_url");
            int drmProtectionOrd = reader.GetOrdinal("drm_protection");

            while (reader.Read())
            {
                manifestations.Add(MapReaderToBookElecDTO(
                    reader,
                    elecIdOrd,
                    workIdOrd,
                    isbnOrd,
                    fileFormatOrd,
                    fileSizeMbOrd,
                    accessUrlOrd,
                    drmProtectionOrd));
            }

            return manifestations;
        }

        public BookElecDetailsSnapshotDTO? GetBookElecWithWorkById(int elecId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetBookElecWithWorkByIdQuery, connection);

            command.Parameters.Add("@ElecId", SqlDbType.Int).Value = elecId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToBookElecDetailsSnapshotDTO(reader);
            }

            return null;
        }

        public BookElecDTO? GetByIsbn(string isbn)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(isbn, nameof(isbn));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIsbnQuery, connection);

            command.Parameters.Add("@Isbn", SqlDbType.NVarChar, 50).Value = isbn;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToBookElecDTO(reader);
            }

            return null;
        }

        public IEnumerable<BookElecDetailsSnapshotDTO> SearchElectronicBooksCatalog(
            string? searchTerm = null,
            string? fileFormat = null,
            bool? drmProtection = null,
            bool? isWorkActive = null)
        {
            var results = new List<BookElecDetailsSnapshotDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchElectronicBooksCatalogQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;
            command.Parameters.Add("@FileFormat", SqlDbType.NVarChar, 50).Value = string.IsNullOrWhiteSpace(fileFormat) ? DBNull.Value : fileFormat;
            command.Parameters.Add("@DrmProtection", SqlDbType.Bit).Value = drmProtection.HasValue ? drmProtection.Value : DBNull.Value;
            command.Parameters.Add("@IsWorkActive", SqlDbType.Bit).Value = isWorkActive.HasValue ? isWorkActive.Value : DBNull.Value;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return results;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int elecIdOrd = reader.GetOrdinal("elec_id");
            int workIdOrd = reader.GetOrdinal("work_id");
            int isbnOrd = reader.GetOrdinal("isbn");
            int fileFormatOrd = reader.GetOrdinal("file_format");
            int fileSizeMbOrd = reader.GetOrdinal("file_size_mb");
            int accessUrlOrd = reader.GetOrdinal("access_url");
            int drmProtectionOrd = reader.GetOrdinal("drm_protection");
            int titleOrd = reader.GetOrdinal("title");
            int pubYearOrd = reader.GetOrdinal("publication_year");
            int languageOrd = reader.GetOrdinal("language");
            int subjectClassOrd = reader.GetOrdinal("subject_classification");
            int deweyOrd = reader.GetOrdinal("dewey_decimal");
            int isWorkActiveOrd = reader.GetOrdinal("is_work_active");

            while (reader.Read())
            {
                results.Add(MapReaderToBookElecDetailsSnapshotDTO(
                    reader,
                    elecIdOrd,
                    workIdOrd,
                    isbnOrd,
                    fileFormatOrd,
                    fileSizeMbOrd,
                    accessUrlOrd,
                    drmProtectionOrd,
                    titleOrd,
                    pubYearOrd,
                    languageOrd,
                    subjectClassOrd,
                    deweyOrd,
                    isWorkActiveOrd));
            }

            return results;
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

        private static void AddBookElecMetadataParameters(SqlCommand command, BookElecDTO dto)
        {
            command.Parameters.Add("@Isbn", SqlDbType.NVarChar, 50).Value = (object?)dto.Isbn ?? DBNull.Value;
            command.Parameters.Add("@FileFormat", SqlDbType.NVarChar, 50).Value = (object?)dto.FileFormat ?? DBNull.Value;
            command.Parameters.Add("@FileSizeMb", SqlDbType.Float).Value = dto.FileSizeMb.HasValue ? dto.FileSizeMb.Value : DBNull.Value;
            command.Parameters.Add("@AccessUrl", SqlDbType.NVarChar, 1000).Value = (object?)dto.AccessUrl ?? DBNull.Value;
            command.Parameters.Add("@DrmProtection", SqlDbType.Bit).Value = dto.DrmProtection;
        }

        private static BookElecDTO MapReaderToBookElecDTO(SqlDataReader reader)
        {
            return MapReaderToBookElecDTO(
                reader,
                reader.GetOrdinal("elec_id"),
                reader.GetOrdinal("work_id"),
                reader.GetOrdinal("isbn"),
                reader.GetOrdinal("file_format"),
                reader.GetOrdinal("file_size_mb"),
                reader.GetOrdinal("access_url"),
                reader.GetOrdinal("drm_protection"));
        }

        private static BookElecDTO MapReaderToBookElecDTO(
            SqlDataReader reader,
            int elecIdOrd,
            int workIdOrd,
            int isbnOrd,
            int fileFormatOrd,
            int fileSizeMbOrd,
            int accessUrlOrd,
            int drmProtectionOrd)
        {
            return new BookElecDTO
            {
                ElecId = reader.GetInt32(elecIdOrd),
                WorkId = reader.GetInt32(workIdOrd),
                Isbn = reader.IsDBNull(isbnOrd) ? null : reader.GetString(isbnOrd),
                FileFormat = reader.IsDBNull(fileFormatOrd) ? null : reader.GetString(fileFormatOrd),
                FileSizeMb = reader.IsDBNull(fileSizeMbOrd) ? null : reader.GetDouble(fileSizeMbOrd),
                AccessUrl = reader.IsDBNull(accessUrlOrd) ? null : reader.GetString(accessUrlOrd),
                DrmProtection = reader.GetBoolean(drmProtectionOrd)
            };
        }

        private static BookElecDetailsSnapshotDTO MapReaderToBookElecDetailsSnapshotDTO(SqlDataReader reader)
        {
            return MapReaderToBookElecDetailsSnapshotDTO(
                reader,
                reader.GetOrdinal("elec_id"),
                reader.GetOrdinal("work_id"),
                reader.GetOrdinal("isbn"),
                reader.GetOrdinal("file_format"),
                reader.GetOrdinal("file_size_mb"),
                reader.GetOrdinal("access_url"),
                reader.GetOrdinal("drm_protection"),
                reader.GetOrdinal("title"),
                reader.GetOrdinal("publication_year"),
                reader.GetOrdinal("language"),
                reader.GetOrdinal("subject_classification"),
                reader.GetOrdinal("dewey_decimal"),
                reader.GetOrdinal("is_work_active"));
        }

        private static BookElecDetailsSnapshotDTO MapReaderToBookElecDetailsSnapshotDTO(
            SqlDataReader reader,
            int elecIdOrd,
            int workIdOrd,
            int isbnOrd,
            int fileFormatOrd,
            int fileSizeMbOrd,
            int accessUrlOrd,
            int drmProtectionOrd,
            int titleOrd,
            int pubYearOrd,
            int languageOrd,
            int subjectClassOrd,
            int deweyOrd,
            int isWorkActiveOrd)
        {
            return new BookElecDetailsSnapshotDTO
            {
                ElecId = reader.GetInt32(elecIdOrd),
                WorkId = reader.GetInt32(workIdOrd),
                Isbn = reader.IsDBNull(isbnOrd) ? null : reader.GetString(isbnOrd),
                FileFormat = reader.IsDBNull(fileFormatOrd) ? null : reader.GetString(fileFormatOrd),
                FileSizeMb = reader.IsDBNull(fileSizeMbOrd) ? null : reader.GetDouble(fileSizeMbOrd),
                AccessUrl = reader.IsDBNull(accessUrlOrd) ? null : reader.GetString(accessUrlOrd),
                DrmProtection = reader.GetBoolean(drmProtectionOrd),
                Title = reader.GetString(titleOrd),
                PublicationYear = reader.IsDBNull(pubYearOrd) ? null : reader.GetInt32(pubYearOrd),
                Language = reader.IsDBNull(languageOrd) ? null : reader.GetString(languageOrd),
                SubjectClassification = reader.IsDBNull(subjectClassOrd) ? null : reader.GetString(subjectClassOrd),
                DeweyDecimal = reader.IsDBNull(deweyOrd) ? null : reader.GetString(deweyOrd),
                IsWorkActive = reader.GetBoolean(isWorkActiveOrd)
            };
        }
    }
}
