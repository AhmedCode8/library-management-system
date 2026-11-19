using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs.Cataloging;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class AuthorRepository : IAuthorRepository
    {
        private readonly string _connectionString;

        public AuthorRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Create, Update & Lifecycle Operations (Strict No-DELETE Policy)
        // =========================================================================

        public int InsertAuthor(AuthorDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertAuthorQuery, connection);

            command.Parameters.Add("@FullName", SqlDbType.NVarChar, 255).Value = dto.FullName;
            command.Parameters.Add("@Nationality", SqlDbType.NVarChar, 100).Value = (object?)dto.Nationality ?? DBNull.Value;
            command.Parameters.Add("@Bio", SqlDbType.NVarChar, -1).Value = (object?)dto.Bio ?? DBNull.Value;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = dto.IsActive;
            command.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = dto.CreatedAt;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public bool UpdateAuthor(AuthorDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateAuthorQuery, connection);

            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = dto.AuthorId;
            command.Parameters.Add("@FullName", SqlDbType.NVarChar, 255).Value = dto.FullName;
            command.Parameters.Add("@Nationality", SqlDbType.NVarChar, 100).Value = (object?)dto.Nationality ?? DBNull.Value;
            command.Parameters.Add("@Bio", SqlDbType.NVarChar, -1).Value = (object?)dto.Bio ?? DBNull.Value;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool SetAuthorActiveStatus(int authorId, bool isActive)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SetAuthorActiveStatusQuery, connection);

            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = authorId;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Defensive & OP-04 Eligibility Checks
        // =========================================================================

        public bool ExistsAndIsActive(int authorId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsAndIsActiveQuery, connection);

            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = authorId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsAuthorIdentityTaken(string fullName, string? nationality = null, int? excludeAuthorId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fullName, nameof(fullName));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsAuthorIdentityTakenQuery, connection);

            command.Parameters.Add("@FullName", SqlDbType.NVarChar, 255).Value = fullName;
            command.Parameters.Add("@Nationality", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(nationality) ? DBNull.Value : nationality;
            command.Parameters.Add("@ExcludeAuthorId", SqlDbType.Int).Value = excludeAuthorId.HasValue ? excludeAuthorId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Read & Catalog Search Operations
        // =========================================================================

        public AuthorDTO? GetById(int authorId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@AuthorId", SqlDbType.Int).Value = authorId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToAuthorDTO(reader);
            }

            return null;
        }

        public IEnumerable<AuthorDTO> SearchAuthors(string? searchTerm = null, string? nationality = null, bool? isActive = null)
        {
            var authors = new List<AuthorDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchAuthorsQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 255).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;
            command.Parameters.Add("@Nationality", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(nationality) ? DBNull.Value : nationality;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive.HasValue ? isActive.Value : DBNull.Value;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return authors;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int authorIdOrd = reader.GetOrdinal("author_id");
            int fullNameOrd = reader.GetOrdinal("full_name");
            int nationalityOrd = reader.GetOrdinal("nationality");
            int bioOrd = reader.GetOrdinal("bio");
            int isActiveOrd = reader.GetOrdinal("is_active");
            int createdAtOrd = reader.GetOrdinal("created_at");
            int updatedAtOrd = reader.GetOrdinal("updated_at");

            while (reader.Read())
            {
                authors.Add(MapReaderToAuthorDTO(
                    reader,
                    authorIdOrd,
                    fullNameOrd,
                    nationalityOrd,
                    bioOrd,
                    isActiveOrd,
                    createdAtOrd,
                    updatedAtOrd));
            }

            return authors;
        }

        // =========================================================================
        // 4. Mapping Helpers
        // =========================================================================

        private static AuthorDTO MapReaderToAuthorDTO(SqlDataReader reader)
        {
            return MapReaderToAuthorDTO(
                reader,
                reader.GetOrdinal("author_id"),
                reader.GetOrdinal("full_name"),
                reader.GetOrdinal("nationality"),
                reader.GetOrdinal("bio"),
                reader.GetOrdinal("is_active"),
                reader.GetOrdinal("created_at"),
                reader.GetOrdinal("updated_at"));
        }

        private static AuthorDTO MapReaderToAuthorDTO(
            SqlDataReader reader,
            int authorIdOrd,
            int fullNameOrd,
            int nationalityOrd,
            int bioOrd,
            int isActiveOrd,
            int createdAtOrd,
            int updatedAtOrd)
        {
            return new AuthorDTO
            {
                AuthorId = reader.GetInt32(authorIdOrd),
                FullName = reader.GetString(fullNameOrd),
                Nationality = reader.IsDBNull(nationalityOrd) ? null : reader.GetString(nationalityOrd),
                Bio = reader.IsDBNull(bioOrd) ? null : reader.GetString(bioOrd),
                IsActive = reader.GetBoolean(isActiveOrd),
                CreatedAt = reader.GetDateTime(createdAtOrd),
                UpdatedAt = reader.IsDBNull(updatedAtOrd) ? null : reader.GetDateTime(updatedAtOrd)
            };
        }
    }
}
