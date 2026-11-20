using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.MauiUI.Views.Cataloging;

public partial class AuthorsAndContributorsPage : ContentPage
{
    private readonly IAuthorService _authorService;
    private readonly IWorkService _workService;
    private readonly IWorkAuthorService _workAuthorService;

    private List<WorkDTO> _works = [];
    private List<AuthorDTO> _authors = [];
    private List<string> _quickRoles = [];
    private int? _editingAuthorId;

    public AuthorsAndContributorsPage(
        IAuthorService authorService,
        IWorkService workService,
        IWorkAuthorService workAuthorService)
    {
        InitializeComponent();
        _authorService = authorService;
        _workService = workService;
        _workAuthorService = workAuthorService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAllDataAsync();
    }

    private void OnShowContributorsTabClicked(object? sender, EventArgs e)
    {
        ContributorsSection.IsVisible = true;
        AuthorsSection.IsVisible = false;
        TabContributorsButton.Style = (Style)Application.Current!.Resources["PrimaryButton"];
        TabAuthorsButton.Style = (Style)Application.Current!.Resources["SecondaryButton"];
    }

    private void OnShowAuthorsTabClicked(object? sender, EventArgs e)
    {
        ContributorsSection.IsVisible = false;
        AuthorsSection.IsVisible = true;
        TabContributorsButton.Style = (Style)Application.Current!.Resources["SecondaryButton"];
        TabAuthorsButton.Style = (Style)Application.Current!.Resources["PrimaryButton"];
    }

    private async void OnRefreshAllClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await RefreshAllDataAsync();
    }

    private async Task RefreshAllDataAsync()
    {
        try
        {
            int? previouslySelectedWorkId = GetSelectedWorkId();

            var data = await Task.Run(() => (
                Works: _workService.SearchWorksCatalog().OrderByDescending(w => w.WorkId).ToList(),
                Authors: _authorService.SearchAuthorsCatalog().OrderByDescending(a => a.AuthorId).ToList(),
                DistinctRoles: _workAuthorService.GetDistinctRolesLookup().ToList()
            ));

            _works = data.Works;
            _authors = data.Authors;

            AssignWorkPicker.ItemsSource = _works
                .Select(w => $"#{w.WorkId} — {w.Title} ({w.ContentType})")
                .ToList();

            if (_works.Count > 0)
            {
                int idx = previouslySelectedWorkId.HasValue
                    ? _works.FindIndex(w => w.WorkId == previouslySelectedWorkId.Value)
                    : 0;
                AssignWorkPicker.SelectedIndex = idx >= 0 ? idx : 0;
            }

            AssignAuthorPicker.ItemsSource = _authors
                .Select(a => $"#{a.AuthorId} — {a.FullName}" + (a.IsActive ? "" : " [معطل]"))
                .ToList();

            if (_authors.Count > 0 && AssignAuthorPicker.SelectedIndex < 0)
            {
                AssignAuthorPicker.SelectedIndex = 0;
            }

            var defaultRoles = new[] { "Author", "Co-Author", "Editor", "Translator", "Reviewer" };
            _quickRoles = data.DistinctRoles
                .Concat(defaultRoles)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            QuickRolePicker.ItemsSource = _quickRoles;

            AuthorsCollectionView.ItemsSource = _authors;
            AuthorsCountLabel.Text = $"الإجمالي: {_authors.Count}";

            await LoadSelectedWorkContributorsAsync();
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private int? GetSelectedWorkId()
    {
        return AssignWorkPicker.SelectedIndex >= 0 && AssignWorkPicker.SelectedIndex < _works.Count
            ? _works[AssignWorkPicker.SelectedIndex].WorkId
            : null;
    }

    private async void OnAssignWorkChanged(object? sender, EventArgs e)
    {
        await LoadSelectedWorkContributorsAsync();
    }

    private void OnQuickRolePicked(object? sender, EventArgs e)
    {
        if (QuickRolePicker.SelectedIndex >= 0 && QuickRolePicker.SelectedIndex < _quickRoles.Count)
        {
            RoleEntry.Text = _quickRoles[QuickRolePicker.SelectedIndex];
        }
    }

    private async Task LoadSelectedWorkContributorsAsync()
    {
        int? workId = GetSelectedWorkId();
        if (!workId.HasValue)
        {
            WorkContributorsTitleLabel.Text = "مساهمو العمل المحدد";
            WorkContributorsCountLabel.Text = string.Empty;
            WorkContributorsCollectionView.ItemsSource = Array.Empty<WorkContributorSnapshotDTO>();
            return;
        }

        WorkDTO selectedWork = _works[AssignWorkPicker.SelectedIndex];
        WorkContributorsTitleLabel.Text = $"مساهمو العمل #{selectedWork.WorkId} — {selectedWork.Title}";

        try
        {
            Result<IEnumerable<WorkContributorSnapshotDTO>> result =
                await Task.Run(() => _workAuthorService.GetWorkContributors(workId.Value));

            if (result.IsSuccess && result.Value is not null)
            {
                List<WorkContributorSnapshotDTO> list = result.Value.ToList();
                WorkContributorsCollectionView.ItemsSource = list;
                WorkContributorsCountLabel.Text = $"المساهمون: {list.Count}";
            }
            else
            {
                WorkContributorsCollectionView.ItemsSource = Array.Empty<WorkContributorSnapshotDTO>();
                StatusBanner.ShowError(result.ErrorCode, result.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnAssignContributorClicked(object? sender, EventArgs e)
    {
        int? workId = GetSelectedWorkId();
        int authorId = AssignAuthorPicker.SelectedIndex >= 0 && AssignAuthorPicker.SelectedIndex < _authors.Count
            ? _authors[AssignAuthorPicker.SelectedIndex].AuthorId
            : 0;

        var dto = new WorkAuthorDTO
        {
            WorkId = workId ?? 0,
            AuthorId = authorId,
            Role = RoleEntry.Text ?? string.Empty
        };

        AssignButton.IsEnabled = false;
        try
        {
            Result result = await Task.Run(() => _workAuthorService.AssignContributor(dto));
            StatusBanner.ShowResult(result, $"تم إسناد المؤلف #{dto.AuthorId} للعمل #{dto.WorkId} بدور '{dto.Role}' بنجاح.");
            if (result.IsSuccess)
            {
                await LoadSelectedWorkContributorsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            AssignButton.IsEnabled = true;
        }
    }

    private async void OnUpdateContributorRoleClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: WorkContributorSnapshotDTO item })
            return;

        string? newRole = await DisplayPromptAsync(
            "تغيير دور المساهم",
            $"أدخل الدور الجديد للمؤلف '{item.AuthorFullName}' (الدور الحالي: {item.Role}):",
            accept: "حفظ",
            cancel: "إلغاء",
            initialValue: item.Role);

        if (newRole is null)
            return;

        try
        {
            Result result = await Task.Run(() =>
                _workAuthorService.UpdateContributorRole(item.WorkId, item.AuthorId, item.Role, newRole));

            StatusBanner.ShowResult(result, $"تم تحديث دور '{item.AuthorFullName}' إلى '{newRole}' بنجاح.");
            if (result.IsSuccess)
            {
                await LoadSelectedWorkContributorsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnRemoveContributorClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: WorkContributorSnapshotDTO item })
            return;

        bool confirm = await DisplayAlertAsync(
            "تأكيد الإزالة",
            $"هل تريد إزالة '{item.AuthorFullName}' بدور '{item.Role}' من العمل #{item.WorkId}؟",
            "نعم، إزالة",
            "إلغاء");

        if (!confirm)
            return;

        try
        {
            Result result = await Task.Run(() =>
                _workAuthorService.RemoveContributor(item.WorkId, item.AuthorId, item.Role));

            StatusBanner.ShowResult(result, $"تمت إزالة المساهم '{item.AuthorFullName}' من العمل #{item.WorkId}.");
            if (result.IsSuccess)
            {
                await LoadSelectedWorkContributorsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    // =========================================================================
    // TAB 2: Authors Management (IAuthorService)
    // =========================================================================

    private async void OnSearchAuthorsClicked(object? sender, EventArgs e)
    {
        try
        {
            string? term = string.IsNullOrWhiteSpace(AuthorSearchEntry.Text) ? null : AuthorSearchEntry.Text.Trim();
            List<AuthorDTO> list = await Task.Run(() =>
                _authorService.SearchAuthorsCatalog(term).OrderByDescending(a => a.AuthorId).ToList());

            AuthorsCollectionView.ItemsSource = list;
            AuthorsCountLabel.Text = $"النتائج: {list.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSaveAuthorClicked(object? sender, EventArgs e)
    {
        var dto = new AuthorDTO
        {
            AuthorId = _editingAuthorId ?? 0,
            FullName = AuthorNameEntry.Text ?? string.Empty,
            Nationality = string.IsNullOrWhiteSpace(AuthorNationalityEntry.Text) ? null : AuthorNationalityEntry.Text,
            Bio = string.IsNullOrWhiteSpace(AuthorBioEditor.Text) ? null : AuthorBioEditor.Text,
            IsActive = true
        };

        SaveAuthorButton.IsEnabled = false;
        try
        {
            if (_editingAuthorId.HasValue)
            {
                Result result = await Task.Run(() => _authorService.UpdateAuthor(dto));
                StatusBanner.ShowResult(result, $"تم تحديث بيانات المؤلف #{dto.AuthorId} بنجاح.");
                if (result.IsSuccess)
                {
                    ResetAuthorForm();
                    await RefreshAllDataAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _authorService.CreateAuthor(dto));
                StatusBanner.ShowResult(result, $"تم تسجيل المؤلف بنجاح! (AuthorId = {result.Value}).");
                if (result.IsSuccess)
                {
                    ResetAuthorForm();
                    await RefreshAllDataAsync();
                }
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            SaveAuthorButton.IsEnabled = true;
        }
    }

    private void OnEditAuthorClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: AuthorDTO author })
            return;

        _editingAuthorId = author.AuthorId;
        AuthorFormTitleLabel.Text = "تعديل بيانات مؤلف";
        AuthorEditIdLabel.Text = $"#{author.AuthorId}";
        AuthorEditBadge.IsVisible = true;
        SaveAuthorButton.Text = "حفظ التعديلات";

        AuthorNameEntry.Text = author.FullName;
        AuthorNationalityEntry.Text = author.Nationality ?? string.Empty;
        AuthorBioEditor.Text = author.Bio ?? string.Empty;
    }

    private async void OnToggleAuthorStatusClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: AuthorDTO author })
            return;

        bool targetStatus = !author.IsActive;
        try
        {
            Result result = await Task.Run(() => _authorService.ChangeAuthorStatus(author.AuthorId, targetStatus));
            StatusBanner.ShowResult(result, $"تم تغيير حالة المؤلف #{author.AuthorId} إلى {(targetStatus ? "نشط" : "معطل")}.");
            if (result.IsSuccess)
            {
                await RefreshAllDataAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnShowAuthorWorksClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: AuthorDTO author })
            return;

        try
        {
            Result<IEnumerable<AuthorWorkSnapshotDTO>> result =
                await Task.Run(() => _workAuthorService.GetAuthorWorks(author.AuthorId, activeWorksOnly: false));

            if (result.IsFailure)
            {
                StatusBanner.ShowError(result.ErrorCode, result.ErrorMessage);
                return;
            }

            List<AuthorWorkSnapshotDTO> works = result.Value?.ToList() ?? [];
            AuthorWorksHeaderLabel.Text = $"الأعمال المسندة للمؤلف #{author.AuthorId} — {author.FullName} ({works.Count})";
            AuthorWorksBodyLabel.Text = works.Count == 0
                ? "لا توجد أعمال مسندة لهذا المؤلف حالياً."
                : string.Join("  •  ", works.Select(w => $"#{w.WorkId} {w.Title} [{w.Role}]"));

            AuthorWorksBox.IsVisible = true;
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void OnFillSampleAuthorClicked(object? sender, EventArgs e)
    {
        int code = Random.Shared.Next(100, 999);
        AuthorNameEntry.Text = $"د. خالد العتيبي {code}";
        AuthorNationalityEntry.Text = "سعودي";
        AuthorBioEditor.Text = "أكاديمي وباحث في هندسة البرمجيات وقواعد البيانات.";
        StatusBanner.ShowInfo("تمت تعبئة بيانات مؤلف تجريبي.");
    }

    private void OnResetAuthorFormClicked(object? sender, EventArgs e)
    {
        ResetAuthorForm();
        StatusBanner.Clear();
    }

    private void ResetAuthorForm()
    {
        _editingAuthorId = null;
        AuthorFormTitleLabel.Text = "تسجيل مؤلف جديد";
        AuthorEditBadge.IsVisible = false;
        SaveAuthorButton.Text = "إنشاء المؤلف";

        AuthorNameEntry.Text = string.Empty;
        AuthorNationalityEntry.Text = string.Empty;
        AuthorBioEditor.Text = string.Empty;
    }
}
