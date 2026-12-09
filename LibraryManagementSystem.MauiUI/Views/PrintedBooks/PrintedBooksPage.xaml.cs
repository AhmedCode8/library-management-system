using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.MauiUI.Views.PrintedBooks;

public partial class PrintedBooksPage : ContentPage
{
    private readonly IBookPrintService _bookPrintService;
    private readonly IPublisherService _publisherService;
    private readonly IWorkService _workService;

    private static readonly List<string> CoverPresets = ["Hardcover", "Paperback", "Spiral", "غلاف مقوى", "غلاف ورقي"];

    private List<WorkDTO> _works = [];
    private List<PublisherDTO> _allPublishers = [];
    private List<PublisherDTO> _formPublishers = [];
    private int? _editingBookPrintId;
    private int _editingBookPrintWorkId;
    private int? _editingPublisherId;

    public PrintedBooksPage(
        IBookPrintService bookPrintService,
        IPublisherService publisherService,
        IWorkService workService)
    {
        InitializeComponent();
        _bookPrintService = bookPrintService;
        _publisherService = publisherService;
        _workService = workService;

        QuickCoverTypePicker.ItemsSource = CoverPresets;

        FilterBookPrintActivePicker.ItemsSource = new List<string> { "كل الحالات", "نشط فقط", "غير نشط" };
        FilterBookPrintActivePicker.SelectedIndex = 0;

        FilterPublisherStatusPicker.ItemsSource = new List<string> { "الكل", "نشط فقط", "معطّل فقط" };
        FilterPublisherStatusPicker.SelectedIndex = 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAllDataAsync();
    }

    private void OnShowBookPrintsTabClicked(object? sender, EventArgs e)
    {
        BookPrintsSection.IsVisible = true;
        PublishersSection.IsVisible = false;
        TabBookPrintsButton.Style = (Style)Application.Current!.Resources["PrimaryButton"];
        TabPublishersButton.Style = (Style)Application.Current!.Resources["SecondaryButton"];
    }

    private void OnShowPublishersTabClicked(object? sender, EventArgs e)
    {
        BookPrintsSection.IsVisible = false;
        PublishersSection.IsVisible = true;
        TabBookPrintsButton.Style = (Style)Application.Current!.Resources["SecondaryButton"];
        TabPublishersButton.Style = (Style)Application.Current!.Resources["PrimaryButton"];
    }

    private async void OnRefreshAllClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await RefreshAllDataAsync();
    }

    private async void OnOnlyBookPrintWorksChanged(object? sender, CheckedChangedEventArgs e)
    {
        await LoadWorksDropdownAsync(_editingBookPrintId.HasValue ? _editingBookPrintWorkId : null);
    }

    private async void OnOnlyActivePublishersChanged(object? sender, CheckedChangedEventArgs e)
    {
        await LoadPublishersDataAsync();
    }

    private void OnQuickCoverTypePicked(object? sender, EventArgs e)
    {
        if (QuickCoverTypePicker.SelectedIndex >= 0 && QuickCoverTypePicker.SelectedIndex < CoverPresets.Count)
        {
            CoverTypeEntry.Text = CoverPresets[QuickCoverTypePicker.SelectedIndex];
        }
    }

    private async Task RefreshAllDataAsync()
    {
        await LoadPublishersDataAsync();
        await LoadWorksDropdownAsync(_editingBookPrintId.HasValue ? _editingBookPrintWorkId : null);
        await SearchBookPrintsAsync();
    }

    private async Task LoadPublishersDataAsync(int? selectPublisherId = null)
    {
        try
        {
            _allPublishers = await Task.Run(() =>
                _publisherService.SearchPublishersCatalog().OrderByDescending(p => p.PublisherId).ToList());

            _formPublishers = OnlyActivePublishersCheckBox.IsChecked
                ? _allPublishers.Where(p => p.IsActive).ToList()
                : _allPublishers.ToList();

            var pickerItems = new List<string> { "— بدون ناشر —" };
            pickerItems.AddRange(_formPublishers.Select(p =>
                $"#{p.PublisherId} — {p.PublisherName}" + (p.IsActive ? "" : " [معطّل]")));
            BookPrintPublisherPicker.ItemsSource = pickerItems;

            if (selectPublisherId.HasValue)
            {
                int idx = _formPublishers.FindIndex(p => p.PublisherId == selectPublisherId.Value);
                BookPrintPublisherPicker.SelectedIndex = idx >= 0 ? idx + 1 : 0;
            }
            else if (BookPrintPublisherPicker.SelectedIndex < 0)
            {
                BookPrintPublisherPicker.SelectedIndex = 0;
            }

            var filterItems = new List<string> { "كل الناشرين" };
            filterItems.AddRange(_allPublishers.Select(p => $"#{p.PublisherId} — {p.PublisherName}"));
            FilterPublisherPicker.ItemsSource = filterItems;
            if (FilterPublisherPicker.SelectedIndex < 0)
            {
                FilterPublisherPicker.SelectedIndex = 0;
            }

            PublishersCollectionView.ItemsSource = _allPublishers;
            PublishersCountLabel.Text = $"الإجمالي: {_allPublishers.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async Task LoadWorksDropdownAsync(int? selectWorkId)
    {
        try
        {
            WorkContentType? typeFilter = OnlyBookPrintWorksCheckBox.IsChecked ? WorkContentType.BookPrint : null;
            _works = await Task.Run(() =>
                _workService.SearchWorksCatalog(contentType: typeFilter)
                    .OrderByDescending(w => w.WorkId)
                    .ToList());

            BookPrintWorkPicker.ItemsSource = _works
                .Select(w => $"#{w.WorkId} — {w.Title} ({w.ContentType})" + (w.IsActive ? "" : " [غير نشط]"))
                .ToList();

            if (selectWorkId.HasValue)
            {
                BookPrintWorkPicker.SelectedIndex = _works.FindIndex(w => w.WorkId == selectWorkId.Value);
            }
            else if (_works.Count > 0 && BookPrintWorkPicker.SelectedIndex < 0)
            {
                BookPrintWorkPicker.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    // =========================================================================
    // TAB 1: OP-07 Printed Book Editions (IBookPrintService)
    // =========================================================================

    private async void OnSearchBookPrintsClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await SearchBookPrintsAsync();
    }

    private async Task SearchBookPrintsAsync()
    {
        try
        {
            string? searchTerm = string.IsNullOrWhiteSpace(BookPrintSearchEntry.Text) ? null : BookPrintSearchEntry.Text.Trim();
            int? publisherId = FilterPublisherPicker.SelectedIndex > 0 && FilterPublisherPicker.SelectedIndex - 1 < _allPublishers.Count
                ? _allPublishers[FilterPublisherPicker.SelectedIndex - 1].PublisherId
                : null;
            bool? isWorkActive = FilterBookPrintActivePicker.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            List<BookPrintDetailsSnapshotDTO> editions = await Task.Run(() =>
                _bookPrintService.SearchPrintedBooksCatalog(searchTerm, publisherId, coverType: null, isWorkActive)
                    .OrderByDescending(b => b.BookPrintId)
                    .ToList());

            BookPrintsCollectionView.ItemsSource = editions;
            BookPrintsCountLabel.Text = $"الإجمالي: {editions.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSaveBookPrintClicked(object? sender, EventArgs e)
    {
        int workId = BookPrintWorkPicker.SelectedIndex >= 0 && BookPrintWorkPicker.SelectedIndex < _works.Count
            ? _works[BookPrintWorkPicker.SelectedIndex].WorkId
            : _editingBookPrintWorkId;

        int? publisherId = BookPrintPublisherPicker.SelectedIndex > 0 && BookPrintPublisherPicker.SelectedIndex - 1 < _formPublishers.Count
            ? _formPublishers[BookPrintPublisherPicker.SelectedIndex - 1].PublisherId
            : null;

        int? pageCount = null;
        if (!string.IsNullOrWhiteSpace(PageCountEntry.Text))
        {
            if (!int.TryParse(PageCountEntry.Text.Trim(), out int parsedPages))
            {
                StatusBanner.ShowError("ERR_UI_PARSE", "عدد الصفحات يجب أن يكون رقماً صحيحاً.");
                return;
            }
            pageCount = parsedPages;
        }

        var dto = new BookPrintDTO
        {
            BookPrintId = _editingBookPrintId ?? 0,
            WorkId = workId,
            PublisherId = publisherId,
            EditionName = string.IsNullOrWhiteSpace(EditionNameEntry.Text) ? null : EditionNameEntry.Text,
            Isbn = string.IsNullOrWhiteSpace(BookPrintIsbnEntry.Text) ? null : BookPrintIsbnEntry.Text,
            PageCount = pageCount,
            CoverType = string.IsNullOrWhiteSpace(CoverTypeEntry.Text) ? null : CoverTypeEntry.Text
        };

        SaveBookPrintButton.IsEnabled = false;
        try
        {
            // Non-blocking soft duplicate warning check provided by IBookPrintService
            Result<bool> dupCheck = await Task.Run(() =>
                _bookPrintService.IsEditionDuplicateWarning(dto.WorkId, dto.EditionName, dto.PublisherId, _editingBookPrintId));

            if (dupCheck.IsSuccess && dupCheck.Value)
            {
                bool proceed = await DisplayAlertAsync(
                    "تنبيه تكرار محتمل",
                    "توجد بالفعل طبعة أخرى بنفس العمل واسم الطبعة والناشر. هل تريد المتابعة وحفظ الطبعة؟",
                    "متابعة الحفظ",
                    "إلغاء");

                if (!proceed)
                    return;
            }

            if (_editingBookPrintId.HasValue)
            {
                Result result = await Task.Run(() => _bookPrintService.UpdateBookPrint(dto));
                StatusBanner.ShowResult(result, $"تم تحديث الطبعة المطبوعة #{dto.BookPrintId} بنجاح.");
                if (result.IsSuccess)
                {
                    ResetBookPrintForm();
                    await SearchBookPrintsAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _bookPrintService.CreateBookPrint(dto));
                StatusBanner.ShowResult(result, $"تم تسجيل الطبعة المطبوعة بنجاح! (BookPrintId = {result.Value}).");
                if (result.IsSuccess)
                {
                    ResetBookPrintForm();
                    await SearchBookPrintsAsync();
                }
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            SaveBookPrintButton.IsEnabled = true;
        }
    }

    private async void OnValidateProvisioningClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: BookPrintDetailsSnapshotDTO edition })
            return;

        try
        {
            Result<int> result = await Task.Run(() => _bookPrintService.ValidateEditionForProvisioning(edition.BookPrintId));
            StatusBanner.ShowResult(
                result,
                $"الطبعة #{edition.BookPrintId} ({edition.Title}) صالحة وجاهزة لتزويد النسخ المادية في OP-08 (WorkId = {result.Value}).");
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnEditBookPrintClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: BookPrintDetailsSnapshotDTO edition })
            return;

        _editingBookPrintId = edition.BookPrintId;
        _editingBookPrintWorkId = edition.WorkId;

        BookPrintFormTitleLabel.Text = "تعديل طبعة مطبوعة";
        BookPrintEditIdLabel.Text = $"#{edition.BookPrintId}";
        BookPrintEditBadge.IsVisible = true;
        SaveBookPrintButton.Text = "حفظ التعديلات";

        EditionNameEntry.Text = edition.EditionName ?? string.Empty;
        BookPrintIsbnEntry.Text = edition.Isbn ?? string.Empty;
        PageCountEntry.Text = edition.PageCount?.ToString() ?? string.Empty;
        CoverTypeEntry.Text = edition.CoverType ?? string.Empty;

        await LoadWorksDropdownAsync(edition.WorkId);
        await LoadPublishersDataAsync(edition.PublisherId);
    }

    private async void OnDeleteBookPrintClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: BookPrintDetailsSnapshotDTO edition })
            return;

        bool confirm = await DisplayAlertAsync(
            "تأكيد الحذف",
            $"هل تريد حذف الطبعة المطبوعة #{edition.BookPrintId} ({edition.Title})؟",
            "نعم، حذف",
            "إلغاء");

        if (!confirm)
            return;

        try
        {
            Result result = await Task.Run(() => _bookPrintService.DeleteBookPrint(edition.BookPrintId));
            StatusBanner.ShowResult(result, $"تم حذف الطبعة المطبوعة #{edition.BookPrintId} بنجاح.");
            if (result.IsSuccess)
            {
                if (_editingBookPrintId == edition.BookPrintId)
                    ResetBookPrintForm();

                await SearchBookPrintsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void OnFillSampleBookPrintClicked(object? sender, EventArgs e)
    {
        int code = Random.Shared.Next(1000, 9999);
        EditionNameEntry.Text = $"الطبعة {Random.Shared.Next(1, 5)} ({code})";
        BookPrintIsbnEntry.Text = $"978-9960-11-{code}-7";
        PageCountEntry.Text = Random.Shared.Next(180, 650).ToString();
        CoverTypeEntry.Text = "Hardcover";

        if (_works.Count > 0 && BookPrintWorkPicker.SelectedIndex < 0)
            BookPrintWorkPicker.SelectedIndex = 0;

        if (_formPublishers.Count > 0 && BookPrintPublisherPicker.SelectedIndex <= 0)
            BookPrintPublisherPicker.SelectedIndex = 1;

        StatusBanner.ShowInfo("تمت تعبئة بيانات طبعة مطبوعة تجريبية لاختبار OP-07 (تأكد أن العمل المختار له مؤلف في OP-04).");
    }

    private void OnResetBookPrintFormClicked(object? sender, EventArgs e)
    {
        ResetBookPrintForm();
        StatusBanner.Clear();
    }

    private void ResetBookPrintForm()
    {
        _editingBookPrintId = null;
        _editingBookPrintWorkId = 0;
        BookPrintFormTitleLabel.Text = "تسجيل طبعة كتاب مطبوع (OP-07)";
        BookPrintEditBadge.IsVisible = false;
        SaveBookPrintButton.Text = "إنشاء الطبعة (OP-07)";

        EditionNameEntry.Text = string.Empty;
        BookPrintIsbnEntry.Text = string.Empty;
        PageCountEntry.Text = string.Empty;
        CoverTypeEntry.Text = string.Empty;
        BookPrintPublisherPicker.SelectedIndex = 0;
    }

    // =========================================================================
    // TAB 2: Publishers Management (IPublisherService)
    // =========================================================================

    private async void OnSearchPublishersClicked(object? sender, EventArgs e)
    {
        try
        {
            string? term = string.IsNullOrWhiteSpace(PublisherSearchEntry.Text) ? null : PublisherSearchEntry.Text.Trim();
            bool? isActive = FilterPublisherStatusPicker.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            List<PublisherDTO> results = await Task.Run(() =>
                _publisherService.SearchPublishersCatalog(term, country: null, isActive)
                    .OrderByDescending(p => p.PublisherId)
                    .ToList());

            PublishersCollectionView.ItemsSource = results;
            PublishersCountLabel.Text = $"النتائج: {results.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSavePublisherClicked(object? sender, EventArgs e)
    {
        int? estYear = null;
        if (!string.IsNullOrWhiteSpace(PublisherEstYearEntry.Text))
        {
            if (!int.TryParse(PublisherEstYearEntry.Text.Trim(), out int parsedYear))
            {
                StatusBanner.ShowError("ERR_UI_PARSE", "سنة التأسيس يجب أن تكون رقماً صحيحاً.");
                return;
            }
            estYear = parsedYear;
        }

        var dto = new PublisherDTO
        {
            PublisherId = _editingPublisherId ?? 0,
            PublisherName = PublisherNameEntry.Text ?? string.Empty,
            EstablishmentYear = estYear,
            Country = string.IsNullOrWhiteSpace(PublisherCountryEntry.Text) ? null : PublisherCountryEntry.Text,
            Address = string.IsNullOrWhiteSpace(PublisherAddressEntry.Text) ? null : PublisherAddressEntry.Text,
            Website = string.IsNullOrWhiteSpace(PublisherWebsiteEntry.Text) ? null : PublisherWebsiteEntry.Text,
            ContactEmail = string.IsNullOrWhiteSpace(PublisherEmailEntry.Text) ? null : PublisherEmailEntry.Text,
            IsActive = true
        };

        SavePublisherButton.IsEnabled = false;
        try
        {
            if (_editingPublisherId.HasValue)
            {
                Result result = await Task.Run(() => _publisherService.UpdatePublisher(dto));
                StatusBanner.ShowResult(result, $"تم تحديث بيانات الناشر #{dto.PublisherId} بنجاح.");
                if (result.IsSuccess)
                {
                    ResetPublisherForm();
                    await LoadPublishersDataAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _publisherService.CreatePublisher(dto));
                StatusBanner.ShowResult(result, $"تم تسجيل الناشر بنجاح! (PublisherId = {result.Value}).");
                if (result.IsSuccess)
                {
                    ResetPublisherForm();
                    await LoadPublishersDataAsync();
                }
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            SavePublisherButton.IsEnabled = true;
        }
    }

    private void OnEditPublisherClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: PublisherDTO publisher })
            return;

        _editingPublisherId = publisher.PublisherId;
        PublisherFormTitleLabel.Text = "تعديل بيانات ناشر";
        PublisherEditIdLabel.Text = $"#{publisher.PublisherId}";
        PublisherEditBadge.IsVisible = true;
        SavePublisherButton.Text = "حفظ التعديلات";

        PublisherNameEntry.Text = publisher.PublisherName;
        PublisherCountryEntry.Text = publisher.Country ?? string.Empty;
        PublisherEstYearEntry.Text = publisher.EstablishmentYear?.ToString() ?? string.Empty;
        PublisherEmailEntry.Text = publisher.ContactEmail ?? string.Empty;
        PublisherWebsiteEntry.Text = publisher.Website ?? string.Empty;
        PublisherAddressEntry.Text = publisher.Address ?? string.Empty;
    }

    private async void OnTogglePublisherStatusClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: PublisherDTO publisher })
            return;

        bool targetStatus = !publisher.IsActive;
        try
        {
            Result result = await Task.Run(() => _publisherService.ChangePublisherStatus(publisher.PublisherId, targetStatus));
            StatusBanner.ShowResult(result, $"تم تغيير حالة الناشر #{publisher.PublisherId} إلى {(targetStatus ? "نشط" : "معطّل")}.");
            if (result.IsSuccess)
            {
                await LoadPublishersDataAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnShowPublisherEditionsClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: PublisherDTO publisher })
            return;

        try
        {
            Result<IEnumerable<BookPrintDetailsSnapshotDTO>> result =
                await Task.Run(() => _bookPrintService.GetEditionsByPublisherId(publisher.PublisherId, activeWorksOnly: false));

            if (result.IsFailure)
            {
                StatusBanner.ShowError(result.ErrorCode, result.ErrorMessage);
                return;
            }

            List<BookPrintDetailsSnapshotDTO> items = result.Value?.ToList() ?? [];
            PublisherEditionsHeaderLabel.Text = $"طبعات الناشر #{publisher.PublisherId} — {publisher.PublisherName} ({items.Count})";
            PublisherEditionsBodyLabel.Text = items.Count == 0
                ? "لا توجد طبعات مرتبطة بهذا الناشر حالياً."
                : string.Join("  •  ", items.Select(b => $"#{b.BookPrintId} {b.Title} [{b.EditionName ?? "قياسية"}]"));

            PublisherEditionsBox.IsVisible = true;
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void OnFillSamplePublisherClicked(object? sender, EventArgs e)
    {
        int code = Random.Shared.Next(100, 999);
        PublisherNameEntry.Text = $"دار كودكس للنشر العلمي {code}";
        PublisherCountryEntry.Text = "السعودية";
        PublisherEstYearEntry.Text = "2010";
        PublisherEmailEntry.Text = $"publish.{code}@codexbooks.com";
        PublisherWebsiteEntry.Text = $"https://codexbooks-{code}.com";
        PublisherAddressEntry.Text = "الرياض - طريق الملك فهد";
        StatusBanner.ShowInfo("تمت تعبئة بيانات ناشر تجريبي.");
    }

    private void OnResetPublisherFormClicked(object? sender, EventArgs e)
    {
        ResetPublisherForm();
        StatusBanner.Clear();
    }

    private void ResetPublisherForm()
    {
        _editingPublisherId = null;
        PublisherFormTitleLabel.Text = "تسجيل ناشر جديد";
        PublisherEditBadge.IsVisible = false;
        SavePublisherButton.Text = "إنشاء الناشر";

        PublisherNameEntry.Text = string.Empty;
        PublisherCountryEntry.Text = string.Empty;
        PublisherEstYearEntry.Text = string.Empty;
        PublisherEmailEntry.Text = string.Empty;
        PublisherWebsiteEntry.Text = string.Empty;
        PublisherAddressEntry.Text = string.Empty;
    }
}
