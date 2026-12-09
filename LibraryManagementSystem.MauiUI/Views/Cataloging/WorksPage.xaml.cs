using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.MauiUI.Views.Cataloging;

public partial class WorksPage : ContentPage
{
    private readonly IWorkService _workService;

    private static readonly List<WorkContentType> ContentTypes =
    [
        WorkContentType.BookPrint,
        WorkContentType.BookElec,
        WorkContentType.Article
    ];

    private List<(int WorkId, string Title, WorkContentType ContentType)> _eligibleParents = [];
    private int? _editingWorkId;

    public WorksPage(IWorkService workService)
    {
        InitializeComponent();
        _workService = workService;

        ContentTypePicker.ItemsSource = ContentTypes.Select(c => c.ToString()).ToList();
        ContentTypePicker.SelectedIndex = 0;

        FilterContentTypePicker.ItemsSource = new List<string> { "كل الأنواع", "BookPrint", "BookElec", "Article" };
        FilterContentTypePicker.SelectedIndex = 0;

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
        await LoadEligibleParentsAsync(_editingWorkId);
        await SearchWorksAsync();
    }

    private async Task LoadEligibleParentsAsync(int? excludeWorkId, int? selectedParentId = null)
    {
        try
        {
            _eligibleParents = await Task.Run(() => _workService.GetEligibleParentsLookup(excludeWorkId).ToList());

            var items = new List<string> { "— عمل جذري (بدون أب) —" };
            items.AddRange(_eligibleParents.Select(p => $"#{p.WorkId} — {p.Title} ({p.ContentType})"));
            ParentWorkPicker.ItemsSource = items;

            if (selectedParentId.HasValue)
            {
                int index = _eligibleParents.FindIndex(p => p.WorkId == selectedParentId.Value);
                ParentWorkPicker.SelectedIndex = index >= 0 ? index + 1 : 0;
            }
            else
            {
                ParentWorkPicker.SelectedIndex = 0;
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
        await SearchWorksAsync();
    }

    private async Task SearchWorksAsync()
    {
        try
        {
            string? searchTerm = string.IsNullOrWhiteSpace(SearchEntry.Text) ? null : SearchEntry.Text.Trim();
            WorkContentType? contentType = FilterContentTypePicker.SelectedIndex > 0
                ? ContentTypes[FilterContentTypePicker.SelectedIndex - 1]
                : null;
            bool? isActive = FilterActivePicker.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            List<WorkDTO> works = await Task.Run(() =>
                _workService.SearchWorksCatalog(searchTerm, contentType, isActive)
                    .OrderByDescending(w => w.WorkId)
                    .ToList());

            WorksCollectionView.ItemsSource = works;
            WorksCountLabel.Text = $"الإجمالي: {works.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        int? publicationYear = null;
        if (!string.IsNullOrWhiteSpace(YearEntry.Text))
        {
            if (!int.TryParse(YearEntry.Text.Trim(), out int parsedYear))
            {
                StatusBanner.ShowError("ERR_UI_PARSE", "سنة النشر يجب أن تكون رقماً صحيحاً.");
                return;
            }
            publicationYear = parsedYear;
        }

        WorkContentType contentType = ContentTypePicker.SelectedIndex >= 0
            ? ContentTypes[ContentTypePicker.SelectedIndex]
            : WorkContentType.BookPrint;

        int? parentWorkId = ParentWorkPicker.SelectedIndex > 0 && ParentWorkPicker.SelectedIndex - 1 < _eligibleParents.Count
            ? _eligibleParents[ParentWorkPicker.SelectedIndex - 1].WorkId
            : null;

        var dto = new WorkDTO
        {
            WorkId = _editingWorkId ?? 0,
            Title = TitleEntry.Text ?? string.Empty,
            ContentType = contentType,
            ParentWorkId = parentWorkId,
            PublicationYear = publicationYear,
            Language = string.IsNullOrWhiteSpace(LanguageEntry.Text) ? null : LanguageEntry.Text,
            SubjectClassification = string.IsNullOrWhiteSpace(SubjectEntry.Text) ? null : SubjectEntry.Text,
            DeweyDecimal = string.IsNullOrWhiteSpace(DeweyEntry.Text) ? null : DeweyEntry.Text,
            Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text,
            IsActive = IsActiveSwitch.IsToggled
        };

        SaveButton.IsEnabled = false;
        try
        {
            if (_editingWorkId.HasValue)
            {
                Result result = await Task.Run(() => _workService.UpdateWork(dto));
                StatusBanner.ShowResult(result, $"تم تحديث العمل الفكري #{dto.WorkId} بنجاح.");
                if (result.IsSuccess)
                {
                    await ResetFormAsync();
                    await SearchWorksAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _workService.CreateWork(dto));
                StatusBanner.ShowResult(result, $"تم تسجيل العمل الفكري بنجاح! (WorkId = {result.Value}).");
                if (result.IsSuccess)
                {
                    await ResetFormAsync();
                    await SearchWorksAsync();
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

    private async void OnEditWorkClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: WorkDTO work })
            return;

        _editingWorkId = work.WorkId;
        FormTitleLabel.Text = "تعديل عمل فكري";
        EditingIdLabel.Text = $"#{work.WorkId}";
        EditingBadge.IsVisible = true;
        SaveButton.Text = "حفظ التعديلات";
        DetachParentButton.IsVisible = work.ParentWorkId.HasValue;

        TitleEntry.Text = work.Title;
        ContentTypePicker.SelectedIndex = ContentTypes.IndexOf(work.ContentType);
        YearEntry.Text = work.PublicationYear?.ToString() ?? string.Empty;
        LanguageEntry.Text = work.Language ?? string.Empty;
        SubjectEntry.Text = work.SubjectClassification ?? string.Empty;
        DeweyEntry.Text = work.DeweyDecimal ?? string.Empty;
        DescriptionEditor.Text = work.Description ?? string.Empty;
        IsActiveSwitch.IsToggled = work.IsActive;

        await LoadEligibleParentsAsync(work.WorkId, work.ParentWorkId);
    }

    private async void OnDetachParentClicked(object? sender, EventArgs e)
    {
        if (!_editingWorkId.HasValue)
            return;

        try
        {
            int id = _editingWorkId.Value;
            Result result = await Task.Run(() => _workService.DetachFromParent(id));
            StatusBanner.ShowResult(result, $"تم فك ارتباط العمل #{id} عن العمل الأب بنجاح.");
            if (result.IsSuccess)
            {
                DetachParentButton.IsVisible = false;
                ParentWorkPicker.SelectedIndex = 0;
                await SearchWorksAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnShowBreadcrumbClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: WorkDTO work })
            return;

        try
        {
            var data = await Task.Run(() => (
                Ancestors: _workService.GetWorkAncestorsBreadcrumb(work.WorkId),
                Children: _workService.GetChildWorks(work.WorkId, activeOnly: false)
            ));

            if (data.Ancestors.IsFailure)
            {
                StatusBanner.ShowError(data.Ancestors.ErrorCode, data.Ancestors.ErrorMessage);
                return;
            }

            List<(int WorkId, string Title, int DepthLevel)> chain = data.Ancestors.Value?.ToList() ?? [];
            string pathText = string.Join("  ←  ", chain.Select(a => $"#{a.WorkId} {a.Title}"));
            int childCount = data.Children.IsSuccess && data.Children.Value is not null ? data.Children.Value.Count() : 0;

            BreadcrumbLabel.Text = $"{pathText}   |   الأبناء المباشرون: {childCount}";
            BreadcrumbBox.IsVisible = true;
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void OnFillSampleClicked(object? sender, EventArgs e)
    {
        int code = Random.Shared.Next(100, 999);
        TitleEntry.Text = $"مدخل إلى الخوارزميات وهياكل البيانات {code}";
        ContentTypePicker.SelectedIndex = 1; // BookElec (ready for OP-05 testing too)
        YearEntry.Text = "2026";
        LanguageEntry.Text = "Arabic";
        SubjectEntry.Text = "علوم الحاسب";
        DeweyEntry.Text = $"005.{code}";
        DescriptionEditor.Text = "عمل فكري تجريبي لاختبار OP-03 وربطه لاحقاً بالمؤلفين والكتب الإلكترونية.";
        IsActiveSwitch.IsToggled = true;

        StatusBanner.ShowInfo("تمت تعبئة بيانات عمل فكري تجريبي من نوع BookElec (جاهز أيضاً لاختبار OP-05).");
    }

    private async void OnResetFormClicked(object? sender, EventArgs e)
    {
        await ResetFormAsync();
        StatusBanner.Clear();
    }

    private async Task ResetFormAsync()
    {
        _editingWorkId = null;
        FormTitleLabel.Text = "تسجيل عمل فكري جديد (OP-03)";
        EditingBadge.IsVisible = false;
        DetachParentButton.IsVisible = false;
        SaveButton.Text = "إنشاء العمل (OP-03)";

        TitleEntry.Text = string.Empty;
        ContentTypePicker.SelectedIndex = 0;
        YearEntry.Text = string.Empty;
        LanguageEntry.Text = string.Empty;
        SubjectEntry.Text = string.Empty;
        DeweyEntry.Text = string.Empty;
        DescriptionEditor.Text = string.Empty;
        IsActiveSwitch.IsToggled = true;

        await LoadEligibleParentsAsync(null, null);
    }
}
