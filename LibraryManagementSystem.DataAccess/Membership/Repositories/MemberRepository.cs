using LibraryManagementSystem.DataAccess.Extensions;
using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class MemberRepository : IMemberRepository
    {
        private readonly string _connectionString;

        public MemberRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // ➕ الإنشاء (OP-01)

        public int InsertMember(MemberDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertMemberQuery, connection);

            command.Parameters.Add("@UniversityId", SqlDbType.NVarChar, 50).Value = dto.UniversityId;
            command.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = dto.FullName;
            command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = dto.Email;
            command.Parameters.Add("@PhoneNumber", SqlDbType.NVarChar, 30).Value = (object?)dto.PhoneNumber ?? DBNull.Value;
            command.Parameters.Add("@Address", SqlDbType.NVarChar, 500).Value = (object?)dto.Address ?? DBNull.Value;
            command.Parameters.Add("@Gender", SqlDbType.NVarChar, 10).Value = dto.Gender.HasValue ? dto.Gender.Value.ToSqlString() : DBNull.Value;
            command.Parameters.Add("@TypeId", SqlDbType.Int).Value = dto.TypeId;
            command.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = dto.Status.ToSqlString();
            command.Parameters.Add("@RegistrationDate", SqlDbType.DateTime2).Value = dto.RegistrationDate;
            command.Parameters.Add("@ExpiryDate", SqlDbType.DateTime2).Value = dto.ExpiryDate;
            command.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = dto.CreatedAt;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        // 📖 القراءة الأساسية والمتقدمة

        public MemberDTO? GetById(int memberId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToMemberDTO(reader);
            }

            return null;
        }

        public MemberDTO? GetByUniversityId(string universityId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(universityId, nameof(universityId));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByUniversityIdQuery, connection);

            command.Parameters.Add("@UniversityId", SqlDbType.NVarChar, 50).Value = universityId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToMemberDTO(reader);
            }

            return null;
        }

        public IEnumerable<MemberDTO> SearchMembers(string? searchTerm, string? statusFilter, int? typeIdFilter)
        {
            var members = new List<MemberDTO>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchMembersQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 150).Value = string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm;
            command.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(statusFilter) ? DBNull.Value : statusFilter;
            command.Parameters.Add("@TypeId", SqlDbType.Int).Value = typeIdFilter.HasValue ? typeIdFilter.Value : DBNull.Value;

            connection.Open();
            using var reader = command.ExecuteReader();

            if (!reader.HasRows)
            {
                return members;
            }

            // استخراج مواقع الأعمدة مرة واحدة خارج الحلقة لتحقيق أقصى أداء
            int memberIdOrd = reader.GetOrdinal("member_id");
            int universityIdOrd = reader.GetOrdinal("university_id");
            int fullNameOrd = reader.GetOrdinal("full_name");
            int emailOrd = reader.GetOrdinal("email");
            int phoneOrd = reader.GetOrdinal("phone_number");
            int addressOrd = reader.GetOrdinal("address");
            int genderOrd = reader.GetOrdinal("gender");
            int typeIdOrd = reader.GetOrdinal("type_id");
            int statusOrd = reader.GetOrdinal("status");
            int regDateOrd = reader.GetOrdinal("registration_date");
            int expDateOrd = reader.GetOrdinal("expiry_date");
            int createdAtOrd = reader.GetOrdinal("created_at");
            int updatedAtOrd = reader.GetOrdinal("updated_at");

            while (reader.Read())
            {
                members.Add(MapReaderToMemberDTO(
                    reader,
                    memberIdOrd,
                    universityIdOrd,
                    fullNameOrd,
                    emailOrd,
                    phoneOrd,
                    addressOrd,
                    genderOrd,
                    typeIdOrd,
                    statusOrd,
                    regDateOrd,
                    expDateOrd,
                    createdAtOrd,
                    updatedAtOrd));
            }

            return members;
        }

        // ✏️ التحديث الإداري

        public bool UpdateProfile(MemberDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateProfileQuery, connection);

            command.Parameters.Add("@MemberId", SqlDbType.Int).Value = dto.MemberId;
            command.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = dto.FullName;
            command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = dto.Email;
            command.Parameters.Add("@PhoneNumber", SqlDbType.NVarChar, 30).Value = (object?)dto.PhoneNumber ?? DBNull.Value;
            command.Parameters.Add("@Address", SqlDbType.NVarChar, 500).Value = (object?)dto.Address ?? DBNull.Value;
            command.Parameters.Add("@Gender", SqlDbType.NVarChar, 10).Value = dto.Gender.HasValue ? dto.Gender.Value.ToSqlString() : DBNull.Value;
            command.Parameters.Add("@TypeId", SqlDbType.Int).Value = dto.TypeId;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public bool RenewMembership(int memberId, DateTime newExpiryDate)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(RenewMembershipQuery, connection);

            command.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;
            command.Parameters.Add("@NewExpiryDate", SqlDbType.DateTime2).Value = newExpiryDate;
            command.Parameters.Add("@UpdatedAt", SqlDbType.DateTime2).Value = DateTime.Now;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // ⚡ عمليات OP-02 (الفحص الكسول)

        public bool MarkMemberAsExpired(int memberId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(MarkMemberAsExpiredQuery, connection);

            command.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // 🛡️ عمليات الحالة والتحقق الدفاعي

        public bool UpdateMemberStatus(int memberId, string newStatus)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(newStatus, nameof(newStatus));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdateMemberStatusQuery, connection);

            command.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;
            command.Parameters.Add("@NewStatus", SqlDbType.NVarChar, 20).Value = newStatus;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public string? IsUniversityIdOrEmailTaken(string universityId, string email, int? excludeId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(universityId, nameof(universityId));
            ArgumentException.ThrowIfNullOrWhiteSpace(email, nameof(email));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsUniversityIdOrEmailTakenQuery, connection);

            command.Parameters.Add("@UniversityId", SqlDbType.NVarChar, 50).Value = universityId;
            command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = email;
            command.Parameters.Add("@ExcludeId", SqlDbType.Int).Value = excludeId.HasValue ? excludeId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            bool isTaken = result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;

            return isTaken ? "UniversityIdOrEmail" : null;
        }

        // ⚡ عمليات OP-02: جلب العضو مع سياسته الائتمانية عبر المعرف
        public MemberCreditSnapshotDTO? GetMemberWithCreditPolicy(int memberId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetMemberWithCreditPolicyByIdQuery, connection);

            command.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToMemberCreditSnapshotDTO(reader);
            }

            return null;
        }

        // ⚡ عمليات OP-02: جلب العضو مع سياسته الائتمانية عبر الرقم الجامعي
        public MemberCreditSnapshotDTO? GetMemberWithCreditPolicyByUniversityId(string universityId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(universityId, nameof(universityId));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetMemberWithCreditPolicyByUniversityIdQuery, connection);

            command.Parameters.Add("@UniversityId", SqlDbType.NVarChar, 50).Value = universityId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToMemberCreditSnapshotDTO(reader);
            }

            return null;
        }

        // 🛠️ دوال مساعدة للتحويل (Mapping Helpers)

        private static MemberDTO MapReaderToMemberDTO(SqlDataReader reader)
        {
            return MapReaderToMemberDTO(
                reader,
                reader.GetOrdinal("member_id"),
                reader.GetOrdinal("university_id"),
                reader.GetOrdinal("full_name"),
                reader.GetOrdinal("email"),
                reader.GetOrdinal("phone_number"),
                reader.GetOrdinal("address"),
                reader.GetOrdinal("gender"),
                reader.GetOrdinal("type_id"),
                reader.GetOrdinal("status"),
                reader.GetOrdinal("registration_date"),
                reader.GetOrdinal("expiry_date"),
                reader.GetOrdinal("created_at"),
                reader.GetOrdinal("updated_at"));
        }

        private static MemberDTO MapReaderToMemberDTO(
            SqlDataReader reader, int memberIdOrd, int universityIdOrd,
            int fullNameOrd, int emailOrd, int phoneOrd, int addressOrd,
            int genderOrd, int typeIdOrd, int statusOrd, int regDateOrd,
            int expDateOrd, int createdAtOrd, int updatedAtOrd)

        {
            return new MemberDTO
            {
                MemberId = reader.GetInt32(memberIdOrd),
                UniversityId = reader.GetString(universityIdOrd),
                FullName = reader.GetString(fullNameOrd),
                Email = reader.GetString(emailOrd),
                PhoneNumber = reader.IsDBNull(phoneOrd) ? null : reader.GetString(phoneOrd),
                Address = reader.IsDBNull(addressOrd) ? null : reader.GetString(addressOrd),
                Gender = reader.IsDBNull(genderOrd) ? null : reader.GetString(genderOrd).ToMemberGender(),
                TypeId = reader.GetInt32(typeIdOrd),
                Status = reader.GetString(statusOrd).ToMembershipStatus(),
                RegistrationDate = reader.GetDateTime(regDateOrd),
                ExpiryDate = reader.GetDateTime(expDateOrd),
                CreatedAt = reader.GetDateTime(createdAtOrd),
                UpdatedAt = reader.IsDBNull(updatedAtOrd) ? null : reader.GetDateTime(updatedAtOrd)
            };



        }

        // 🛠️ دالة الـ Mapping الخاصة بالنسخة المركبة (Snapshot)
        private static MemberCreditSnapshotDTO MapReaderToMemberCreditSnapshotDTO(SqlDataReader reader)
        {
            return new MemberCreditSnapshotDTO
            {
                // بيانات العضو
                MemberId = reader.GetInt32(reader.GetOrdinal("member_id")),
                UniversityId = reader.GetString(reader.GetOrdinal("university_id")),
                FullName = reader.GetString(reader.GetOrdinal("full_name")),
                Email = reader.GetString(reader.GetOrdinal("email")),
                PhoneNumber = reader.IsDBNull(reader.GetOrdinal("phone_number")) ? null : reader.GetString(reader.GetOrdinal("phone_number")),
                Address = reader.IsDBNull(reader.GetOrdinal("address")) ? null : reader.GetString(reader.GetOrdinal("address")),
                Gender = reader.IsDBNull(reader.GetOrdinal("gender")) ? null : reader.GetString(reader.GetOrdinal("gender")).ToMemberGender(),
                TypeId = reader.GetInt32(reader.GetOrdinal("type_id")),
                Status = reader.GetString(reader.GetOrdinal("status")).ToMembershipStatus(),
                RegistrationDate = reader.GetDateTime(reader.GetOrdinal("registration_date")),
                ExpiryDate = reader.GetDateTime(reader.GetOrdinal("expiry_date")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                UpdatedAt = reader.IsDBNull(reader.GetOrdinal("updated_at")) ? null : reader.GetDateTime(reader.GetOrdinal("updated_at")),

                // بيانات السياسة الائتمانية (من الجدول المدمج)
                TypeName = reader.GetString(reader.GetOrdinal("type_name")),
                MaxBooksAllowed = reader.GetInt32(reader.GetOrdinal("max_books_allowed")),
                LoanDurationDays = reader.GetInt32(reader.GetOrdinal("loan_duration_days")),
                DailyFineAmount = reader.GetDecimal(reader.GetOrdinal("daily_fine_amount")),
                MaxRenewals = reader.GetInt32(reader.GetOrdinal("max_renewals"))
            };
        }
    }
}