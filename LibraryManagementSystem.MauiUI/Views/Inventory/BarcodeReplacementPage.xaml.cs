using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.MauiUI.Views.Inventory;

public partial class BarcodeReplacementPage : ContentPage
{
    private readonly IPhysicalItemService _physicalItemService;

    private List<PhysicalItemDetailsSnapshotDTO> _items = [];
    private int? _loadedItemId;

    public BarcodeReplacementPage(IPhysicalItemService physicalItemService)
    {
        InitializeComponent();
        _physicalItemService = physicalItemService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadItemsPickerAsync();
    }

    private async void OnRefreshItemsClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await LoadItemsPickerAsync();
    }

    private async Task LoadItemsPickerAsync()
    {
        try
        {
            _items = await Task.Run(() =>
                _physicalItemService.SearchPhysicalItemsInventory()
                    .OrderByDescending(i => i.ItemId)
                    .ToList());

            QuickItemPicker.ItemsSource = _items
                .Select(i => $"#{i.ItemId} — [{i.Barcode}] {i.WorkTitle} ({i.Status})")
                .ToList();
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnQuickItemSelected(object? sender, EventArgs e)
    {
        if (QuickItemPicker.SelectedIndex < 0 || QuickItemPicker.SelectedIndex >= _items.Count)
            return;

        PhysicalItemDetailsSnapshotDTO selected = _items[QuickItemPicker.SelectedIndex];
        LookupItemIdEntry.Text = selected.ItemId.ToString();
        LookupBarcodeEntry.Text = selected.Barcode;

        await LoadContextByIdAsync(selected.ItemId);
    }

    private async void OnLookupByIdClicked(object? sender, EventArgs e)
    {
        if (!int.TryParse(LookupItemIdEntry.Text?.Trim(), out int itemId))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال رقم نسخة صحيح (ItemId).");
            return;
        }

        await LoadContextByIdAsync(itemId);
    }

    private async void OnLookupByBarcodeClicked(object? sender, EventArgs e)
    {
        string barcode = LookupBarcodeEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(barcode))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال الباركود للبحث.");
            return;
        }

        try
        {
            Result<PhysicalItemBarcodeContextDTO> result =
                await Task.Run(() => _physicalItemService.GetBarcodeContextByBarcode(barcode));

            DisplayContextResult(result);
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async Task LoadContextByIdAsync(int itemId)
    {
        try
        {
            Result<PhysicalItemBarcodeContextDTO> result =
                await Task.Run(() => _physicalItemService.GetBarcodeContextById(itemId));

            DisplayContextResult(result);
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void DisplayContextResult(Result<PhysicalItemBarcodeContextDTO> result)
    {
        if (result.IsFailure || result.Value is null)
        {
            _loadedItemId = null;
            ContextCard.IsVisible = false;
            EmptyContextCard.IsVisible = true;
            StatusBanner.ShowError(result.ErrorCode, result.ErrorMessage);
            return;
        }

        PhysicalItemBarcodeContextDTO ctx = result.Value;
        _loadedItemId = ctx.ItemId;
        LookupItemIdEntry.Text = ctx.ItemId.ToString();
        LookupBarcodeEntry.Text = ctx.Barcode;

        ContextTitleLabel.Text = ctx.WorkTitle;
        ContextSubtitleLabel.Text = $"WorkId: #{ctx.WorkId}  |  BookPrintId: #{ctx.BookPrintId}  |  الطبعة: {ctx.EditionName ?? "قياسية"}";
        ContextStatusBadgeLabel.Text = ctx.Status.ToString();

        CtxItemIdLabel.Text = $"#{ctx.ItemId}";
        CtxBarcodeLabel.Text = ctx.Barcode;
        CtxShelfLabel.Text = ctx.ShelfLocation ?? "—";
        CtxIsActiveLabel.Text = ctx.IsActive ? "نشط (Active)" : "معطّل (Inactive)";

        CtxBiblioLabel.Text = $"ISBN: {ctx.Isbn ?? "—"}   |   الناشر: {ctx.PublisherName ?? "غير محدد"}";
        CtxTimestampsLabel.Text = $"تاريخ الإضافة: {ctx.AddedDate:yyyy-MM-dd HH:mm}   |   آخر تحديث: {(ctx.UpdatedAt.HasValue ? ctx.UpdatedAt.Value.ToString("yyyy-MM-dd HH:mm") : "—")}";

        CtxTotalLoansLabel.Text = $"إجمالي سجل الإعارات المرتبط بـ ItemId #{ctx.ItemId}: {ctx.TotalLoansCount}";

        CtxActiveLoanLabel.Text = ctx.HasActiveLoan
            ? $"إعارة نشطة: Loan #{ctx.ActiveLoanId} — العضو #{ctx.ActiveLoanMemberId} ({ctx.ActiveLoanMemberName}) | من {ctx.ActiveLoanDate:yyyy-MM-dd} إلى {ctx.ActiveLoanDueDate:yyyy-MM-dd}"
            : "الإعارة النشطة: لا توجد إعارة نشطة حالياً.";

        CtxActiveReservationLabel.Text = ctx.HasActiveReservation
            ? $"حجز جاهز نشط (READY): Reservation #{ctx.ActiveReservationId} — العضو #{ctx.ActiveReservationMemberId}"
            : "الحجز النشط: لا يوجد حجز جاهز مرتبط حالياً.";

        EmptyContextCard.IsVisible = false;
        ContextCard.IsVisible = true;
    }

    private void OnGenerateNewBarcodeClicked(object? sender, EventArgs e)
    {
        NewBarcodeEntry.Text = $"BC-REP-{Random.Shared.Next(10000, 99999)}";
    }

    private async void OnReplaceByIdClicked(object? sender, EventArgs e)
    {
        if (!int.TryParse(LookupItemIdEntry.Text?.Trim(), out int itemId))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال أو اختيار رقم النسخة (ItemId) أولاً.");
            return;
        }

        string newBarcode = NewBarcodeEntry.Text ?? string.Empty;

        SetButtonsEnabled(false);
        try
        {
            Result result = await Task.Run(() => _physicalItemService.ReplaceBarcodeByItemId(itemId, newBarcode));
            StatusBanner.ShowResult(result, $"تم استبدال الباركود بنجاح عبر ItemId #{itemId} إلى '{newBarcode.Trim()}'.");

            if (result.IsSuccess)
            {
                NewBarcodeEntry.Text = string.Empty;
                await LoadItemsPickerAsync();
                await LoadContextByIdAsync(itemId);
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            SetButtonsEnabled(true);
        }
    }

    private async void OnReplaceByOldBarcodeClicked(object? sender, EventArgs e)
    {
        string oldBarcode = LookupBarcodeEntry.Text ?? string.Empty;
        string newBarcode = NewBarcodeEntry.Text ?? string.Empty;

        SetButtonsEnabled(false);
        try
        {
            Result result = await Task.Run(() => _physicalItemService.ReplaceBarcodeByOldBarcode(oldBarcode, newBarcode));
            StatusBanner.ShowResult(result, $"تم استبدال الباركود القديم '{oldBarcode.Trim()}' بالباركود الجديد '{newBarcode.Trim()}' بنجاح.");

            if (result.IsSuccess)
            {
                string updatedBarcode = newBarcode.Trim();
                NewBarcodeEntry.Text = string.Empty;
                await LoadItemsPickerAsync();

                if (_loadedItemId.HasValue)
                {
                    await LoadContextByIdAsync(_loadedItemId.Value);
                }
                else
                {
                    Result<PhysicalItemBarcodeContextDTO> ctxResult =
                        await Task.Run(() => _physicalItemService.GetBarcodeContextByBarcode(updatedBarcode));
                    DisplayContextResult(ctxResult);
                }
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            SetButtonsEnabled(true);
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        ReplaceByIdButton.IsEnabled = enabled;
        ReplaceByOldBarcodeButton.IsEnabled = enabled;
    }
}
