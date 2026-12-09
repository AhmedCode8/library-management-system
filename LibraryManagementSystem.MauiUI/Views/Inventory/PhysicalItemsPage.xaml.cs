using System.Globalization;
using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.MauiUI.Views.Inventory;

public partial class PhysicalItemsPage : ContentPage
{
    private readonly IPhysicalItemService _physicalItemService;
    private readonly IBookPrintService _bookPrintService;

    private static readonly List<PhysicalItemStatus> AllStatuses =
    [
        PhysicalItemStatus.Available,
        PhysicalItemStatus.Borrowed,
        PhysicalItemStatus.Damaged,
        PhysicalItemStatus.Lost,
        PhysicalItemStatus.Reserved
    ];

    private List<BookPrintDetailsSnapshotDTO> _editions = [];
    private int? _editingItemId;
    private int _editingBookPrintId;
    private PhysicalItemStatus _editingStatus = PhysicalItemStatus.Available;
    private bool _editingIsActive = true;

    public PhysicalItemsPage(IPhysicalItemService physicalItemService, IBookPrintService bookPrintService)
    {
        InitializeComponent();
        _physicalItemService = physicalItemService;
        _bookPrintService = bookPrintService;

        var statusFilters = new List<string> { "كل الحالات" };
        statusFilters.AddRange(AllStatuses.Select(s => s.ToString()));
        FilterStatusPicker.ItemsSource = statusFilters;
        FilterStatusPicker.SelectedIndex = 0;

        FilterActivePicker.ItemsSource = new List<string> { "الكل", "نشط فقط", "غير نشط" };
        FilterActivePicker.SelectedIndex = 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAllAsync();
    }

    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await RefreshAllAsync();
    }

    private async Task RefreshAllAsync()
    {
        await LoadEditionsDropdownAsync(_editingItemId.HasValue ? _editingBookPrintId : null);
        await SearchInventoryAsync();
    }

    private async Task LoadEditionsDropdownAsync(int? selectBookPrintId)
    {
        try
        {
            _editions = await Task.Run(() =>
                _bookPrintService.SearchPrintedBooksCatalog()
                    .OrderByDescending(e => e.BookPrintId)
                    .ToList());

            BookPrintPicker.ItemsSource = _editions
                .Select(e => $"#{e.BookPrintId} — {e.Title} ({e.EditionName ?? "قياسية"})" + (string.IsNullOrWhiteSpace(e.Isbn) ? "" : $" [{e.Isbn}]"))
                .ToList();

            if (selectBookPrintId.HasValue)
            {
                BookPrintPicker.SelectedIndex = _editions.FindIndex(e => e.BookPrintId == selectBookPrintId.Value);
            }
            else if (_editions.Count > 0 && BookPrintPicker.SelectedIndex < 0)
            {
                BookPrintPicker.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSearchClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await SearchInventoryAsync();
    }

    private async Task SearchInventoryAsync()
    {
        try
        {
            string? searchTerm = string.IsNullOrWhiteSpace(SearchEntry.Text) ? null : SearchEntry.Text.Trim();
            PhysicalItemStatus? statusFilter = FilterStatusPicker.SelectedIndex > 0
                ? AllStatuses[FilterStatusPicker.SelectedIndex - 1]
                : null;
            bool? isActive = FilterActivePicker.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            List<PhysicalItemDetailsSnapshotDTO> items = await Task.Run(() =>
                _physicalItemService.SearchPhysicalItemsInventory(searchTerm, bookPrintId: null, workId: null, statusFilter, isActive)
                    .OrderByDescending(i => i.ItemId)
                    .ToList());

            ItemsCollectionView.ItemsSource = items;
            CountLabel.Text = $"الإجمالي: {items.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        int bookPrintId = BookPrintPicker.SelectedIndex >= 0 && BookPrintPicker.SelectedIndex < _editions.Count
            ? _editions[BookPrintPicker.SelectedIndex].BookPrintId
            : _editingBookPrintId;

        decimal? price = null;
        if (!string.IsNullOrWhiteSpace(PriceEntry.Text))
        {
            if (!decimal.TryParse(PriceEntry.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsedPrice)
                && !decimal.TryParse(PriceEntry.Text.Trim(), out parsedPrice))
            {
                StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال قيمة رقمية صالحة للسعر.");
                return;
            }
            price = parsedPrice;
        }

        var dto = new PhysicalItemDTO
        {
            ItemId = _editingItemId ?? 0,
            BookPrintId = bookPrintId,
            Barcode = BarcodeEntry.Text ?? string.Empty,
            ShelfLocation = string.IsNullOrWhiteSpace(ShelfLocationEntry.Text) ? null : ShelfLocationEntry.Text,
            Price = price,
            Source = string.IsNullOrWhiteSpace(SourceEntry.Text) ? null : SourceEntry.Text,
            ConditionNotes = string.IsNullOrWhiteSpace(ConditionNotesEditor.Text) ? null : ConditionNotesEditor.Text,
            Status = _editingItemId.HasValue ? _editingStatus : PhysicalItemStatus.Available,
            IsActive = _editingItemId.HasValue ? _editingIsActive : true
        };

        SaveButton.IsEnabled = false;
        try
        {
            if (_editingItemId.HasValue)
            {
                Result result = await Task.Run(() => _physicalItemService.UpdatePhysicalItemMetadata(dto));
                StatusBanner.ShowResult(result, $"تم تحديث بيانات النسخة المادية #{dto.ItemId} بنجاح.");
                if (result.IsSuccess)
                {
                    ResetForm();
                    await SearchInventoryAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _physicalItemService.ProvisionPhysicalItem(dto));
                StatusBanner.ShowResult(result, $"تم تزويد النسخة المادية بنجاح! (ItemId = {result.Value} | Barcode = {dto.Barcode.Trim()}).");
                if (result.IsSuccess)
                {
                    ResetForm();
                    await SearchInventoryAsync();
                }
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    private async void OnEditItemClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: PhysicalItemDetailsSnapshotDTO item })
            return;

        _editingItemId = item.ItemId;
        _editingBookPrintId = item.BookPrintId;
        _editingStatus = item.Status;
        _editingIsActive = item.IsActive;

        FormTitleLabel.Text = "تعديل بيانات نسخة مادية";
        EditingIdLabel.Text = $"#{item.ItemId}";
        EditingBadge.IsVisible = true;
        BarcodeEntry.IsEnabled = false;
        BarcodeImmutableHint.IsVisible = true;
        SaveButton.Text = "حفظ التعديلات";

        BarcodeEntry.Text = item.Barcode;
        ShelfLocationEntry.Text = item.ShelfLocation ?? string.Empty;
        PriceEntry.Text = item.Price?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty;
        SourceEntry.Text = item.Source ?? string.Empty;
        ConditionNotesEditor.Text = item.ConditionNotes ?? string.Empty;

        await LoadEditionsDropdownAsync(item.BookPrintId);
    }

    private async void OnGoToBarcodeReplacementClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//inventory-barcode-replacement");
    }

    private void OnFillSampleClicked(object? sender, EventArgs e)
    {
        int code = Random.Shared.Next(10000, 99999);
        if (!_editingItemId.HasValue)
        {
            BarcodeEntry.Text = $"BC-2026-{code}";
        }
        ShelfLocationEntry.Text = $"A{Random.Shared.Next(1, 5)}-R{Random.Shared.Next(1, 9)}-S{Random.Shared.Next(1, 6)}";
        PriceEntry.Text = "75.00";
        SourceEntry.Text = "شراء مباشر";
        ConditionNotesEditor.Text = "نسخة جديدة بحالة ممتازة.";

        if (_editions.Count > 0 && BookPrintPicker.SelectedIndex < 0)
        {
            BookPrintPicker.SelectedIndex = 0;
        }

        StatusBanner.ShowInfo("تمت تعبئة بيانات نسخة مادية تجريبية جاهزة لاختبار OP-08.");
    }

    private void OnResetFormClicked(object? sender, EventArgs e)
    {
        ResetForm();
        StatusBanner.Clear();
    }

    private void ResetForm()
    {
        _editingItemId = null;
        _editingBookPrintId = 0;
        _editingStatus = PhysicalItemStatus.Available;
        _editingIsActive = true;

        FormTitleLabel.Text = "تزويد نسخة مادية جديدة (OP-08)";
        EditingBadge.IsVisible = false;
        BarcodeEntry.IsEnabled = true;
        BarcodeImmutableHint.IsVisible = false;
        SaveButton.Text = "تزويد النسخة المادية (OP-08)";

        BarcodeEntry.Text = string.Empty;
        ShelfLocationEntry.Text = string.Empty;
        PriceEntry.Text = string.Empty;
        SourceEntry.Text = string.Empty;
        ConditionNotesEditor.Text = string.Empty;
    }
}
