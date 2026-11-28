using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class JournalRepository : IJournalRepository
    {
        private readonly string _connectionString;

        public JournalRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Core Write & Lifecycle Operations
        // =========================================================================

        public int InsertJournal(JournalDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertJournalQuery, connection);

            AddJournalMetadataParameters(command, dto);

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public bool UpdateJournal(JournalDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateJournalQuery, connection);

            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = dto.JournalId;
            AddJournalMetadataParameters(command, dto);

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool DeleteJournal(int journalId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(DeleteJournalQuery, connection);

            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = journalId;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Defensive & Integrity Guards
        // =========================================================================

        public bool ExistsById(int journalId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsByIdQuery, connection);

            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = journalId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsIssnTaken(string issn, int? excludeJournalId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(issn, nameof(issn));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsIssnTakenQuery, connection);

            command.Parameters.Add("@Issn", SqlDbType.NVarChar, 50).Value = issn;
            command.Parameters.Add("@ExcludeJournalId", SqlDbType.Int).Value = excludeJournalId.HasValue ? excludeJournalId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsJournalNameTaken(string journalName, int? excludeJournalId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(journalName, nameof(journalName));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsJournalNameTakenQuery, connection);

            command.Parameters.Add("@JournalName", SqlDbType.NVarChar, 500).Value = journalName;
            command.Parameters.Add("@ExcludeJournalId", SqlDbType.Int).Value = excludeJournalId.HasValue ? excludeJournalId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool HasLinkedArticles(int journalId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasLinkedArticlesQuery, connection);

            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = journalId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Direct Reads & Catalog Lookups
        // =========================================================================

        public JournalDTO? GetById(int journalId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@JournalId", SqlDbType.Int).Value = journalId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToJournalDTO(reader);
            }

            return null;
        }

        public JournalDTO? GetByIssn(string issn)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(issn, nameof(issn));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIssnQuery, connection);

            command.Parameters.Add("@Issn", SqlDbType.NVarChar, 50).Value = issn;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToJournalDTO(reader);
            }

            return null;
        }

        public IEnumerable<JournalDTO> SearchJournals(string? searchTerm = null)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchJournalsQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadJournals(reader);
        }

        public IEnumerable<JournalDTO> GetAllJournals()
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetAllJournalsQuery, connection);

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadJournals(reader);
        }

        // =========================================================================
        // 4. Parameter & Mapping Helpers
        // =========================================================================

        private static void AddJournalMetadataParameters(SqlCommand command, JournalDTO dto)
        {
            command.Parameters.Add("@JournalName", SqlDbType.NVarChar, 500).Value = dto.JournalName;
            command.Parameters.Add("@Issn", SqlDbType.NVarChar, 50).Value = (object?)dto.Issn ?? DBNull.Value;
        }

        private static List<JournalDTO> ReadJournals(SqlDataReader reader)
        {
            var journals = new List<JournalDTO>();

            if (!reader.HasRows)
            {
                return journals;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int journalIdOrd = reader.GetOrdinal("journal_id");
            int journalNameOrd = reader.GetOrdinal("journal_name");
            int issnOrd = reader.GetOrdinal("issn");

            while (reader.Read())
            {
                journals.Add(MapReaderToJournalDTO(
                    reader,
                    journalIdOrd,
                    journalNameOrd,
                    issnOrd));
            }

            return journals;
        }

        private static JournalDTO MapReaderToJournalDTO(SqlDataReader reader)
        {
            return MapReaderToJournalDTO(
                reader,
                reader.GetOrdinal("journal_id"),
                reader.GetOrdinal("journal_name"),
                reader.GetOrdinal("issn"));
        }

        private static JournalDTO MapReaderToJournalDTO(
            SqlDataReader reader,
            int journalIdOrd,
            int journalNameOrd,
            int issnOrd)
        {
            return new JournalDTO
            {
                JournalId = reader.GetInt32(journalIdOrd),
                JournalName = reader.GetString(journalNameOrd),
                Issn = reader.IsDBNull(issnOrd) ? null : reader.GetString(issnOrd)
            };
        }
    }
}
