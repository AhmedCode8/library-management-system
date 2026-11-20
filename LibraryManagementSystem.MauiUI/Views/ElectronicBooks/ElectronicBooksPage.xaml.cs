using System.Globalization;
using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.ElectronicBooks;

namespace LibraryManagementSystem.MauiUI.Views.ElectronicBooks;

public partial class ElectronicBooksPage : ContentPage
{
    private readonly IBookElecService _bookElecService;
    private readonly IWorkService _workService;

    private static readonly List<string> SupportedFormats = ["PDF", "EPUB"];

    private List<WorkDTO> _works = [];
    private int? _editingElecId;
    private int _editingWorkId;

    public ElectronicBooksPage(IBookElecService bookElecService, IWorkService workService)
    {
        InitializeComponent();
        _bookElecService = bookElecService;
        _workService = workService;

        FileFormatPicker.ItemsSource = SupportedFormats;
        FileFormatPicker.SelectedIndex = 0;

        FilterFormatPicker.ItemsSource = new List<string> { "كل الصيغ", "PDF", "EPUB" };
        FilterFormatPicker.SelectedIndex = 0;

        FilterDrmPicker.ItemsSource = new List<string> { "الكل", "محمي DRM", "بدون DRM" };
        FilterDrmPicker.SelectedIndex = 0;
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

    private async void OnOnlyBookElecWorksChanged(object? sender, CheckedChangedEventArgs e)
    {
        await LoadWorksDropdownAsync(_editingElecId.HasValue ? _editingWorkId : null);
    }

    private async Task RefreshAllAsync()
    {
        await LoadWorksDropdownAsync(_editingElecId.HasValue ? _editingWorkId : null);
        await SearchCatalogAsync();
    }

    private async Task LoadWorksDropdownAsync(int? selectWorkId)
    {
        try
        {
            WorkContentType? typeFilter = OnlyBookElecWorksCheckBox.IsChecked ? WorkContentType.BookElec : null;
            _works = await Task.Run(() =>
                _workService.SearchWorksCatalog(contentType: typeFilter)
                    .OrderByDescending(w => w.WorkId)
                    .ToList());

            WorkPicker.ItemsSource = _works
                .Select(w => $"#{w.WorkId} — {w.Title} ({w.ContentType})" + (w.IsActive ? "" : " [غير نشط]"))
                .ToList();

            if (selectWorkId.HasValue)
            {
                int idx = _works.FindIndex(w => w.WorkId == selectWorkId.Value);
                WorkPicker.SelectedIndex = idx;
            }
            else if (_works.Count > 0 && WorkPicker.SelectedIndex < 0)
            {
                WorkPicker.SelectedIndex = 0;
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
        await SearchCatalogAsync();
    }

    private async Task SearchCatalogAsync()
    {
        try
        {
            string? searchTerm = string.IsNullOrWhiteSpace(SearchEntry.Text) ? null : SearchEntry.Text.Trim();
            string? fileFormat = FilterFormatPicker.SelectedIndex > 0
                ? SupportedFormats[FilterFormatPicker.SelectedIndex - 1]
                : null;
            bool? drm = FilterDrmPicker.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            List<BookElecDetailsSnapshotDTO> books = await Task.Run(() =>
                _bookElecService.SearchElectronicBooksCatalog(searchTerm, fileFormat, drm)
                    .OrderByDescending(b => b.ElecId)
                    .ToList());

            BooksCollectionView.ItemsSource = books;
            CountLabel.Text = $"الإجمالي: {books.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        int workId = WorkPicker.SelectedIndex >= 0 && WorkPicker.SelectedIndex < _works.Count
            ? _works[WorkPicker.SelectedIndex].WorkId
            : _editingWorkId;

        double? fileSizeMb = null;
        if (!string.IsNullOrWhiteSpace(FileSizeEntry.Text))
        {
            if (!double.TryParse(FileSizeEntry.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedSize)
                && !double.TryParse(FileSizeEntry.Text.Trim(), out parsedSize))
            {
                StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال قيمة رقمية صالحة لحجم الملف بالميجابايت.");
                return;
            }
            fileSizeMb = parsedSize;
        }

        string? format = FileFormatPicker.SelectedIndex >= 0
            ? SupportedFormats[FileFormatPicker.SelectedIndex]
            : null;

        var dto = new BookElecDTO
        {
            ElecId = _editingElecId ?? 0,
            WorkId = workId,
            Isbn = IsbnEntry.Text,
            FileFormat = format,
            FileSizeMb = fileSizeMb,
            AccessUrl = AccessUrlEntry.Text,
            DrmProtection = DrmSwitch.IsToggled
        };

        SaveButton.IsEnabled = false;
        try
        {
            if (_editingElecId.HasValue)
            {
                Result result = await Task.Run(() => _bookElecService.UpdateManifestation(dto));
                StatusBanner.ShowResult(result, $"تم تحديث الكتاب الإلكتروني #{dto.ElecId} بنجاح.");
                if (result.IsSuccess)
                {
                    ResetForm();
                    await SearchCatalogAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _bookElecService.CreateManifestation(dto));
                StatusBanner.ShowResult(result, $"تم إنشاء تجسيد الكتاب الإلكتروني بنجاح! (ElecId = {result.Value}).");
                if (result.IsSuccess)
                {
                    ResetForm();
                    await SearchCatalogAsync();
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

    private async void OnUpdateAccessUrlOnlyClicked(object? sender, EventArgs e)
    {
        if (!_editingElecId.HasValue)
            return;

        int elecId = _editingElecId.Value;
        string url = AccessUrlEntry.Text ?? string.Empty;

        try
        {
            Result result = await Task.Run(() => _bookElecService.UpdateAccessUrl(elecId, url));
            StatusBanner.ShowResult(result, $"تم تحديث رابط الوصول للكتاب الإلكتروني #{elecId} بنجاح.");
            if (result.IsSuccess)
            {
                await SearchCatalogAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnEditBookClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: BookElecDetailsSnapshotDTO book })
            return;

        _editingElecId = book.ElecId;
        _editingWorkId = book.WorkId;

        FormTitleLabel.Text = "تعديل كتاب إلكتروني";
        EditingIdLabel.Text = $"#{book.ElecId}";
        EditingBadge.IsVisible = true;
        UpdateUrlOnlyButton.IsVisible = true;
        SaveButton.Text = "حفظ التعديلات";

        IsbnEntry.Text = book.Isbn ?? string.Empty;
        int formatIndex = SupportedFormats.FindIndex(f => string.Equals(f, book.FileFormat, StringComparison.OrdinalIgnoreCase));
        FileFormatPicker.SelectedIndex = formatIndex >= 0 ? formatIndex : 0;
        FileSizeEntry.Text = book.FileSizeMb?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
        AccessUrlEntry.Text = book.AccessUrl ?? string.Empty;
        DrmSwitch.IsToggled = book.DrmProtection;

        await LoadWorksDropdownAsync(book.WorkId);
    }

    private async void OnDeleteBookClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: BookElecDetailsSnapshotDTO book })
            return;

        bool confirm = await DisplayAlertAsync(
            "تأكيد الحذف",
            $"هل تريد حذف التجسيد الإلكتروني #{book.ElecId} ({book.Title} - {book.FileFormat})؟",
            "نعم، حذف",
            "إلغاء");

        if (!confirm)
            return;

        try
        {
            Result result = await Task.Run(() => _bookElecService.DeleteManifestation(book.ElecId));
            StatusBanner.ShowResult(result, $"تم حذف التجسيد الإلكتروني #{book.ElecId} بنجاح.");
            if (result.IsSuccess)
            {
                if (_editingElecId == book.ElecId)
                    ResetForm();

                await SearchCatalogAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void OnFillSampleClicked(object? sender, EventArgs e)
    {
        int code = Random.Shared.Next(1000, 9999);
        IsbnEntry.Text = $"978-9960-00-{code}-1";
        FileFormatPicker.SelectedIndex = 0; // PDF
        FileSizeEntry.Text = "14.75";
        AccessUrlEntry.Text = $"https://library.codexacademy.edu/ebooks/ebook-{code}.pdf";
        DrmSwitch.IsToggled = true;

        if (_works.Count > 0 && WorkPicker.SelectedIndex < 0)
        {
            WorkPicker.SelectedIndex = 0;
        }

        StatusBanner.ShowInfo("تمت تعبئة بيانات كتاب إلكتروني تجريبي جاهزة لاختبار OP-05.");
    }

    private void OnResetFormClicked(object? sender, EventArgs e)
    {
        ResetForm();
        StatusBanner.Clear();
    }

    private void ResetForm()
    {
        _editingElecId = null;
        _editingWorkId = 0;
        FormTitleLabel.Text = "إنشاء كتاب إلكتروني جديد (OP-05)";
        EditingBadge.IsVisible = false;
        UpdateUrlOnlyButton.IsVisible = false;
        SaveButton.Text = "إنشاء تجسيد إلكتروني (OP-05)";

        IsbnEntry.Text = string.Empty;
        FileFormatPicker.SelectedIndex = 0;
        FileSizeEntry.Text = string.Empty;
        AccessUrlEntry.Text = string.Empty;
        DrmSwitch.IsToggled = false;
    }
}
