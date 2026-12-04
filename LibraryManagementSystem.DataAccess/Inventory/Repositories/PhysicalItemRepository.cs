using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DataAccess.Extensions;
using LibraryManagementSystem.DTOs;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class PhysicalItemRepository : IPhysicalItemRepository
    {
        private readonly string _connectionString;

        public PhysicalItemRepository(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
            _connectionString = connectionString;
        }

        // =========================================================================
        // 1. Core Provisioning & Metadata Write Operations (OP-08 — Strict No-DELETE)
        // =========================================================================

        public int InsertPhysicalItem(PhysicalItemDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertPhysicalItemQuery, connection);

            command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 100).Value = dto.Barcode;
            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = dto.BookPrintId;
            command.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = dto.Status.ToSqlString();
            AddPhysicalItemMetadataParameters(command, dto);
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = dto.IsActive;
            command.Parameters.Add("@AddedDate", SqlDbType.DateTime2).Value = dto.AddedDate;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public bool UpdatePhysicalItemMetadata(PhysicalItemDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto, nameof(dto));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(UpdatePhysicalItemMetadataQuery, connection);

            command.Parameters.Add("@ItemId", SqlDbType.Int).Value = dto.ItemId;
            AddPhysicalItemMetadataParameters(command, dto);

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        // =========================================================================
        // 2. Defensive & Uniqueness Guards
        // =========================================================================

        public bool IsBarcodeTaken(string barcode, int? excludeItemId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(barcode, nameof(barcode));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(IsBarcodeTakenQuery, connection);

            command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 100).Value = barcode;
            command.Parameters.Add("@ExcludeItemId", SqlDbType.Int).Value = excludeItemId.HasValue ? excludeItemId.Value : DBNull.Value;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool ExistsById(int itemId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsByIdQuery, connection);

            command.Parameters.Add("@ItemId", SqlDbType.Int).Value = itemId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        public bool ExistsAndIsActive(int itemId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ExistsAndIsActiveQuery, connection);

            command.Parameters.Add("@ItemId", SqlDbType.Int).Value = itemId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }

        // =========================================================================
        // 3. Direct Reads, 4-Way Joined Snapshots & Inventory Search
        // =========================================================================

        public PhysicalItemDTO? GetById(int itemId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByIdQuery, connection);

            command.Parameters.Add("@ItemId", SqlDbType.Int).Value = itemId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToPhysicalItemDTO(reader);
            }

            return null;
        }

        public PhysicalItemDTO? GetByBarcode(string barcode)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(barcode, nameof(barcode));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByBarcodeQuery, connection);

            command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 100).Value = barcode;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToPhysicalItemDTO(reader);
            }

            return null;
        }

        public PhysicalItemDetailsSnapshotDTO? GetItemDetailsById(int itemId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetItemDetailsByIdQuery, connection);

            command.Parameters.Add("@ItemId", SqlDbType.Int).Value = itemId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToPhysicalItemDetailsSnapshotDTO(reader);
            }

            return null;
        }

        public PhysicalItemDetailsSnapshotDTO? GetItemDetailsByBarcode(string barcode)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(barcode, nameof(barcode));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetItemDetailsByBarcodeQuery, connection);

            command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 100).Value = barcode;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToPhysicalItemDetailsSnapshotDTO(reader);
            }

            return null;
        }

        public IEnumerable<PhysicalItemDTO> GetByBookPrintId(int bookPrintId, bool activeOnly = false)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByBookPrintIdQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = bookPrintId;
            command.Parameters.Add("@ActiveOnly", SqlDbType.Bit).Value = activeOnly;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadPhysicalItems(reader);
        }

        public IEnumerable<PhysicalItemDetailsSnapshotDTO> GetByWorkId(int workId, bool activeOnly = false)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetByWorkIdQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;
            command.Parameters.Add("@ActiveOnly", SqlDbType.Bit).Value = activeOnly;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadPhysicalItemDetailsSnapshots(reader);
        }

        public IEnumerable<PhysicalItemDetailsSnapshotDTO> SearchPhysicalItemsInventory(string? searchTerm = null, int? bookPrintId = null, int? workId = null, PhysicalItemStatus? status = null, bool? isActive = null)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(SearchPhysicalItemsInventoryQuery, connection);

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 500).Value =
                string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : searchTerm.Trim();
            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value =
                bookPrintId.HasValue ? bookPrintId.Value : DBNull.Value;
            command.Parameters.Add("@WorkId", SqlDbType.Int).Value =
                workId.HasValue ? workId.Value : DBNull.Value;
            command.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value =
                status.HasValue ? status.Value.ToSqlString() : DBNull.Value;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value =
                isActive.HasValue ? isActive.Value : DBNull.Value;

            connection.Open();
            using var reader = command.ExecuteReader();

            return ReadPhysicalItemDetailsSnapshots(reader);
        }

        // =========================================================================
        // 4. Inventory Counts & Availability Metrics (Ready for OP-08 UI & OP-13)
        // =========================================================================

        public int GetCountByBookPrintId(int bookPrintId, bool activeOnly = true)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetCountByBookPrintIdQuery, connection);

            command.Parameters.Add("@BookPrintId", SqlDbType.Int).Value = bookPrintId;
            command.Parameters.Add("@ActiveOnly", SqlDbType.Bit).Value = activeOnly;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        public int GetAvailableCountByWorkId(int workId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetAvailableCountByWorkIdQuery, connection);

            command.Parameters.Add("@WorkId", SqlDbType.Int).Value = workId;

            connection.Open();
            object? result = command.ExecuteScalar();

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        // =========================================================================
        // 5. Damaged Barcode Replacement & Surrogate Identity Context (OP-09)
        // =========================================================================

        public bool ReplaceBarcode(int itemId, string newBarcode)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(newBarcode, nameof(newBarcode));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(ReplaceBarcodeQuery, connection);

            command.Parameters.Add("@ItemId", SqlDbType.Int).Value = itemId;
            command.Parameters.Add("@NewBarcode", SqlDbType.NVarChar, 100).Value = newBarcode;

            connection.Open();
            int rowsAffected = command.ExecuteNonQuery();

            return rowsAffected > 0;
        }

        public PhysicalItemBarcodeContextDTO? GetBarcodeContextById(int itemId)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetBarcodeContextByIdQuery, connection);

            command.Parameters.Add("@ItemId", SqlDbType.Int).Value = itemId;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToBarcodeContextDTO(reader);
            }

            return null;
        }

        public PhysicalItemBarcodeContextDTO? GetBarcodeContextByBarcode(string barcode)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(barcode, nameof(barcode));

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(GetBarcodeContextByBarcodeQuery, connection);

            command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 100).Value = barcode;

            connection.Open();
            using var reader = command.ExecuteReader(CommandBehavior.SingleRow);

            if (reader.Read())
            {
                return MapReaderToBarcodeContextDTO(reader);
            }

            return null;
        }

        // =========================================================================
        // 6. Parameter & Mapping Helpers
        // =========================================================================

        private static void AddPhysicalItemMetadataParameters(SqlCommand command, PhysicalItemDTO dto)
        {
            command.Parameters.Add("@ShelfLocation", SqlDbType.NVarChar, 255).Value = (object?)dto.ShelfLocation ?? DBNull.Value;
            command.Parameters.Add("@ConditionNotes", SqlDbType.NVarChar, -1).Value = (object?)dto.ConditionNotes ?? DBNull.Value;

            var priceParam = command.Parameters.Add("@Price", SqlDbType.Decimal);
            priceParam.Precision = 10;
            priceParam.Scale = 2;
            priceParam.Value = dto.Price.HasValue ? dto.Price.Value : DBNull.Value;

            command.Parameters.Add("@Source", SqlDbType.NVarChar, 255).Value = (object?)dto.Source ?? DBNull.Value;
        }

        private static List<PhysicalItemDTO> ReadPhysicalItems(SqlDataReader reader)
        {
            var items = new List<PhysicalItemDTO>();

            if (!reader.HasRows)
            {
                return items;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int itemIdOrd = reader.GetOrdinal("item_id");
            int barcodeOrd = reader.GetOrdinal("barcode");
            int bookPrintIdOrd = reader.GetOrdinal("book_print_id");
            int statusOrd = reader.GetOrdinal("status");
            int shelfLocationOrd = reader.GetOrdinal("shelf_location");
            int conditionNotesOrd = reader.GetOrdinal("condition_notes");
            int priceOrd = reader.GetOrdinal("price");
            int sourceOrd = reader.GetOrdinal("source");
            int isActiveOrd = reader.GetOrdinal("is_active");
            int addedDateOrd = reader.GetOrdinal("added_date");
            int updatedAtOrd = reader.GetOrdinal("updated_at");

            while (reader.Read())
            {
                items.Add(MapReaderToPhysicalItemDTO(
                    reader,
                    itemIdOrd,
                    barcodeOrd,
                    bookPrintIdOrd,
                    statusOrd,
                    shelfLocationOrd,
                    conditionNotesOrd,
                    priceOrd,
                    sourceOrd,
                    isActiveOrd,
                    addedDateOrd,
                    updatedAtOrd));
            }

            return items;
        }

        private static List<PhysicalItemDetailsSnapshotDTO> ReadPhysicalItemDetailsSnapshots(SqlDataReader reader)
        {
            var snapshots = new List<PhysicalItemDetailsSnapshotDTO>();

            if (!reader.HasRows)
            {
                return snapshots;
            }

            // Cache column ordinals once outside the read loop for optimal performance
            int itemIdOrd = reader.GetOrdinal("item_id");
            int barcodeOrd = reader.GetOrdinal("barcode");
            int bookPrintIdOrd = reader.GetOrdinal("book_print_id");
            int statusOrd = reader.GetOrdinal("status");
            int shelfLocationOrd = reader.GetOrdinal("shelf_location");
            int conditionNotesOrd = reader.GetOrdinal("condition_notes");
            int priceOrd = reader.GetOrdinal("price");
            int sourceOrd = reader.GetOrdinal("source");
            int isActiveOrd = reader.GetOrdinal("is_active");
            int addedDateOrd = reader.GetOrdinal("added_date");
            int updatedAtOrd = reader.GetOrdinal("updated_at");
            int workIdOrd = reader.GetOrdinal("work_id");
            int editionNameOrd = reader.GetOrdinal("edition_name");
            int isbnOrd = reader.GetOrdinal("isbn");
            int coverTypeOrd = reader.GetOrdinal("cover_type");
            int workTitleOrd = reader.GetOrdinal("work_title");
            int deweyDecimalOrd = reader.GetOrdinal("dewey_decimal");
            int isWorkActiveOrd = reader.GetOrdinal("is_work_active");
            int publisherIdOrd = reader.GetOrdinal("publisher_id");
            int publisherNameOrd = reader.GetOrdinal("publisher_name");

            while (reader.Read())
            {
                snapshots.Add(MapReaderToPhysicalItemDetailsSnapshotDTO(
                    reader,
                    itemIdOrd,
                    barcodeOrd,
                    bookPrintIdOrd,
                    statusOrd,
                    shelfLocationOrd,
                    conditionNotesOrd,
                    priceOrd,
                    sourceOrd,
                    isActiveOrd,
                    addedDateOrd,
                    updatedAtOrd,
                    workIdOrd,
                    editionNameOrd,
                    isbnOrd,
                    coverTypeOrd,
                    workTitleOrd,
                    deweyDecimalOrd,
                    isWorkActiveOrd,
                    publisherIdOrd,
                    publisherNameOrd));
            }

            return snapshots;
        }

        private static PhysicalItemDTO MapReaderToPhysicalItemDTO(SqlDataReader reader)
        {
            return MapReaderToPhysicalItemDTO(
                reader,
                reader.GetOrdinal("item_id"),
                reader.GetOrdinal("barcode"),
                reader.GetOrdinal("book_print_id"),
                reader.GetOrdinal("status"),
                reader.GetOrdinal("shelf_location"),
                reader.GetOrdinal("condition_notes"),
                reader.GetOrdinal("price"),
                reader.GetOrdinal("source"),
                reader.GetOrdinal("is_active"),
                reader.GetOrdinal("added_date"),
                reader.GetOrdinal("updated_at"));
        }

        private static PhysicalItemDTO MapReaderToPhysicalItemDTO(
            SqlDataReader reader,
            int itemIdOrd,
            int barcodeOrd,
            int bookPrintIdOrd,
            int statusOrd,
            int shelfLocationOrd,
            int conditionNotesOrd,
            int priceOrd,
            int sourceOrd,
            int isActiveOrd,
            int addedDateOrd,
            int updatedAtOrd)
        {
            return new PhysicalItemDTO
            {


                ItemId = reader.GetInt32(itemIdOrd),
                Barcode = reader.GetString(barcodeOrd),
                BookPrintId = reader.GetInt32(bookPrintIdOrd),
                Status = reader.GetString(statusOrd).ToPhysicalItemStatus(),
                ShelfLocation = reader.IsDBNull(shelfLocationOrd) ? null : reader.GetString(shelfLocationOrd),
                ConditionNotes = reader.IsDBNull(conditionNotesOrd) ? null : reader.GetString(conditionNotesOrd),
                Price = reader.IsDBNull(priceOrd) ? null : reader.GetDecimal(priceOrd),
                Source = reader.IsDBNull(sourceOrd) ? null : reader.GetString(sourceOrd),
                IsActive = reader.GetBoolean(isActiveOrd),
                AddedDate = reader.GetDateTime(addedDateOrd),
                UpdatedAt = reader.IsDBNull(updatedAtOrd) ? null : reader.GetDateTime(updatedAtOrd)
            };
        }

        private static PhysicalItemDetailsSnapshotDTO MapReaderToPhysicalItemDetailsSnapshotDTO(SqlDataReader reader)
        {
            return MapReaderToPhysicalItemDetailsSnapshotDTO(
                reader,
                reader.GetOrdinal("item_id"),
                reader.GetOrdinal("barcode"),
                reader.GetOrdinal("book_print_id"),
                reader.GetOrdinal("status"),
                reader.GetOrdinal("shelf_location"),
                reader.GetOrdinal("condition_notes"),
                reader.GetOrdinal("price"),
                reader.GetOrdinal("source"),
                reader.GetOrdinal("is_active"),
                reader.GetOrdinal("added_date"),
                reader.GetOrdinal("updated_at"),
                reader.GetOrdinal("work_id"),
                reader.GetOrdinal("edition_name"),
                reader.GetOrdinal("isbn"),
                reader.GetOrdinal("cover_type"),
                reader.GetOrdinal("work_title"),
                reader.GetOrdinal("dewey_decimal"),
                reader.GetOrdinal("is_work_active"),
                reader.GetOrdinal("publisher_id"),
                reader.GetOrdinal("publisher_name"));
        }

        private static PhysicalItemDetailsSnapshotDTO MapReaderToPhysicalItemDetailsSnapshotDTO(
            SqlDataReader reader,
            int itemIdOrd,
            int barcodeOrd,
            int bookPrintIdOrd,
            int statusOrd,
            int shelfLocationOrd,
            int conditionNotesOrd,
            int priceOrd,
            int sourceOrd,
            int isActiveOrd,
            int addedDateOrd,
            int updatedAtOrd,
            int workIdOrd,
            int editionNameOrd,
            int isbnOrd,
            int coverTypeOrd,
            int workTitleOrd,
            int deweyDecimalOrd,
            int isWorkActiveOrd,
            int publisherIdOrd,
            int publisherNameOrd)
        {
            return new PhysicalItemDetailsSnapshotDTO
            {
                ItemId = reader.GetInt32(itemIdOrd),
                Barcode = reader.GetString(barcodeOrd),
                BookPrintId = reader.GetInt32(bookPrintIdOrd),
                Status = reader.GetString(statusOrd).ToPhysicalItemStatus(),
                ShelfLocation = reader.IsDBNull(shelfLocationOrd) ? null : reader.GetString(shelfLocationOrd),
                ConditionNotes = reader.IsDBNull(conditionNotesOrd) ? null : reader.GetString(conditionNotesOrd),
                Price = reader.IsDBNull(priceOrd) ? null : reader.GetDecimal(priceOrd),
                Source = reader.IsDBNull(sourceOrd) ? null : reader.GetString(sourceOrd),
                IsActive = reader.GetBoolean(isActiveOrd),
                AddedDate = reader.GetDateTime(addedDateOrd),
                UpdatedAt = reader.IsDBNull(updatedAtOrd) ? null : reader.GetDateTime(updatedAtOrd),
                WorkId = reader.GetInt32(workIdOrd),
                EditionName = reader.IsDBNull(editionNameOrd) ? null : reader.GetString(editionNameOrd),
                Isbn = reader.IsDBNull(isbnOrd) ? null : reader.GetString(isbnOrd),
                CoverType = reader.IsDBNull(coverTypeOrd) ? null : reader.GetString(coverTypeOrd),
                WorkTitle = reader.GetString(workTitleOrd),
                DeweyDecimal = reader.IsDBNull(deweyDecimalOrd) ? null : reader.GetString(deweyDecimalOrd),
                IsWorkActive = reader.GetBoolean(isWorkActiveOrd),
                PublisherId = reader.IsDBNull(publisherIdOrd) ? null : reader.GetInt32(publisherIdOrd),
                PublisherName = reader.IsDBNull(publisherNameOrd) ? null : reader.GetString(publisherNameOrd)
            };
        }

        private static PhysicalItemBarcodeContextDTO MapReaderToBarcodeContextDTO(SqlDataReader reader)
        {
            int itemIdOrd = reader.GetOrdinal("item_id");
            int barcodeOrd = reader.GetOrdinal("barcode");
            int bookPrintIdOrd = reader.GetOrdinal("book_print_id");
            int statusOrd = reader.GetOrdinal("status");
            int shelfLocationOrd = reader.GetOrdinal("shelf_location");
            int isActiveOrd = reader.GetOrdinal("is_active");
            int addedDateOrd = reader.GetOrdinal("added_date");
            int updatedAtOrd = reader.GetOrdinal("updated_at");
            int workIdOrd = reader.GetOrdinal("work_id");
            int workTitleOrd = reader.GetOrdinal("work_title");
            int editionNameOrd = reader.GetOrdinal("edition_name");
            int isbnOrd = reader.GetOrdinal("isbn");
            int publisherNameOrd = reader.GetOrdinal("publisher_name");
            int totalLoansCountOrd = reader.GetOrdinal("total_loans_count");
            int activeLoanIdOrd = reader.GetOrdinal("active_loan_id");
            int activeLoanMemberIdOrd = reader.GetOrdinal("active_loan_member_id");
            int activeLoanMemberNameOrd = reader.GetOrdinal("active_loan_member_name");
            int activeLoanDateOrd = reader.GetOrdinal("active_loan_date");
            int activeLoanDueDateOrd = reader.GetOrdinal("active_loan_due_date");
            int activeReservationIdOrd = reader.GetOrdinal("active_reservation_id");
            int activeReservationMemberIdOrd = reader.GetOrdinal("active_reservation_member_id");

            return new PhysicalItemBarcodeContextDTO
            {
                ItemId = reader.GetInt32(itemIdOrd),
                Barcode = reader.GetString(barcodeOrd),
                BookPrintId = reader.GetInt32(bookPrintIdOrd),
                Status = reader.GetString(statusOrd).ToPhysicalItemStatus(),
                ShelfLocation = reader.IsDBNull(shelfLocationOrd) ? null : reader.GetString(shelfLocationOrd),
                IsActive = reader.GetBoolean(isActiveOrd),
                AddedDate = reader.GetDateTime(addedDateOrd),
                UpdatedAt = reader.IsDBNull(updatedAtOrd) ? null : reader.GetDateTime(updatedAtOrd),
                WorkId = reader.GetInt32(workIdOrd),
                WorkTitle = reader.GetString(workTitleOrd),
                EditionName = reader.IsDBNull(editionNameOrd) ? null : reader.GetString(editionNameOrd),
                Isbn = reader.IsDBNull(isbnOrd) ? null : reader.GetString(isbnOrd),
                PublisherName = reader.IsDBNull(publisherNameOrd) ? null : reader.GetString(publisherNameOrd),
                TotalLoansCount = reader.GetInt32(totalLoansCountOrd),
                ActiveLoanId = reader.IsDBNull(activeLoanIdOrd) ? null : reader.GetInt32(activeLoanIdOrd),
                ActiveLoanMemberId = reader.IsDBNull(activeLoanMemberIdOrd) ? null : reader.GetInt32(activeLoanMemberIdOrd),
                ActiveLoanMemberName = reader.IsDBNull(activeLoanMemberNameOrd) ? null : reader.GetString(activeLoanMemberNameOrd),
                ActiveLoanDate = reader.IsDBNull(activeLoanDateOrd) ? null : reader.GetDateTime(activeLoanDateOrd),
                ActiveLoanDueDate = reader.IsDBNull(activeLoanDueDateOrd) ? null : reader.GetDateTime(activeLoanDueDateOrd),
                ActiveReservationId = reader.IsDBNull(activeReservationIdOrd) ? null : reader.GetInt32(activeReservationIdOrd),
                ActiveReservationMemberId = reader.IsDBNull(activeReservationMemberIdOrd) ? null : reader.GetInt32(activeReservationMemberIdOrd)
            };
        }
    }
}
