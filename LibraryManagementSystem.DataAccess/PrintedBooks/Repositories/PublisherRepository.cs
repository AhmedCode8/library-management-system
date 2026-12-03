using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class PublisherRepository : IPublisherRepository
    {
        private readonly string _connectionString;

        public PublisherRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Create, Update & Lifecycle Operations (Strict No-DELETE Policy)
        // =========================================================================

        public int InsertPublisher(PublisherDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertPublisherQuery, connection);

            AddPublisherMetadataParameters(command, dto);
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = dto.IsActive;
            command.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = dto.CreatedAt;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public bool UpdatePublisher(PublisherDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdatePublisherQuery, connection);

            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = dto.PublisherId;
            AddPublisherMetadataParameters(command, dto);

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool SetPublisherActiveStatus(int publisherId, bool isActive)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SetPublisherActiveStatusQuery, connection);

            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = publisherId;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Defensive & OP-07 Eligibility Guards
        // =========================================================================

        public bool ExistsAndIsActive(int publisherId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsAndIsActiveQuery, connection);

            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = publisherId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool ExistsById(int publisherId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsByIdQuery, connection);

            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = publisherId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsPublisherIdentityTaken(string publisherName, string? country = null, int? excludePublisherId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(publisherName, nameof(publisherName));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsPublisherIdentityTakenQuery, connection);

            command.Parameters.Add("@PublisherName", SqlDbType.NVarChar, 255).Value = publisherName;
            command.Parameters.Add("@Country", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(country) ? DBNull.Value : country;
            command.Parameters.Add("@ExcludePublisherId", SqlDbType.Int).Value = excludePublisherId.HasValue ? excludePublisherId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Direct Reads, Catalog Search & UI Lookups
        // =========================================================================

        public PublisherDTO? GetById(int publisherId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@PublisherId", SqlDbType.Int).Value = publisherId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToPublisherDTO(reader);
            }

            return null;
        }

        public IEnumerable<PublisherDTO> SearchPublishers(string? searchTerm = null, string? country = null, bool? isActive = null)
        {
            var publishers = new List<PublisherDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchPublishersQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 255).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;
            command.Parameters.Add("@Country", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(country) ? DBNull.Value : country;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive.HasValue ? isActive.Value : DBNull.Value;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return publishers;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int publisherIdOrd = reader.GetOrdinal("publisher_id");
            int publisherNameOrd = reader.GetOrdinal("publisher_name");
            int establishmentYearOrd = reader.GetOrdinal("establishment_year");
            int countryOrd = reader.GetOrdinal("country");
            int addressOrd = reader.GetOrdinal("address");
            int websiteOrd = reader.GetOrdinal("website");
            int contactEmailOrd = reader.GetOrdinal("contact_email");
            int isActiveOrd = reader.GetOrdinal("is_active");
            int createdAtOrd = reader.GetOrdinal("created_at");
            int updatedAtOrd = reader.GetOrdinal("updated_at");

            while (reader.Read())
            {
                publishers.Add(MapReaderToPublisherDTO(
                    reader,
                    publisherIdOrd,
                    publisherNameOrd,
                    establishmentYearOrd,
                    countryOrd,
                    addressOrd,
                    websiteOrd,
                    contactEmailOrd,
                    isActiveOrd,
                    createdAtOrd,
                    updatedAtOrd));
            }

            return publishers;
        }

        public IEnumerable<(int PublisherId, string PublisherName, string? Country)> GetActivePublishersLookup(string? searchTerm = null)
        {
            var lookup = new List<(int PublisherId, string PublisherName, string? Country)>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetActivePublishersLookupQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 255).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return lookup;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int publisherIdOrd = reader.GetOrdinal("publisher_id");
            int publisherNameOrd = reader.GetOrdinal("publisher_name");
            int countryOrd = reader.GetOrdinal("country");

            while (reader.Read())
            {
                lookup.Add((
                    reader.GetInt32(publisherIdOrd),
                    reader.GetString(publisherNameOrd),
                    reader.IsDBNull(countryOrd) ? null : reader.GetString(countryOrd)));
            }

            return lookup;
        }

        // =========================================================================
        // 4. Parameter & Mapping Helpers
        // =========================================================================

        private static void AddPublisherMetadataParameters(SqlCommand command, PublisherDTO dto)
        {
            command.Parameters.Add("@PublisherName", SqlDbType.NVarChar, 255).Value = dto.PublisherName;
            command.Parameters.Add("@EstablishmentYear", SqlDbType.Int).Value = dto.EstablishmentYear.HasValue ? dto.EstablishmentYear.Value : DBNull.Value;
            command.Parameters.Add("@Country", SqlDbType.NVarChar, 100).Value = (object?)dto.Country ?? DBNull.Value;
            command.Parameters.Add("@Address", SqlDbType.NVarChar, -1).Value = (object?)dto.Address ?? DBNull.Value;
            command.Parameters.Add("@Website", SqlDbType.NVarChar, 500).Value = (object?)dto.Website ?? DBNull.Value;
            command.Parameters.Add("@ContactEmail", SqlDbType.NVarChar, 255).Value = (object?)dto.ContactEmail ?? DBNull.Value;
        }

        private static PublisherDTO MapReaderToPublisherDTO(SqlDataReader reader)
        {
            return MapReaderToPublisherDTO(
                reader,
                reader.GetOrdinal("publisher_id"),
                reader.GetOrdinal("publisher_name"),
                reader.GetOrdinal("establishment_year"),
                reader.GetOrdinal("country"),
                reader.GetOrdinal("address"),
                reader.GetOrdinal("website"),
                reader.GetOrdinal("contact_email"),
                reader.GetOrdinal("is_active"),
                reader.GetOrdinal("created_at"),
                reader.GetOrdinal("updated_at"));
        }

        private static PublisherDTO MapReaderToPublisherDTO(
            SqlDataReader reader,
            int publisherIdOrd,
            int publisherNameOrd,
            int establishmentYearOrd,
            int countryOrd,
            int addressOrd,
            int websiteOrd,
            int contactEmailOrd,
            int isActiveOrd,
            int createdAtOrd,
            int updatedAtOrd)
        {
            return new PublisherDTO
            {
                PublisherId = reader.GetInt32(publisherIdOrd),
                PublisherName = reader.GetString(publisherNameOrd),
                EstablishmentYear = reader.IsDBNull(establishmentYearOrd) ? null : reader.GetInt32(establishmentYearOrd),
                Country = reader.IsDBNull(countryOrd) ? null : reader.GetString(countryOrd),
                Address = reader.IsDBNull(addressOrd) ? null : reader.GetString(addressOrd),
                Website = reader.IsDBNull(websiteOrd) ? null : reader.GetString(websiteOrd),
                ContactEmail = reader.IsDBNull(contactEmailOrd) ? null : reader.GetString(contactEmailOrd),
                IsActive = reader.GetBoolean(isActiveOrd),
                CreatedAt = reader.GetDateTime(createdAtOrd),
                UpdatedAt = reader.IsDBNull(updatedAtOrd) ? null : reader.GetDateTime(updatedAtOrd)
            };
        }
    }
}
