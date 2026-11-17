using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DataAccess.Extensions;
using LibraryManagementSystem.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class WorkRepository : IWorkRepository
    {
        private readonly string _connectionString;

        public WorkRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Create & Update Operations (OP-03)
        // =========================================================================

        public int InsertWork(WorkDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertWorkQuery, connection);

            command.Parameters.Add("@Title", SqlDbType.NVarChar, 500).Value = dto.Title;
            command.Parameters.Add("@ParentWorkId", SqlDbType.Int).Value = dto.ParentWorkId.HasValue ? dto.ParentWorkId.Value : DBNull.Value;
            command.Parameters.Add("@PublicationYear", SqlDbType.Int).Value = dto.PublicationYear.HasValue ? dto.PublicationYear.Value : DBNull.Value;
            command.Parameters.Add("@Language", SqlDbType.NVarChar, 100).Value = (object?)dto.Language ?? DBNull.Value;
            command.Parameters.Add("@Description", SqlDbType.NVarChar, -1).Value = (object?)dto.Description ?? DBNull.Value;
            command.Parameters.Add("@SubjectClassification", SqlDbType.NVarChar, 255).Value = (object?)dto.SubjectClassification ?? DBNull.Value;
            command.Parameters.Add("@DeweyDecimal", SqlDbType.NVarChar, 100).Value = (object?)dto.DeweyDecimal ?? DBNull.Value;
            command.Parameters.Add("@ContentType", SqlDbType.VarChar, 50).Value = dto.ContentType.ToSqlString();
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = dto.IsActive;
            command.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = dto.CreatedAt;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public bool UpdateWork(WorkDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateWorkQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = dto.WorkId;
            command.Parameters.Add("@Title", SqlDbType.NVarChar, 500).Value = dto.Title;
            command.Parameters.Add("@ParentWorkId", SqlDbType.Int).Value = dto.ParentWorkId.HasValue ? dto.ParentWorkId.Value : DBNull.Value;
            command.Parameters.Add("@PublicationYear", SqlDbType.Int).Value = dto.PublicationYear.HasValue ? dto.PublicationYear.Value : DBNull.Value;
            command.Parameters.Add("@Language", SqlDbType.NVarChar, 100).Value = (object?)dto.Language ?? DBNull.Value;
            command.Parameters.Add("@Description", SqlDbType.NVarChar, -1).Value = (object?)dto.Description ?? DBNull.Value;
            command.Parameters.Add("@SubjectClassification", SqlDbType.NVarChar, 255).Value = (object?)dto.SubjectClassification ?? DBNull.Value;
            command.Parameters.Add("@DeweyDecimal", SqlDbType.NVarChar, 100).Value = (object?)dto.DeweyDecimal ?? DBNull.Value;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool DetachFromParent(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(DetachFromParentQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Defensive, Tree Cycle & Exclusive Routing Checks
        // =========================================================================

        public bool ExistsAndIsActive(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsAndIsActiveQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool CreatesCircularReference(int workId, int targetParentId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(CreatesCircularReferenceQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;
            command.Parameters.Add("@TargetParentId", SqlDbType.Int).Value = targetParentId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public (WorkContentType ContentType, bool IsActive)? GetWorkRoutingSnapshot(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetWorkRoutingSnapshotQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                int contentTypeOrd = reader.GetOrdinal("content_type");
                int isActiveOrd = reader.GetOrdinal("is_active");

                WorkContentType contentType = reader.GetString(contentTypeOrd).ToWorkContentType();
                bool isActive = reader.GetBoolean(isActiveOrd);

                return (contentType, isActive);
            }

            return null;
        }

        public bool IsTitleTakenUnderParent(string title, int? parentWorkId, WorkContentType contentType, int? excludeId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title, nameof(title));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsTitleTakenUnderParentQuery, connection);

            command.Parameters.Add("@Title", SqlDbType.NVarChar, 500).Value = title;
            command.Parameters.Add("@ParentWorkId", SqlDbType.Int).Value = parentWorkId.HasValue ? parentWorkId.Value : DBNull.Value;
            command.Parameters.Add("@ContentType", SqlDbType.VarChar, 50).Value = contentType.ToSqlString();
            command.Parameters.Add("@ExcludeWorkId", SqlDbType.Int).Value = excludeId.HasValue ? excludeId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Read & Tree Traversal Operations
        // =========================================================================

        public WorkDTO? GetById(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToWorkDTO(reader);
            }

            return null;
        }

        public IEnumerable<WorkDTO> GetChildWorks(int parentWorkId, bool activeOnly = true)
        {
            var childWorks = new List<WorkDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetDirectChildWorksQuery, connection);

            command.Parameters.Add("@ParentWorkId", SqlDbType.Int).Value = parentWorkId;
            command.Parameters.Add("@ActiveOnly", SqlDbType.Bit).Value = activeOnly;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return childWorks;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int workIdOrd = reader.GetOrdinal("work_id");
            int titleOrd = reader.GetOrdinal("title");
            int parentWorkIdOrd = reader.GetOrdinal("parent_work_id");
            int pubYearOrd = reader.GetOrdinal("publication_year");
            int languageOrd = reader.GetOrdinal("language");
            int descriptionOrd = reader.GetOrdinal("description");
            int subjectClassOrd = reader.GetOrdinal("subject_classification");
            int deweyOrd = reader.GetOrdinal("dewey_decimal");
            int contentTypeOrd = reader.GetOrdinal("content_type");
            int isActiveOrd = reader.GetOrdinal("is_active");
            int createdAtOrd = reader.GetOrdinal("created_at");
            int updatedAtOrd = reader.GetOrdinal("updated_at");

            while (reader.Read())
            {
                childWorks.Add(MapReaderToWorkDTO(
                    reader,
                    workIdOrd,
                    titleOrd,
                    parentWorkIdOrd,
                    pubYearOrd,
                    languageOrd,
                    descriptionOrd,
                    subjectClassOrd,
                    deweyOrd,
                    contentTypeOrd,
                    isActiveOrd,
                    createdAtOrd,
                    updatedAtOrd));
            }

            return childWorks;
        }

        public IEnumerable<(int WorkId, string Title, int DepthLevel)> GetWorkAncestorsBreadcrumb(int workId)
        {
            var breadcrumbs = new List<(int WorkId, string Title, int DepthLevel)>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetWorkAncestorsBreadcrumbQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return breadcrumbs;
            }

            int workIdOrd = reader.GetOrdinal("work_id");
            int titleOrd = reader.GetOrdinal("title");
            int depthLevelOrd = reader.GetOrdinal("depth_level");

            while (reader.Read())
            {
                breadcrumbs.Add((
                    reader.GetInt32(workIdOrd),
                    reader.GetString(titleOrd),
                    reader.GetInt32(depthLevelOrd)));
            }

            return breadcrumbs;
        }

        public IEnumerable<(int WorkId, string Title, int? ParentWorkId, int Level)> GetFullSubtreeDescendants(int rootWorkId)
        {
            var descendants = new List<(int WorkId, string Title, int? ParentWorkId, int Level)>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetFullSubtreeDescendantsQuery, connection);

            command.Parameters.Add("@RootWorkId", SqlDbType.Int).Value = rootWorkId;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return descendants;
            }

            int workIdOrd = reader.GetOrdinal("work_id");
            int titleOrd = reader.GetOrdinal("title");
            int parentWorkIdOrd = reader.GetOrdinal("parent_work_id");
            int levelOrd = reader.GetOrdinal("level");

            while (reader.Read())
            {
                descendants.Add((
                    reader.GetInt32(workIdOrd),
                    reader.GetString(titleOrd),
                    reader.IsDBNull(parentWorkIdOrd) ? null : reader.GetInt32(parentWorkIdOrd),
                    reader.GetInt32(levelOrd)));
            }

            return descendants;
        }

        // =========================================================================
        // 4. Catalog Search, Lookups & Deactivation Guards
        // =========================================================================

        public IEnumerable<WorkDTO> SearchWorks(string? searchTerm = null, WorkContentType? contentType = null, bool? isActive = null)
        {
            var works = new List<WorkDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchWorksQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;
            command.Parameters.Add("@ContentType", SqlDbType.VarChar, 50).Value = contentType.HasValue ? contentType.Value.ToSqlString() : DBNull.Value;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive.HasValue ? isActive.Value : DBNull.Value;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return works;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int workIdOrd = reader.GetOrdinal("work_id");
            int titleOrd = reader.GetOrdinal("title");
            int parentWorkIdOrd = reader.GetOrdinal("parent_work_id");
            int pubYearOrd = reader.GetOrdinal("publication_year");
            int languageOrd = reader.GetOrdinal("language");
            int descriptionOrd = reader.GetOrdinal("description");
            int subjectClassOrd = reader.GetOrdinal("subject_classification");
            int deweyOrd = reader.GetOrdinal("dewey_decimal");
            int contentTypeOrd = reader.GetOrdinal("content_type");
            int isActiveOrd = reader.GetOrdinal("is_active");
            int createdAtOrd = reader.GetOrdinal("created_at");
            int updatedAtOrd = reader.GetOrdinal("updated_at");

            while (reader.Read())
            {
                works.Add(MapReaderToWorkDTO(
                    reader,
                    workIdOrd,
                    titleOrd,
                    parentWorkIdOrd,
                    pubYearOrd,
                    languageOrd,
                    descriptionOrd,
                    subjectClassOrd,
                    deweyOrd,
                    contentTypeOrd,
                    isActiveOrd,
                    createdAtOrd,
                    updatedAtOrd));
            }

            return works;
        }

        public IEnumerable<(int WorkId, string Title, WorkContentType ContentType)> GetEligibleParentsLookup(int? excludeWorkId = null, string? searchTerm = null)
        {
            var eligibleParents = new List<(int WorkId, string Title, WorkContentType ContentType)>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetEligibleParentsLookupQuery, connection);

            command.Parameters.Add("@ExcludeWorkId", SqlDbType.Int).Value = excludeWorkId.HasValue ? excludeWorkId.Value : DBNull.Value;
            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return eligibleParents;
            }

            int workIdOrd = reader.GetOrdinal("work_id");
            int titleOrd = reader.GetOrdinal("title");
            int contentTypeOrd = reader.GetOrdinal("content_type");

            while (reader.Read())
            {
                eligibleParents.Add((
                    reader.GetInt32(workIdOrd),
                    reader.GetString(titleOrd),
                    reader.GetString(contentTypeOrd).ToWorkContentType()));
            }

            return eligibleParents;
        }

        public bool HasActiveChildWorks(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasActiveChildWorksQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 5. Mapping Helpers
        // =========================================================================

        private static WorkDTO MapReaderToWorkDTO(SqlDataReader reader)
        {
            return MapReaderToWorkDTO(
                reader,
                reader.GetOrdinal("work_id"),
                reader.GetOrdinal("title"),
                reader.GetOrdinal("parent_work_id"),
                reader.GetOrdinal("publication_year"),
                reader.GetOrdinal("language"),
                reader.GetOrdinal("description"),
                reader.GetOrdinal("subject_classification"),
                reader.GetOrdinal("dewey_decimal"),
                reader.GetOrdinal("content_type"),
                reader.GetOrdinal("is_active"),
                reader.GetOrdinal("created_at"),
                reader.GetOrdinal("updated_at"));
        }

        private static WorkDTO MapReaderToWorkDTO(
            SqlDataReader reader,
            int workIdOrd,
            int titleOrd,
            int parentWorkIdOrd,
            int pubYearOrd,
            int languageOrd,
            int descriptionOrd,
            int subjectClassOrd,
            int deweyOrd,
            int contentTypeOrd,
            int isActiveOrd,
            int createdAtOrd,
            int updatedAtOrd)
        {
            return new WorkDTO
            {
                WorkId = reader.GetInt32(workIdOrd),
                Title = reader.GetString(titleOrd),
                ParentWorkId = reader.IsDBNull(parentWorkIdOrd) ? null : reader.GetInt32(parentWorkIdOrd),
                PublicationYear = reader.IsDBNull(pubYearOrd) ? null : reader.GetInt32(pubYearOrd),
                Language = reader.IsDBNull(languageOrd) ? null : reader.GetString(languageOrd),
                Description = reader.IsDBNull(descriptionOrd) ? null : reader.GetString(descriptionOrd),
                SubjectClassification = reader.IsDBNull(subjectClassOrd) ? null : reader.GetString(subjectClassOrd),
                DeweyDecimal = reader.IsDBNull(deweyOrd) ? null : reader.GetString(deweyOrd),
                ContentType = reader.GetString(contentTypeOrd).ToWorkContentType(),
                IsActive = reader.GetBoolean(isActiveOrd),
                CreatedAt = reader.GetDateTime(createdAtOrd),
                UpdatedAt = reader.IsDBNull(updatedAtOrd) ? null : reader.GetDateTime(updatedAtOrd)
            };
        }
    }
}
