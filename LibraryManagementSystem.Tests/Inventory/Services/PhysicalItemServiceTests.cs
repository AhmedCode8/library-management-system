using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using Moq;

namespace LibraryManagementSystem.Tests.Services
{
    public class PhysicalItemServiceTests
    {
        private readonly Mock<IWorkRepository> _workRepoMock;
        private readonly Mock<IBookPrintRepository> _bookPrintRepoMock;
        private readonly Mock<IPhysicalItemRepository> _physicalItemRepoMock;
        private readonly PhysicalItemService _sut;

        public PhysicalItemServiceTests()
        {
            _workRepoMock = new Mock<IWorkRepository>();
            _bookPrintRepoMock = new Mock<IBookPrintRepository>();
            _physicalItemRepoMock = new Mock<IPhysicalItemRepository>();

            _sut = new PhysicalItemService(
                _workRepoMock.Object,
                _bookPrintRepoMock.Object,
                _physicalItemRepoMock.Object);
        }

        private static PhysicalItemDTO CreateValidPhysicalItemDto(
            int itemId = 0,
            int bookPrintId = 20,
            string barcode = "BC-2026-0001",
            string? source = "Purchase",
            decimal? price = 35.50m,
            string? shelfLocation = "Hall A - Shelf 3",
            string? conditionNotes = "New copy",
            PhysicalItemStatus status = PhysicalItemStatus.Available,
            bool isActive = true)
        {
            return new PhysicalItemDTO
            {
                ItemId = itemId,
                BookPrintId = bookPrintId,
                Barcode = barcode,
                Source = source,
                Price = price,
                ShelfLocation = shelfLocation,
                ConditionNotes = conditionNotes,
                Status = status,
                IsActive = isActive
            };
        }

        private static PhysicalItemDetailsSnapshotDTO CreateSampleSnapshot(
            int itemId = 100,
            string barcode = "BC-2026-0001",
            int bookPrintId = 20,
            int workId = 10)
        {
            return new PhysicalItemDetailsSnapshotDTO
            {
                ItemId = itemId,
                Barcode = barcode,
                BookPrintId = bookPrintId,
                Status = PhysicalItemStatus.Available,
                ShelfLocation = "Hall A - Shelf 3",
                Price = 35.50m,
                Source = "Purchase",
                IsActive = true,
                AddedDate = DateTime.Now,
                WorkId = workId,
                EditionName = "1st Edition",
                Isbn = "978-0-13-235088-4",
                CoverType = "Hardcover",
                WorkTitle = "Clean Code",
                IsWorkActive = true,
                PublisherId = 5,
                PublisherName = "Prentice Hall"
            };
        }

        // =========================================================================
        // Constructor Tests
        // =========================================================================

        [Fact]
        public void Constructor_WhenAnyRepositoryIsNull_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new PhysicalItemService(null!, _bookPrintRepoMock.Object, _physicalItemRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() =>
                new PhysicalItemService(_workRepoMock.Object, null!, _physicalItemRepoMock.Object));
            Assert.Throws<ArgumentNullException>(() =>
                new PhysicalItemService(_workRepoMock.Object, _bookPrintRepoMock.Object, null!));
        }

        // =========================================================================
        // OP-08: ProvisionPhysicalItem Tests (7-Station Pipeline)
        // =========================================================================

        [Fact]
        public void ProvisionPhysicalItem_WhenDtoIsNull_ShouldFailWithoutDbCalls()
        {
            Result<int> result = _sut.ProvisionPhysicalItem(null!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.GetProvisioningSnapshot(It.IsAny<int>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.InsertPhysicalItem(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Theory]
        [InlineData(0, "BC-101", "Purchase", 25.00, "ERR_INVALID_BOOK_PRINT_ID")]
        [InlineData(-5, "BC-101", "Purchase", 25.00, "ERR_INVALID_BOOK_PRINT_ID")]
        [InlineData(20, "   ", "Purchase", 25.00, "ERR_INVALID_BARCODE")]
        [InlineData(20, "BC 101", "Purchase", 25.00, "ERR_INVALID_BARCODE")]
        [InlineData(20, "BC-101", "   ", 25.00, "ERR_INVALID_SOURCE")]
        [InlineData(20, "BC-101", "Purchase", -0.01, "ERR_INVALID_PRICE")]
        [InlineData(20, "BC-101", "Purchase", 10.123, "ERR_INVALID_PRICE")]
        public void ProvisionPhysicalItem_WhenInMemoryValidationFails_ShouldRejectWithoutDbCalls(
            int bookPrintId,
            string barcode,
            string source,
            decimal price,
            string expectedErrorCode)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(
                bookPrintId: bookPrintId,
                barcode: barcode,
                source: source,
                price: price);

            Result<int> result = _sut.ProvisionPhysicalItem(dto);

            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.GetProvisioningSnapshot(It.IsAny<int>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.InsertPhysicalItem(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void ProvisionPhysicalItem_WhenBookPrintNotFound_ShouldFailWithoutCheckingBarcodeOrInserting()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(bookPrintId: 999);
            _bookPrintRepoMock
                .Setup(r => r.GetProvisioningSnapshot(999))
                .Returns(((int, bool)?)null);

            Result<int> result = _sut.ProvisionPhysicalItem(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_NOT_FOUND", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.InsertPhysicalItem(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void ProvisionPhysicalItem_WhenParentWorkIsInactive_ShouldFailWithoutCheckingBarcodeOrInserting()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(bookPrintId: 20);
            _bookPrintRepoMock
                .Setup(r => r.GetProvisioningSnapshot(20))
                .Returns((10, false));

            Result<int> result = _sut.ProvisionPhysicalItem(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.InsertPhysicalItem(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void ProvisionPhysicalItem_WhenBarcodeAlreadyExistsAfterNormalization_ShouldFailWithDuplicateBarcode()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(bookPrintId: 20, barcode: "  bc-2026-0001  ");
            _bookPrintRepoMock
                .Setup(r => r.GetProvisioningSnapshot(20))
                .Returns((10, true));
            _physicalItemRepoMock
                .Setup(r => r.IsBarcodeTaken("BC-2026-0001", null))
                .Returns(true);

            Result<int> result = _sut.ProvisionPhysicalItem(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_BARCODE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken("BC-2026-0001", null), Times.Once);
            _physicalItemRepoMock.Verify(r => r.InsertPhysicalItem(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void ProvisionPhysicalItem_WhenClientSpoofsStatusActiveAndAuditFields_ShouldEnforceSovereignDefaults()
        {
            DateTime beforeCall = DateTime.Now;
            var dto = CreateValidPhysicalItemDto(
                bookPrintId: 20,
                barcode: "  bc-2026-0009  ",
                source: "  Direct   Purchase  ",
                price: 0.00m,
                shelfLocation: "  Floor 1   Rack 2  ",
                conditionNotes: "  Clean copy  ",
                status: PhysicalItemStatus.Borrowed,
                isActive: false);
            dto.AddedDate = new DateTime(2000, 1, 1);
            dto.UpdatedAt = DateTime.Now;

            _bookPrintRepoMock
                .Setup(r => r.GetProvisioningSnapshot(20))
                .Returns((10, true));
            _physicalItemRepoMock
                .Setup(r => r.IsBarcodeTaken("BC-2026-0009", null))
                .Returns(false);

            PhysicalItemDTO? capturedDto = null;
            _physicalItemRepoMock
                .Setup(r => r.InsertPhysicalItem(It.IsAny<PhysicalItemDTO>()))
                .Callback<PhysicalItemDTO>(d => capturedDto = d)
                .Returns(501);

            Result<int> result = _sut.ProvisionPhysicalItem(dto);
            DateTime afterCall = DateTime.Now;

            Assert.True(result.IsSuccess);
            Assert.Equal(501, result.Value);
            Assert.NotNull(capturedDto);
            Assert.Equal("BC-2026-0009", capturedDto!.Barcode);
            Assert.Equal("Direct Purchase", capturedDto.Source);
            Assert.Equal("Floor 1 Rack 2", capturedDto.ShelfLocation);
            Assert.Equal("Clean copy", capturedDto.ConditionNotes);
            Assert.Equal(0.00m, capturedDto.Price);
            Assert.Equal(PhysicalItemStatus.Available, capturedDto.Status);
            Assert.True(capturedDto.IsActive);
            Assert.Null(capturedDto.UpdatedAt);
            Assert.InRange(capturedDto.AddedDate, beforeCall, afterCall);
        }

        [Fact]
        public void ProvisionPhysicalItem_WhenDbInsertReturnsZero_ShouldFailWithDbInsertError()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(bookPrintId: 20, price: null);
            _bookPrintRepoMock.Setup(r => r.GetProvisioningSnapshot(20)).Returns((10, true));
            _physicalItemRepoMock.Setup(r => r.IsBarcodeTaken("BC-2026-0001", null)).Returns(false);
            _physicalItemRepoMock.Setup(r => r.InsertPhysicalItem(It.IsAny<PhysicalItemDTO>())).Returns(0);

            Result<int> result = _sut.ProvisionPhysicalItem(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_INSERT", result.ErrorCode);
        }

        // =========================================================================
        // UpdatePhysicalItemMetadata Tests (6-Station Defensive Pipeline)
        // =========================================================================

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenDtoIsNull_ShouldFailWithoutDbCalls()
        {
            Result result = _sut.UpdatePhysicalItemMetadata(null!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_NULL_DTO", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void UpdatePhysicalItemMetadata_WhenItemIdIsInvalid_ShouldFailWithoutDbCalls(int invalidItemId)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: invalidItemId);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ITEM_ID", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Theory]
        [InlineData("   ", 10.00, "ERR_INVALID_SOURCE")]
        [InlineData("Purchase", -5.00, "ERR_INVALID_PRICE")]
        [InlineData("Purchase", 10.129, "ERR_INVALID_PRICE")]
        public void UpdatePhysicalItemMetadata_WhenInMemoryValidationFails_ShouldRejectWithoutDbCalls(
            string source,
            decimal price,
            string expectedErrorCode)
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: 100, source: source, price: price);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenItemNotFound_ShouldFailWithNotFound()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: 100);
            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns((PhysicalItemDTO?)null);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_NOT_FOUND", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.UpdatePhysicalItemMetadata(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenItemIsInactive_ShouldFailWithInactiveCode()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: 100);
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 100, isActive: false);
            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns(existing);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_INACTIVE", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.GetProvisioningSnapshot(It.IsAny<int>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.UpdatePhysicalItemMetadata(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenAttemptingToReassignBookPrintId_ShouldRejectWithImmutabilityError()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 99);
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 20);
            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns(existing);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_REASSIGNMENT_NOT_ALLOWED", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.GetProvisioningSnapshot(It.IsAny<int>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.UpdatePhysicalItemMetadata(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenAttemptingToChangeBarcode_ShouldRejectAndDirectToOp09()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 20, barcode: "BC-9999");
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 20, barcode: "BC-2026-0001");
            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns(existing);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BARCODE_CHANGE_USE_OP09", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.GetProvisioningSnapshot(It.IsAny<int>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.UpdatePhysicalItemMetadata(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenParentWorkIsInactive_ShouldFailWithWorkInactive()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 0, barcode: string.Empty);
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 20, barcode: "BC-2026-0001");
            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns(existing);
            _bookPrintRepoMock.Setup(r => r.GetProvisioningSnapshot(20)).Returns((10, false));

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_INACTIVE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.UpdatePhysicalItemMetadata(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenParentBookPrintSnapshotMissing_ShouldFailWithBookPrintNotFound()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 0, barcode: string.Empty);
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 20, barcode: "BC-2026-0001");
            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns(existing);
            _bookPrintRepoMock.Setup(r => r.GetProvisioningSnapshot(20)).Returns(((int, bool)?)null);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_NOT_FOUND", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.UpdatePhysicalItemMetadata(It.IsAny<PhysicalItemDTO>()), Times.Never);
        }

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenValidWithSameBarcodeDifferentCaseOrOmitted_ShouldSucceed()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(
                itemId: 100,
                bookPrintId: 0,
                barcode: "  bc-2026-0001  ",
                source: "  Grant  ",
                price: 0.00m,
                shelfLocation: "  Wing C   Shelf 1  ");
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 20, barcode: "BC-2026-0001");

            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns(existing);
            _bookPrintRepoMock.Setup(r => r.GetProvisioningSnapshot(20)).Returns((10, true));
            _physicalItemRepoMock.Setup(r => r.UpdatePhysicalItemMetadata(dto)).Returns(true);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsSuccess);
            Assert.Equal("Grant", dto.Source);
            Assert.Equal("Wing C Shelf 1", dto.ShelfLocation);
            _physicalItemRepoMock.Verify(r => r.UpdatePhysicalItemMetadata(dto), Times.Once);
        }

        [Fact]
        public void UpdatePhysicalItemMetadata_WhenDbUpdateReturnsFalse_ShouldFailWithDbUpdateError()
        {
            PhysicalItemDTO dto = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 20, barcode: "BC-2026-0001");
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 100, bookPrintId: 20, barcode: "BC-2026-0001");

            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns(existing);
            _bookPrintRepoMock.Setup(r => r.GetProvisioningSnapshot(20)).Returns((10, true));
            _physicalItemRepoMock.Setup(r => r.UpdatePhysicalItemMetadata(dto)).Returns(false);

            Result result = _sut.UpdatePhysicalItemMetadata(dto);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        // =========================================================================
        // Direct Reads, Barcode Lookups, Snapshots & Inventory Search Tests
        // =========================================================================

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GetItemById_WhenIdIsInvalid_ShouldFailWithoutDbCall(int invalidId)
        {
            Result<PhysicalItemDTO> result = _sut.GetItemById(invalidId);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ITEM_ID", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetItemById_WhenFound_ShouldReturnItem()
        {
            PhysicalItemDTO expected = CreateValidPhysicalItemDto(itemId: 100);
            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns(expected);

            Result<PhysicalItemDTO> result = _sut.GetItemById(100);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Fact]
        public void GetItemById_WhenNotFound_ShouldFailWithNotFound()
        {
            _physicalItemRepoMock.Setup(r => r.GetById(100)).Returns((PhysicalItemDTO?)null);

            Result<PhysicalItemDTO> result = _sut.GetItemById(100);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_NOT_FOUND", result.ErrorCode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("BC 101")]
        public void GetItemByBarcode_WhenBarcodeIsInvalid_ShouldFailWithoutDbCall(string? invalidBarcode)
        {
            Result<PhysicalItemDTO> result = _sut.GetItemByBarcode(invalidBarcode!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BARCODE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetByBarcode(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void GetItemByBarcode_WhenFound_ShouldNormalizeBarcodeAndReturnItem()
        {
            PhysicalItemDTO expected = CreateValidPhysicalItemDto(itemId: 100, barcode: "BC-2026-0001");
            _physicalItemRepoMock.Setup(r => r.GetByBarcode("BC-2026-0001")).Returns(expected);

            Result<PhysicalItemDTO> result = _sut.GetItemByBarcode("  bc-2026-0001  ");

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            _physicalItemRepoMock.Verify(r => r.GetByBarcode("BC-2026-0001"), Times.Once);
        }

        [Fact]
        public void GetItemByBarcode_WhenNotFound_ShouldFailWithNotFound()
        {
            _physicalItemRepoMock.Setup(r => r.GetByBarcode("BC-404")).Returns((PhysicalItemDTO?)null);

            Result<PhysicalItemDTO> result = _sut.GetItemByBarcode("bc-404");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_NOT_FOUND", result.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void GetItemDetailsById_WhenIdIsInvalid_ShouldFailWithoutDbCall(int invalidId)
        {
            Result<PhysicalItemDetailsSnapshotDTO> result = _sut.GetItemDetailsById(invalidId);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ITEM_ID", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetItemDetailsById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetItemDetailsById_WhenFound_ShouldReturnSnapshot()
        {
            PhysicalItemDetailsSnapshotDTO expected = CreateSampleSnapshot(itemId: 100);
            _physicalItemRepoMock.Setup(r => r.GetItemDetailsById(100)).Returns(expected);

            Result<PhysicalItemDetailsSnapshotDTO> result = _sut.GetItemDetailsById(100);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
        }

        [Fact]
        public void GetItemDetailsById_WhenNotFound_ShouldFailWithNotFound()
        {
            _physicalItemRepoMock.Setup(r => r.GetItemDetailsById(100)).Returns((PhysicalItemDetailsSnapshotDTO?)null);

            Result<PhysicalItemDetailsSnapshotDTO> result = _sut.GetItemDetailsById(100);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_NOT_FOUND", result.ErrorCode);
        }

        [Theory]
        [InlineData("   ")]
        [InlineData("BC 2026")]
        public void GetItemDetailsByBarcode_WhenBarcodeIsInvalid_ShouldFailWithoutDbCall(string invalidBarcode)
        {
            Result<PhysicalItemDetailsSnapshotDTO> result = _sut.GetItemDetailsByBarcode(invalidBarcode);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BARCODE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetItemDetailsByBarcode(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void GetItemDetailsByBarcode_WhenFound_ShouldNormalizeAndReturnSnapshot()
        {
            PhysicalItemDetailsSnapshotDTO expected = CreateSampleSnapshot(barcode: "BC-2026-0001");
            _physicalItemRepoMock.Setup(r => r.GetItemDetailsByBarcode("BC-2026-0001")).Returns(expected);

            Result<PhysicalItemDetailsSnapshotDTO> result = _sut.GetItemDetailsByBarcode("  bc-2026-0001 ");

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            _physicalItemRepoMock.Verify(r => r.GetItemDetailsByBarcode("BC-2026-0001"), Times.Once);
        }

        [Fact]
        public void GetItemsByBookPrintId_WhenIdIsInvalid_ShouldFailWithoutDbCall()
        {
            Result<IEnumerable<PhysicalItemDTO>> result = _sut.GetItemsByBookPrintId(0);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BOOK_PRINT_ID", result.ErrorCode);
            _bookPrintRepoMock.Verify(r => r.ExistsById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetItemsByBookPrintId_WhenBookPrintNotFound_ShouldFailWithNotFound()
        {
            _bookPrintRepoMock.Setup(r => r.ExistsById(20)).Returns(false);

            Result<IEnumerable<PhysicalItemDTO>> result = _sut.GetItemsByBookPrintId(20, activeOnly: true);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_NOT_FOUND", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetByBookPrintId(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void GetItemsByBookPrintId_WhenBookPrintExists_ShouldForwardActiveOnlyAndReturnItems(bool activeOnly)
        {
            var expected = new List<PhysicalItemDTO> { CreateValidPhysicalItemDto(itemId: 1) };
            _bookPrintRepoMock.Setup(r => r.ExistsById(20)).Returns(true);
            _physicalItemRepoMock.Setup(r => r.GetByBookPrintId(20, activeOnly)).Returns(expected);

            Result<IEnumerable<PhysicalItemDTO>> result = _sut.GetItemsByBookPrintId(20, activeOnly);

            Assert.True(result.IsSuccess);
            Assert.Single(result.Value!);
            _physicalItemRepoMock.Verify(r => r.GetByBookPrintId(20, activeOnly), Times.Once);
        }

        [Fact]
        public void GetItemsByWorkId_WhenWorkIdIsInvalid_ShouldFailWithoutDbCall()
        {
            Result<IEnumerable<PhysicalItemDetailsSnapshotDTO>> result = _sut.GetItemsByWorkId(-1);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", result.ErrorCode);
            _workRepoMock.Verify(r => r.GetWorkRoutingSnapshot(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetItemsByWorkId_WhenWorkNotFound_ShouldFailWithWorkNotFound()
        {
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns(((WorkContentType, bool)?)null);

            Result<IEnumerable<PhysicalItemDetailsSnapshotDTO>> result = _sut.GetItemsByWorkId(10);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetByWorkId(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void GetItemsByWorkId_WhenWorkExists_ShouldForwardActiveOnlyAndReturnSnapshots(bool activeOnly)
        {
            var expected = new List<PhysicalItemDetailsSnapshotDTO> { CreateSampleSnapshot(workId: 10) };
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _physicalItemRepoMock.Setup(r => r.GetByWorkId(10, activeOnly)).Returns(expected);

            Result<IEnumerable<PhysicalItemDetailsSnapshotDTO>> result = _sut.GetItemsByWorkId(10, activeOnly);

            Assert.True(result.IsSuccess);
            Assert.Single(result.Value!);
            _physicalItemRepoMock.Verify(r => r.GetByWorkId(10, activeOnly), Times.Once);
        }

        [Fact]
        public void SearchPhysicalItemsInventory_WhenInvalidBookPrintIdWorkIdOrStatus_ShouldReturnEmptyWithoutDbCalls()
        {
            Assert.Empty(_sut.SearchPhysicalItemsInventory(bookPrintId: 0));
            Assert.Empty(_sut.SearchPhysicalItemsInventory(workId: -2));
            Assert.Empty(_sut.SearchPhysicalItemsInventory(status: (PhysicalItemStatus)999));

            _physicalItemRepoMock.Verify(
                r => r.SearchPhysicalItemsInventory(
                    It.IsAny<string?>(),
                    It.IsAny<int?>(),
                    It.IsAny<int?>(),
                    It.IsAny<PhysicalItemStatus?>(),
                    It.IsAny<bool?>()),
                Times.Never);
        }

        [Fact]
        public void SearchPhysicalItemsInventory_WhenValidFiltersProvided_ShouldSanitizeTermAndDelegateToRepo()
        {
            var expected = new List<PhysicalItemDetailsSnapshotDTO> { CreateSampleSnapshot() };
            _physicalItemRepoMock
                .Setup(r => r.SearchPhysicalItemsInventory("Clean", 20, 10, PhysicalItemStatus.Available, true))
                .Returns(expected);

            IEnumerable<PhysicalItemDetailsSnapshotDTO> results = _sut.SearchPhysicalItemsInventory(
                searchTerm: "  Clean  ",
                bookPrintId: 20,
                workId: 10,
                status: PhysicalItemStatus.Available,
                isActive: true);

            Assert.Single(results);
            _physicalItemRepoMock.Verify(
                r => r.SearchPhysicalItemsInventory("Clean", 20, 10, PhysicalItemStatus.Available, true),
                Times.Once);
        }

        // =========================================================================
        // Inventory Counts & Availability Metrics Tests (OP-08 UI & OP-13)
        // =========================================================================

        [Fact]
        public void GetItemCountByBookPrintId_WhenInvalidOrNotFound_ShouldFail()
        {
            Result<int> invalidResult = _sut.GetItemCountByBookPrintId(0);
            Assert.True(invalidResult.IsFailure);
            Assert.Equal("ERR_INVALID_BOOK_PRINT_ID", invalidResult.ErrorCode);

            _bookPrintRepoMock.Setup(r => r.ExistsById(20)).Returns(false);
            Result<int> missingResult = _sut.GetItemCountByBookPrintId(20);
            Assert.True(missingResult.IsFailure);
            Assert.Equal("ERR_BOOK_PRINT_NOT_FOUND", missingResult.ErrorCode);
        }

        [Theory]
        [InlineData(true, 4)]
        [InlineData(false, 6)]
        public void GetItemCountByBookPrintId_WhenBookPrintExists_ShouldReturnCount(bool activeOnly, int expectedCount)
        {
            _bookPrintRepoMock.Setup(r => r.ExistsById(20)).Returns(true);
            _physicalItemRepoMock.Setup(r => r.GetCountByBookPrintId(20, activeOnly)).Returns(expectedCount);

            Result<int> result = _sut.GetItemCountByBookPrintId(20, activeOnly);

            Assert.True(result.IsSuccess);
            Assert.Equal(expectedCount, result.Value);
        }

        [Fact]
        public void GetAvailableCopyCountByWorkId_WhenInvalidOrNotFound_ShouldFail()
        {
            Result<int> invalidResult = _sut.GetAvailableCopyCountByWorkId(0);
            Assert.True(invalidResult.IsFailure);
            Assert.Equal("ERR_INVALID_WORK_ID", invalidResult.ErrorCode);

            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns(((WorkContentType, bool)?)null);
            Result<int> missingResult = _sut.GetAvailableCopyCountByWorkId(10);
            Assert.True(missingResult.IsFailure);
            Assert.Equal("ERR_WORK_NOT_FOUND", missingResult.ErrorCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void GetAvailableCopyCountByWorkId_WhenWorkExists_ShouldReturnAvailableCount(int availableCount)
        {
            _workRepoMock.Setup(r => r.GetWorkRoutingSnapshot(10)).Returns((WorkContentType.BookPrint, true));
            _physicalItemRepoMock.Setup(r => r.GetAvailableCountByWorkId(10)).Returns(availableCount);

            Result<int> result = _sut.GetAvailableCopyCountByWorkId(10);

            Assert.True(result.IsSuccess);
            Assert.Equal(availableCount, result.Value);
        }

        // =========================================================================
        // OP-09: Damaged Barcode Replacement & Surrogate Identity Context Tests
        // =========================================================================

        private static PhysicalItemBarcodeContextDTO CreateSampleBarcodeContext(
            int itemId = 42,
            string barcode = "BC-NEW-99",
            PhysicalItemStatus status = PhysicalItemStatus.Borrowed,
            int? activeLoanId = 105,
            int? activeReservationId = null)
        {
            return new PhysicalItemBarcodeContextDTO
            {
                ItemId = itemId,
                Barcode = barcode,
                BookPrintId = 20,
                Status = status,
                ShelfLocation = "Hall A - Shelf 3",
                IsActive = true,
                AddedDate = DateTime.Now.AddMonths(-2),
                UpdatedAt = DateTime.Now,
                WorkId = 10,
                WorkTitle = "Clean Code",
                EditionName = "1st Edition",
                Isbn = "978-0-13-235088-4",
                PublisherName = "Prentice Hall",
                TotalLoansCount = activeLoanId.HasValue ? 3 : 1,
                ActiveLoanId = activeLoanId,
                ActiveLoanMemberId = activeLoanId.HasValue ? 77 : null,
                ActiveLoanMemberName = activeLoanId.HasValue ? "Ali Hassan" : null,
                ActiveLoanDate = activeLoanId.HasValue ? DateTime.Now.AddDays(-5) : null,
                ActiveLoanDueDate = activeLoanId.HasValue ? DateTime.Now.AddDays(9) : null,
                ActiveReservationId = activeReservationId,
                ActiveReservationMemberId = activeReservationId.HasValue ? 88 : null
            };
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void ReplaceBarcodeByItemId_WhenItemIdIsInvalid_ShouldFailWithoutDbCalls(int invalidItemId)
        {
            Result result = _sut.ReplaceBarcodeByItemId(invalidItemId, "BC-NEW-99");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ITEM_ID", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("BC NEW 99")]
        public void ReplaceBarcodeByItemId_WhenNewBarcodeIsInvalid_ShouldFailWithoutDbCalls(string? invalidBarcode)
        {
            Result result = _sut.ReplaceBarcodeByItemId(42, invalidBarcode!);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BARCODE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void ReplaceBarcodeByItemId_WhenNewBarcodeExceeds100Chars_ShouldFailWithoutDbCalls()
        {
            Result result = _sut.ReplaceBarcodeByItemId(42, new string('X', 101));

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BARCODE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ReplaceBarcodeByItemId_WhenItemNotFound_ShouldFailWithNotFound()
        {
            _physicalItemRepoMock.Setup(r => r.GetById(42)).Returns((PhysicalItemDTO?)null);

            Result result = _sut.ReplaceBarcodeByItemId(42, "BC-NEW-99");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_NOT_FOUND", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void ReplaceBarcodeByItemId_WhenItemIsInactive_ShouldRejectWithInactiveCode()
        {
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 42, barcode: "BC-OLD-01", isActive: false);
            _physicalItemRepoMock.Setup(r => r.GetById(42)).Returns(existing);

            Result result = _sut.ReplaceBarcodeByItemId(42, "BC-NEW-99");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_INACTIVE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void ReplaceBarcodeByItemId_WhenItemIsLost_ShouldRejectWithLostCode()
        {
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(
                itemId: 42,
                barcode: "BC-OLD-01",
                status: PhysicalItemStatus.Lost,
                isActive: true);
            _physicalItemRepoMock.Setup(r => r.GetById(42)).Returns(existing);

            Result result = _sut.ReplaceBarcodeByItemId(42, "BC-NEW-99");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_LOST", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void ReplaceBarcodeByItemId_WhenNewBarcodeMatchesExistingAfterNormalization_ShouldFailWithUnchanged()
        {
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 42, barcode: "BC-OLD-01");
            _physicalItemRepoMock.Setup(r => r.GetById(42)).Returns(existing);

            Result result = _sut.ReplaceBarcodeByItemId(42, "  bc-old-01  ");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_BARCODE_UNCHANGED", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void ReplaceBarcodeByItemId_WhenNewBarcodeIsAlreadyTakenByAnotherItem_ShouldFailWithDuplicateBarcode()
        {
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 42, barcode: "BC-OLD-01");
            _physicalItemRepoMock.Setup(r => r.GetById(42)).Returns(existing);
            _physicalItemRepoMock.Setup(r => r.IsBarcodeTaken("BC-NEW-99", 42)).Returns(true);

            Result result = _sut.ReplaceBarcodeByItemId(42, "  bc-new-99  ");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DUPLICATE_BARCODE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken("BC-NEW-99", 42), Times.Once);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(PhysicalItemStatus.Available)]
        [InlineData(PhysicalItemStatus.Borrowed)]
        [InlineData(PhysicalItemStatus.Reserved)]
        [InlineData(PhysicalItemStatus.Damaged)]
        public void ReplaceBarcodeByItemId_WhenItemIsActiveAndAllowedStatus_ShouldNormalizeAndReplaceSuccessfully(
            PhysicalItemStatus allowedStatus)
        {
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(
                itemId: 42,
                barcode: "BC-OLD-01",
                status: allowedStatus,
                isActive: true);
            _physicalItemRepoMock.Setup(r => r.GetById(42)).Returns(existing);
            _physicalItemRepoMock.Setup(r => r.IsBarcodeTaken("BC-NEW-99", 42)).Returns(false);
            _physicalItemRepoMock.Setup(r => r.ReplaceBarcode(42, "BC-NEW-99")).Returns(true);

            Result result = _sut.ReplaceBarcodeByItemId(42, "  bc-new-99\r\n");

            Assert.True(result.IsSuccess);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken("BC-NEW-99", 42), Times.Once);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(42, "BC-NEW-99"), Times.Once);
        }

        [Fact]
        public void ReplaceBarcodeByItemId_WhenConcurrentUpdateReturnsFalse_ShouldFailWithDbUpdateError()
        {
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(itemId: 42, barcode: "BC-OLD-01");
            _physicalItemRepoMock.Setup(r => r.GetById(42)).Returns(existing);
            _physicalItemRepoMock.Setup(r => r.IsBarcodeTaken("BC-NEW-99", 42)).Returns(false);
            _physicalItemRepoMock.Setup(r => r.ReplaceBarcode(42, "BC-NEW-99")).Returns(false);

            Result result = _sut.ReplaceBarcodeByItemId(42, "BC-NEW-99");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_DB_UPDATE", result.ErrorCode);
        }

        [Theory]
        [InlineData("   ", "BC-NEW-99", "ERR_INVALID_OLD_BARCODE")]
        [InlineData("BC OLD", "BC-NEW-99", "ERR_INVALID_OLD_BARCODE")]
        [InlineData("BC-OLD-01", "   ", "ERR_INVALID_NEW_BARCODE")]
        [InlineData("BC-OLD-01", "BC NEW", "ERR_INVALID_NEW_BARCODE")]
        [InlineData("BC-OLD-01", "  bc-old-01  ", "ERR_BARCODE_UNCHANGED")]
        public void ReplaceBarcodeByOldBarcode_WhenInMemoryValidationFails_ShouldRejectWithoutDbCalls(
            string oldBarcode,
            string newBarcode,
            string expectedErrorCode)
        {
            Result result = _sut.ReplaceBarcodeByOldBarcode(oldBarcode, newBarcode);

            Assert.True(result.IsFailure);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetByBarcode(It.IsAny<string>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void ReplaceBarcodeByOldBarcode_WhenOldBarcodeNotFound_ShouldFailWithNotFound()
        {
            _physicalItemRepoMock.Setup(r => r.GetByBarcode("BC-OLD-01")).Returns((PhysicalItemDTO?)null);

            Result result = _sut.ReplaceBarcodeByOldBarcode("  bc-old-01 ", "bc-new-99");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_NOT_FOUND", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetByBarcode("BC-OLD-01"), Times.Once);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void ReplaceBarcodeByOldBarcode_WhenBorrowedItemIsValid_ShouldNormalizeAndPreserveIdentity()
        {
            PhysicalItemDTO existing = CreateValidPhysicalItemDto(
                itemId: 42,
                barcode: "BC-OLD-01",
                status: PhysicalItemStatus.Borrowed,
                isActive: true);
            _physicalItemRepoMock.Setup(r => r.GetByBarcode("BC-OLD-01")).Returns(existing);
            _physicalItemRepoMock.Setup(r => r.IsBarcodeTaken("BC-NEW-99", 42)).Returns(false);
            _physicalItemRepoMock.Setup(r => r.ReplaceBarcode(42, "BC-NEW-99")).Returns(true);

            Result result = _sut.ReplaceBarcodeByOldBarcode("  bc-old-01  ", "  bc-new-99  ");

            Assert.True(result.IsSuccess);
            _physicalItemRepoMock.Verify(r => r.GetByBarcode("BC-OLD-01"), Times.Once);
            _physicalItemRepoMock.Verify(r => r.IsBarcodeTaken("BC-NEW-99", 42), Times.Once);
            _physicalItemRepoMock.Verify(r => r.ReplaceBarcode(42, "BC-NEW-99"), Times.Once);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GetBarcodeContextById_WhenItemIdIsInvalid_ShouldFailWithoutDbCall(int invalidId)
        {
            Result<PhysicalItemBarcodeContextDTO> result = _sut.GetBarcodeContextById(invalidId);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_ITEM_ID", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetBarcodeContextById(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void GetBarcodeContextById_WhenFoundWithActiveLoan_ShouldReturnContextAndFlags()
        {
            PhysicalItemBarcodeContextDTO expected = CreateSampleBarcodeContext(
                itemId: 42,
                barcode: "BC-OLD-01",
                status: PhysicalItemStatus.Borrowed,
                activeLoanId: 105,
                activeReservationId: null);
            _physicalItemRepoMock.Setup(r => r.GetBarcodeContextById(42)).Returns(expected);

            Result<PhysicalItemBarcodeContextDTO> result = _sut.GetBarcodeContextById(42);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            Assert.True(result.Value!.HasActiveLoan);
            Assert.False(result.Value.HasActiveReservation);
            Assert.Equal(105, result.Value.ActiveLoanId);
        }

        [Fact]
        public void GetBarcodeContextById_WhenNotFound_ShouldFailWithNotFound()
        {
            _physicalItemRepoMock.Setup(r => r.GetBarcodeContextById(42)).Returns((PhysicalItemBarcodeContextDTO?)null);

            Result<PhysicalItemBarcodeContextDTO> result = _sut.GetBarcodeContextById(42);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_NOT_FOUND", result.ErrorCode);
        }

        [Theory]
        [InlineData("   ")]
        [InlineData("BC NEW")]
        public void GetBarcodeContextByBarcode_WhenBarcodeIsInvalid_ShouldFailWithoutDbCall(string invalidBarcode)
        {
            Result<PhysicalItemBarcodeContextDTO> result = _sut.GetBarcodeContextByBarcode(invalidBarcode);

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_INVALID_BARCODE", result.ErrorCode);
            _physicalItemRepoMock.Verify(r => r.GetBarcodeContextByBarcode(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void GetBarcodeContextByBarcode_AfterReplacement_ShouldNormalizeAndReturnSameSurrogateIdentityAndLinkage()
        {
            PhysicalItemBarcodeContextDTO expected = CreateSampleBarcodeContext(
                itemId: 42,
                barcode: "BC-NEW-99",
                status: PhysicalItemStatus.Reserved,
                activeLoanId: null,
                activeReservationId: 309);
            _physicalItemRepoMock.Setup(r => r.GetBarcodeContextByBarcode("BC-NEW-99")).Returns(expected);

            Result<PhysicalItemBarcodeContextDTO> result = _sut.GetBarcodeContextByBarcode("  bc-new-99  ");

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value!.ItemId);
            Assert.Equal("BC-NEW-99", result.Value.Barcode);
            Assert.False(result.Value.HasActiveLoan);
            Assert.True(result.Value.HasActiveReservation);
            Assert.Equal(309, result.Value.ActiveReservationId);
            _physicalItemRepoMock.Verify(r => r.GetBarcodeContextByBarcode("BC-NEW-99"), Times.Once);
        }

        [Fact]
        public void GetBarcodeContextByBarcode_WhenNotFound_ShouldFailWithNotFound()
        {
            _physicalItemRepoMock.Setup(r => r.GetBarcodeContextByBarcode("BC-404")).Returns((PhysicalItemBarcodeContextDTO?)null);

            Result<PhysicalItemBarcodeContextDTO> result = _sut.GetBarcodeContextByBarcode("bc-404");

            Assert.True(result.IsFailure);
            Assert.Equal("ERR_PHYSICAL_ITEM_NOT_FOUND", result.ErrorCode);
        }
    }
}
