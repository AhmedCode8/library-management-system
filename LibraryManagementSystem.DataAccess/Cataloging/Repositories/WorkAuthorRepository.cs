using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DataAccess.Extensions;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.Cataloging;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class WorkAuthorRepository : IWorkAuthorRepository
    {
        private readonly string _connectionString;

        public WorkAuthorRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Composite Assignment Write Operations (OP-04)
        // =========================================================================

        public bool InsertWorkAuthor(WorkAuthorDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertWorkAuthorQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = dto.WorkId;
            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = dto.AuthorId;
            command.Parameters.Add("@Role", SqlDbType.NVarChar, 100).Value = dto.Role;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool DeleteWorkAuthor(int workId, int authorId, string role)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role, nameof(role));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(DeleteWorkAuthorQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;
            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = authorId;
            command.Parameters.Add("@Role", SqlDbType.NVarChar, 100).Value = role;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool UpdateContributorRole(int workId, int authorId, string oldRole, string newRole)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(oldRole, nameof(oldRole));
            ArgumentException.ThrowIfNullOrWhiteSpace(newRole, nameof(newRole));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateContributorRoleQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;
            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = authorId;
            command.Parameters.Add("@OldRole", SqlDbType.NVarChar, 100).Value = oldRole;
            command.Parameters.Add("@NewRole", SqlDbType.NVarChar, 100).Value = newRole;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Triplet & Referential Integrity Guards
        // =========================================================================

        public bool ExistsAssignment(int workId, int authorId, string role)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role, nameof(role));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsAssignmentQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;
            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = authorId;
            command.Parameters.Add("@Role", SqlDbType.NVarChar, 100).Value = role;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool HasAnyContributors(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasAnyContributorsQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool HasLinkedActiveWorks(int authorId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasLinkedActiveWorksQuery, connection);

            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = authorId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Joined Snapshot Reads & Lookups
        // =========================================================================

        public IEnumerable<WorkContributorSnapshotDTO> GetContributorsByWorkId(int workId)
        {
            var contributors = new List<WorkContributorSnapshotDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetContributorsByWorkIdQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return contributors;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int workIdOrd = reader.GetOrdinal("work_id");
            int authorIdOrd = reader.GetOrdinal("author_id");
            int fullNameOrd = reader.GetOrdinal("full_name");
            int nationalityOrd = reader.GetOrdinal("nationality");
            int isAuthorActiveOrd = reader.GetOrdinal("is_author_active");
            int roleOrd = reader.GetOrdinal("role");

            while (reader.Read())
            {
                contributors.Add(new WorkContributorSnapshotDTO
                {
                    WorkId = reader.GetInt32(workIdOrd),
                    AuthorId = reader.GetInt32(authorIdOrd),
                    AuthorFullName = reader.GetString(fullNameOrd),
                    Nationality = reader.IsDBNull(nationalityOrd) ? null : reader.GetString(nationalityOrd),
                    IsAuthorActive = reader.GetBoolean(isAuthorActiveOrd),
                    Role = reader.GetString(roleOrd)
                });
            }

            return contributors;
        }

        public IEnumerable<AuthorWorkSnapshotDTO> GetWorksByAuthorId(int authorId, bool activeWorksOnly = true)
        {
            var authorWorks = new List<AuthorWorkSnapshotDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetWorksByAuthorIdQuery, connection);

            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = authorId;
            command.Parameters.Add("@ActiveWorksOnly", SqlDbType.Bit).Value = activeWorksOnly;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return authorWorks;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int workIdOrd = reader.GetOrdinal("work_id");
            int titleOrd = reader.GetOrdinal("title");
            int pubYearOrd = reader.GetOrdinal("publication_year");
            int contentTypeOrd = reader.GetOrdinal("content_type");
            int isWorkActiveOrd = reader.GetOrdinal("is_work_active");
            int authorIdOrd = reader.GetOrdinal("author_id");
            int roleOrd = reader.GetOrdinal("role");

            while (reader.Read())
            {
                authorWorks.Add(new AuthorWorkSnapshotDTO
                {
                    WorkId = reader.GetInt32(workIdOrd),
                    Title = reader.GetString(titleOrd),
                    PublicationYear = reader.IsDBNull(pubYearOrd) ? null : reader.GetInt32(pubYearOrd),
                    ContentType = reader.GetString(contentTypeOrd).ToWorkContentType(),
                    IsWorkActive = reader.GetBoolean(isWorkActiveOrd),
                    AuthorId = reader.GetInt32(authorIdOrd),
                    Role = reader.GetString(roleOrd)
                });
            }

            return authorWorks;
        }

        public IEnumerable<string> GetDistinctRolesLookup()
        {
            var roles = new List<string>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetDistinctRolesLookupQuery, connection);

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return roles;
            }

            int roleOrd = reader.GetOrdinal("role");

            while (reader.Read())
            {
                roles.Add(reader.GetString(roleOrd));
            }

            return roles;
        }
    }
}
