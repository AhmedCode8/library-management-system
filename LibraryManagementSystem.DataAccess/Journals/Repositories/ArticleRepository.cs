using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class ArticleRepository : IArticleRepository
    {
        private readonly string _connectionString;

        public ArticleRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Core Manifestation Write Operations (OP-06)
        // =========================================================================

        public int InsertArticle(ArticleDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertArticleQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = dto.WorkId;
            AddArticleMetadataParameters(command, dto);

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public bool UpdateArticle(ArticleDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateArticleQuery, connection);

            command.Parameters.Add("@ArticleId", SqlDbType.Int).Value = dto.ArticleId;
            AddArticleMetadataParameters(command, dto);

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool DeleteArticle(int articleId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(DeleteArticleQuery, connection);

            command.Parameters.Add("@ArticleId", SqlDbType.Int).Value = articleId;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Defensive & Integrity Guards
        // =========================================================================

        public bool ExistsById(int articleId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsByIdQuery, connection);

            command.Parameters.Add("@ArticleId", SqlDbType.Int).Value = articleId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsWorkAlreadyLinkedToJournal(int workId, int journalId, int? excludeArticleId = null)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsWorkAlreadyLinkedToJournalQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;
            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = journalId;
            command.Parameters.Add("@ExcludeArticleId", SqlDbType.Int).Value = excludeArticleId.HasValue ? excludeArticleId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool HasArticlesForWork(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasArticlesForWorkQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Direct Reads, Joined Snapshots & Academic Catalog Search
        // =========================================================================

        public ArticleDTO? GetById(int articleId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@ArticleId", SqlDbType.Int).Value = articleId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToArticleDTO(reader);
            }

            return null;
        }

        public IEnumerable<ArticleDTO> GetByWorkId(int workId)
        {
            var articles = new List<ArticleDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByWorkIdQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return articles;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int articleIdOrd = reader.GetOrdinal("article_id");
            int workIdOrd = reader.GetOrdinal("work_id");
            int journalIdOrd = reader.GetOrdinal("journal_id");
            int volumeOrd = reader.GetOrdinal("volume");
            int issueOrd = reader.GetOrdinal("issue");
            int pagesRangeOrd = reader.GetOrdinal("pages_range");

            while (reader.Read())
            {
                articles.Add(MapReaderToArticleDTO(
                    reader,
                    articleIdOrd,
                    workIdOrd,
                    journalIdOrd,
                    volumeOrd,
                    issueOrd,
                    pagesRangeOrd));
            }

            return articles;
        }

        public ArticleDetailsSnapshotDTO? GetArticleDetailsById(int articleId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetArticleDetailsByIdQuery, connection);

            command.Parameters.Add("@ArticleId", SqlDbType.Int).Value = articleId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToArticleDetailsSnapshotDTO(reader);
            }

            return null;
        }

        public IEnumerable<ArticleDetailsSnapshotDTO> GetArticlesByJournalId(int journalId, bool activeWorksOnly = true)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetArticlesByJournalIdQuery, connection);

            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = journalId;
            command.Parameters.Add("@ActiveWorksOnly", SqlDbType.Bit).Value = activeWorksOnly;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadArticleDetailsSnapshots(reader);
        }

        public IEnumerable<ArticleDetailsSnapshotDTO> SearchArticlesCatalog(
            string? searchTerm = null,
            int? journalId = null,
            bool? isWorkActive = null)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchArticlesCatalogQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;
            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = journalId.HasValue ? journalId.Value : DBNull.Value;
            command.Parameters.Add("@IsWorkActive", SqlDbType.Bit).Value = isWorkActive.HasValue ? isWorkActive.Value : DBNull.Value;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadArticleDetailsSnapshots(reader);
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

        private static void AddArticleMetadataParameters(SqlCommand command, ArticleDTO dto)
        {
            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = dto.JournalId;
            command.Parameters.Add("@Volume", SqlDbType.Int).Value = dto.Volume.HasValue ? dto.Volume.Value : DBNull.Value;
            command.Parameters.Add("@Issue", SqlDbType.Int).Value = dto.Issue.HasValue ? dto.Issue.Value : DBNull.Value;
            command.Parameters.Add("@PagesRange", SqlDbType.NVarChar, 100).Value = (object?)dto.PagesRange ?? DBNull.Value;
        }

        private static List<ArticleDetailsSnapshotDTO> ReadArticleDetailsSnapshots(SqlDataReader reader)
        {
            var snapshots = new List<ArticleDetailsSnapshotDTO>();

            if (!reader.HasRows)
            {
                return snapshots;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int articleIdOrd = reader.GetOrdinal("article_id");
            int workIdOrd = reader.GetOrdinal("work_id");
            int journalIdOrd = reader.GetOrdinal("journal_id");
            int volumeOrd = reader.GetOrdinal("volume");
            int issueOrd = reader.GetOrdinal("issue");
            int pagesRangeOrd = reader.GetOrdinal("pages_range");
            int titleOrd = reader.GetOrdinal("title");
            int pubYearOrd = reader.GetOrdinal("publication_year");
            int languageOrd = reader.GetOrdinal("language");
            int subjectClassOrd = reader.GetOrdinal("subject_classification");
            int deweyOrd = reader.GetOrdinal("dewey_decimal");
            int isWorkActiveOrd = reader.GetOrdinal("is_work_active");
            int journalNameOrd = reader.GetOrdinal("journal_name");
            int issnOrd = reader.GetOrdinal("issn");

            while (reader.Read())
            {
                snapshots.Add(MapReaderToArticleDetailsSnapshotDTO(
                    reader,
                    articleIdOrd,
                    workIdOrd,
                    journalIdOrd,
                    volumeOrd,
                    issueOrd,
                    pagesRangeOrd,
                    titleOrd,
                    pubYearOrd,
                    languageOrd,
                    subjectClassOrd,
                    deweyOrd,
                    isWorkActiveOrd,
                    journalNameOrd,
                    issnOrd));
            }

            return snapshots;
        }

        private static ArticleDTO MapReaderToArticleDTO(SqlDataReader reader)
        {
            return MapReaderToArticleDTO(
                reader,
                reader.GetOrdinal("article_id"),
                reader.GetOrdinal("work_id"),
                reader.GetOrdinal("journal_id"),
                reader.GetOrdinal("volume"),
                reader.GetOrdinal("issue"),
                reader.GetOrdinal("pages_range"));
        }

        private static ArticleDTO MapReaderToArticleDTO(
            SqlDataReader reader,
            int articleIdOrd,
            int workIdOrd,
            int journalIdOrd,
            int volumeOrd,
            int issueOrd,
            int pagesRangeOrd)
        {
            return new ArticleDTO
            {
                ArticleId = reader.GetInt32(articleIdOrd),
                WorkId = reader.GetInt32(workIdOrd),
                JournalId = reader.GetInt32(journalIdOrd),
                Volume = reader.IsDBNull(volumeOrd) ? null : reader.GetInt32(volumeOrd),
                Issue = reader.IsDBNull(issueOrd) ? null : reader.GetInt32(issueOrd),
                PagesRange = reader.IsDBNull(pagesRangeOrd) ? null : reader.GetString(pagesRangeOrd)
            };
        }

        private static ArticleDetailsSnapshotDTO MapReaderToArticleDetailsSnapshotDTO(SqlDataReader reader)
        {
            return MapReaderToArticleDetailsSnapshotDTO(
                reader,
                reader.GetOrdinal("article_id"),
                reader.GetOrdinal("work_id"),
                reader.GetOrdinal("journal_id"),
                reader.GetOrdinal("volume"),
                reader.GetOrdinal("issue"),
                reader.GetOrdinal("pages_range"),
                reader.GetOrdinal("title"),
                reader.GetOrdinal("publication_year"),
                reader.GetOrdinal("language"),
                reader.GetOrdinal("subject_classification"),
                reader.GetOrdinal("dewey_decimal"),
                reader.GetOrdinal("is_work_active"),
                reader.GetOrdinal("journal_name"),
                reader.GetOrdinal("issn"));
        }

        private static ArticleDetailsSnapshotDTO MapReaderToArticleDetailsSnapshotDTO(
            SqlDataReader reader,
            int articleIdOrd,
            int workIdOrd,
            int journalIdOrd,
            int volumeOrd,
            int issueOrd,
            int pagesRangeOrd,
            int titleOrd,
            int pubYearOrd,
            int languageOrd,
            int subjectClassOrd,
            int deweyOrd,
            int isWorkActiveOrd,
            int journalNameOrd,
            int issnOrd)
        {
            return new ArticleDetailsSnapshotDTO
            {
                ArticleId = reader.GetInt32(articleIdOrd),
                WorkId = reader.GetInt32(workIdOrd),
                JournalId = reader.GetInt32(journalIdOrd),
                Volume = reader.IsDBNull(volumeOrd) ? null : reader.GetInt32(volumeOrd),
                Issue = reader.IsDBNull(issueOrd) ? null : reader.GetInt32(issueOrd),
                PagesRange = reader.IsDBNull(pagesRangeOrd) ? null : reader.GetString(pagesRangeOrd),
                Title = reader.GetString(titleOrd),
                PublicationYear = reader.IsDBNull(pubYearOrd) ? null : reader.GetInt32(pubYearOrd),
                Language = reader.IsDBNull(languageOrd) ? null : reader.GetString(languageOrd),
                SubjectClassification = reader.IsDBNull(subjectClassOrd) ? null : reader.GetString(subjectClassOrd),
                DeweyDecimal = reader.IsDBNull(deweyOrd) ? null : reader.GetString(deweyOrd),
                IsWorkActive = reader.GetBoolean(isWorkActiveOrd),
                JournalName = reader.GetString(journalNameOrd),
                Issn = reader.IsDBNull(issnOrd) ? null : reader.GetString(issnOrd)
            };
        }
    }
}
