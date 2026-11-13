using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class MemberTypeRepository : IMemberTypeRepository
    {
        private readonly string _connectionString;

        public MemberTypeRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // 📖 القراءة (Read)

        public IEnumerable<MemberTypeDTO> GetAll()
        {
            var memberTypes = new List<MemberTypeDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetAllQuery, connection);

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return memberTypes;
            }

            // استخراج مواقع الأعمدة مرة واحدة خارج الحلقة لتحقيق أقصى أداء (Zero-lookup overhead inside loop)
            int typeIdOrdinal = reader.GetOrdinal("type_id");
            int typeNameOrdinal = reader.GetOrdinal("type_name");
            int maxBooksOrdinal = reader.GetOrdinal("max_books_allowed");
            int loanDurationOrdinal = reader.GetOrdinal("loan_duration_days");
            int dailyFineOrdinal = reader.GetOrdinal("daily_fine_amount");
            int maxRenewalsOrdinal = reader.GetOrdinal("max_renewals");

            while (reader.Read())
            {
                memberTypes.Add(MapReaderToMemberTypeDTO
                    (
                    reader,
                    typeIdOrdinal,
                    typeNameOrdinal,
                    maxBooksOrdinal,
                    loanDurationOrdinal,
                    dailyFineOrdinal,
                    maxRenewalsOrdinal
                    )
                    );
            }

            return memberTypes;
        }

        public MemberTypeDTO? GetById(int typeId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@TypeId", SqlDbType.Int).Value = typeId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToMemberTypeDTO(reader);
            }

            return null;
        }

        // ➕ الإنشاء (Create)

        public int Insert(MemberTypeDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertQuery, connection);

            command.Parameters.Add("@TypeName", SqlDbType.NVarChar, 100).Value = dto.TypeName;
            command.Parameters.Add("@MaxBooksAllowed", SqlDbType.Int).Value = dto.MaxBooksAllowed;
            command.Parameters.Add("@LoanDurationDays", SqlDbType.Int).Value = dto.LoanDurationDays;

            var fineParam = command.Parameters.Add("@DailyFineAmount", SqlDbType.Decimal);
            fineParam.Precision = 10;
            fineParam.Scale = 2;
            fineParam.Value = dto.DailyFineAmount;
            command.Parameters.Add("@MaxRenewals", SqlDbType.Int).Value = dto.MaxRenewals;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        // ✏️ التحديث (Update)

        public bool Update(MemberTypeDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateQuery, connection);

            command.Parameters.Add("@TypeId", SqlDbType.Int).Value = dto.TypeId;
            command.Parameters.Add("@TypeName", SqlDbType.NVarChar, 100).Value = dto.TypeName;
            command.Parameters.Add("@MaxBooksAllowed", SqlDbType.Int).Value = dto.MaxBooksAllowed;
            command.Parameters.Add("@LoanDurationDays", SqlDbType.Int).Value = dto.LoanDurationDays;

            var fineParam = command.Parameters.Add("@DailyFineAmount", SqlDbType.Decimal);
            fineParam.Precision = 10;
            fineParam.Scale = 2;
            fineParam.Value = dto.DailyFineAmount;

            command.Parameters.Add("@MaxRenewals", SqlDbType.Int).Value = dto.MaxRenewals;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // 🗑️ الحذف المحمي (Delete)

        public bool Delete(int typeId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(DeleteQuery, connection);

            command.Parameters.Add("@TypeId", SqlDbType.Int).Value = typeId;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // 🛡️ التحقق المخصص

        public bool ExistsById(int typeId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsByIdQuery, connection);

            command.Parameters.Add("@TypeId", SqlDbType.Int).Value = typeId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool IsNameTaken(string typeName, int? excludeId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(typeName, nameof(typeName));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsNameTakenQuery, connection);

            command.Parameters.Add("@TypeName", SqlDbType.NVarChar, 100).Value = typeName;
            command.Parameters.Add("@ExcludeId", SqlDbType.Int).Value = excludeId.HasValue ? excludeId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool HasLinkedMembers(int typeId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(HasLinkedMembersQuery, connection);

            command.Parameters.Add("@TypeId", SqlDbType.Int).Value = typeId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // 🛠️ دوال مساعدة للتحويل (Mapping Helpers)

        private static MemberTypeDTO MapReaderToMemberTypeDTO(SqlDataReader reader)
        {
            return MapReaderToMemberTypeDTO
                (
                reader,
                reader.GetOrdinal("type_id"),
                reader.GetOrdinal("type_name"),
                reader.GetOrdinal("max_books_allowed"),
                reader.GetOrdinal("loan_duration_days"),
                reader.GetOrdinal("daily_fine_amount"),
                reader.GetOrdinal("max_renewals")
                );
        }

        private static MemberTypeDTO MapReaderToMemberTypeDTO
            (
            SqlDataReader reader,
            int typeIdOrdinal,
            int typeNameOrdinal,
            int maxBooksOrdinal,
            int loanDurationOrdinal,
            int dailyFineOrdinal,
            int maxRenewalsOrdinal
            )
        {
            return new MemberTypeDTO
            {
                TypeId = reader.GetInt32(typeIdOrdinal),
                TypeName = reader.GetString(typeNameOrdinal),
                MaxBooksAllowed = reader.GetInt32(maxBooksOrdinal),
                LoanDurationDays = reader.GetInt32(loanDurationOrdinal),
                DailyFineAmount = reader.GetDecimal(dailyFineOrdinal),
                MaxRenewals = reader.GetInt32(maxRenewalsOrdinal)
            };
        }
    }
}
