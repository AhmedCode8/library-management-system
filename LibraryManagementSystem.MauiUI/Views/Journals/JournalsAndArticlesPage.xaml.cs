using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.MauiUI.Views.Journals;

public partial class JournalsAndArticlesPage : ContentPage
{
    private readonly IJournalService _journalService;
    private readonly IArticleService _articleService;
    private readonly IWorkService _workService;

    private List<WorkDTO> _works = [];
    private List<JournalDTO> _journals = [];
    private int? _editingArticleId;
    private int _editingArticleWorkId;
    private int? _editingJournalId;

    public JournalsAndArticlesPage(
        IJournalService journalService,
        IArticleService articleService,
        IWorkService workService)
    {
        InitializeComponent();
        _journalService = journalService;
        _articleService = articleService;
        _workService = workService;

        FilterArticleWorkActivePicker.ItemsSource = new List<string> { "كل الحالات", "نشط فقط", "غير نشط" };
        FilterArticleWorkActivePicker.SelectedIndex = 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAllDataAsync();
    }

    private void OnShowArticlesTabClicked(object? sender, EventArgs e)
    {
        ArticlesSection.IsVisible = true;
        JournalsSection.IsVisible = false;
        TabArticlesButton.Style = (Style)Application.Current!.Resources["PrimaryButton"];
        TabJournalsButton.Style = (Style)Application.Current!.Resources["SecondaryButton"];
    }

    private void OnShowJournalsTabClicked(object? sender, EventArgs e)
    {
        ArticlesSection.IsVisible = false;
        JournalsSection.IsVisible = true;
        TabArticlesButton.Style = (Style)Application.Current!.Resources["SecondaryButton"];
        TabJournalsButton.Style = (Style)Application.Current!.Resources["PrimaryButton"];
    }

    private async void OnRefreshAllClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await RefreshAllDataAsync();
    }

    private async void OnOnlyArticleWorksChanged(object? sender, CheckedChangedEventArgs e)
    {
        await LoadWorksDropdownAsync(_editingArticleId.HasValue ? _editingArticleWorkId : null);
    }

    private async Task RefreshAllDataAsync()
    {
        await LoadJournalsListAsync();
        await LoadWorksDropdownAsync(_editingArticleId.HasValue ? _editingArticleWorkId : null);
        await SearchArticlesAsync();
    }

    private async Task LoadJournalsListAsync(int? selectJournalId = null)
    {
        try
        {
            _journals = await Task.Run(() =>
                _journalService.GetAllJournals().OrderByDescending(j => j.JournalId).ToList());

            ArticleJournalPicker.ItemsSource = _journals
                .Select(j => $"#{j.JournalId} — {j.JournalName}" + (string.IsNullOrWhiteSpace(j.Issn) ? "" : $" ({j.Issn})"))
                .ToList();

            if (selectJournalId.HasValue)
            {
                ArticleJournalPicker.SelectedIndex = _journals.FindIndex(j => j.JournalId == selectJournalId.Value);
            }
            else if (_journals.Count > 0 && ArticleJournalPicker.SelectedIndex < 0)
            {
                ArticleJournalPicker.SelectedIndex = 0;
            }

            var filterItems = new List<string> { "كل المجلات" };
            filterItems.AddRange(_journals.Select(j => $"#{j.JournalId} — {j.JournalName}"));
            FilterJournalPicker.ItemsSource = filterItems;
            if (FilterJournalPicker.SelectedIndex < 0)
            {
                FilterJournalPicker.SelectedIndex = 0;
            }

            JournalsCollectionView.ItemsSource = _journals;
            JournalsCountLabel.Text = $"الإجمالي: {_journals.Count}";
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
            WorkContentType? typeFilter = OnlyArticleWorksCheckBox.IsChecked ? WorkContentType.Article : null;
            _works = await Task.Run(() =>
                _workService.SearchWorksCatalog(contentType: typeFilter)
                    .OrderByDescending(w => w.WorkId)
                    .ToList());

            ArticleWorkPicker.ItemsSource = _works
                .Select(w => $"#{w.WorkId} — {w.Title} ({w.ContentType})" + (w.IsActive ? "" : " [غير نشط]"))
                .ToList();

            if (selectWorkId.HasValue)
            {
                ArticleWorkPicker.SelectedIndex = _works.FindIndex(w => w.WorkId == selectWorkId.Value);
            }
            else if (_works.Count > 0 && ArticleWorkPicker.SelectedIndex < 0)
            {
                ArticleWorkPicker.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    // =========================================================================
    // TAB 1: OP-06 Academic Articles (IArticleService)
    // =========================================================================

    private async void OnSearchArticlesClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await SearchArticlesAsync();
    }

    private async Task SearchArticlesAsync()
    {
        try
        {
            string? searchTerm = string.IsNullOrWhiteSpace(ArticleSearchEntry.Text) ? null : ArticleSearchEntry.Text.Trim();
            int? journalId = FilterJournalPicker.SelectedIndex > 0 && FilterJournalPicker.SelectedIndex - 1 < _journals.Count
                ? _journals[FilterJournalPicker.SelectedIndex - 1].JournalId
                : null;
            bool? isWorkActive = FilterArticleWorkActivePicker.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            List<ArticleDetailsSnapshotDTO> articles = await Task.Run(() =>
                _articleService.SearchArticlesCatalog(searchTerm, journalId, isWorkActive)
                    .OrderByDescending(a => a.ArticleId)
                    .ToList());

            ArticlesCollectionView.ItemsSource = articles;
            ArticlesCountLabel.Text = $"الإجمالي: {articles.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSaveArticleClicked(object? sender, EventArgs e)
    {
        int workId = ArticleWorkPicker.SelectedIndex >= 0 && ArticleWorkPicker.SelectedIndex < _works.Count
            ? _works[ArticleWorkPicker.SelectedIndex].WorkId
            : _editingArticleWorkId;

        int journalId = ArticleJournalPicker.SelectedIndex >= 0 && ArticleJournalPicker.SelectedIndex < _journals.Count
            ? _journals[ArticleJournalPicker.SelectedIndex].JournalId
            : 0;

        int? volume = null;
        if (!string.IsNullOrWhiteSpace(ArticleVolumeEntry.Text))
        {
            if (!int.TryParse(ArticleVolumeEntry.Text.Trim(), out int parsedVol))
            {
                StatusBanner.ShowError("ERR_UI_PARSE", "رقم المجلد (Volume) يجب أن يكون عدداً صحيحاً.");
                return;
            }
            volume = parsedVol;
        }

        int? issue = null;
        if (!string.IsNullOrWhiteSpace(ArticleIssueEntry.Text))
        {
            if (!int.TryParse(ArticleIssueEntry.Text.Trim(), out int parsedIssue))
            {
                StatusBanner.ShowError("ERR_UI_PARSE", "رقم العدد (Issue) يجب أن يكون عدداً صحيحاً.");
                return;
            }
            issue = parsedIssue;
        }

        var dto = new ArticleDTO
        {
            ArticleId = _editingArticleId ?? 0,
            WorkId = workId,
            JournalId = journalId,
            Volume = volume,
            Issue = issue,
            PagesRange = string.IsNullOrWhiteSpace(ArticlePagesRangeEntry.Text) ? null : ArticlePagesRangeEntry.Text
        };

        SaveArticleButton.IsEnabled = false;
        try
        {
            if (_editingArticleId.HasValue)
            {
                Result result = await Task.Run(() => _articleService.UpdateArticle(dto));
                StatusBanner.ShowResult(result, $"تم تحديث المقال العلمي #{dto.ArticleId} بنجاح.");
                if (result.IsSuccess)
                {
                    ResetArticleForm();
                    await SearchArticlesAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _articleService.CreateArticle(dto));
                StatusBanner.ShowResult(result, $"تم تسجيل المقال العلمي بنجاح! (ArticleId = {result.Value}).");
                if (result.IsSuccess)
                {
                    ResetArticleForm();
                    await SearchArticlesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            SaveArticleButton.IsEnabled = true;
        }
    }

    private async void OnEditArticleClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: ArticleDetailsSnapshotDTO article })
            return;

        _editingArticleId = article.ArticleId;
        _editingArticleWorkId = article.WorkId;

        ArticleFormTitleLabel.Text = "تعديل مقال علمي";
        ArticleEditIdLabel.Text = $"#{article.ArticleId}";
        ArticleEditBadge.IsVisible = true;
        SaveArticleButton.Text = "حفظ التعديلات";

        ArticleVolumeEntry.Text = article.Volume?.ToString() ?? string.Empty;
        ArticleIssueEntry.Text = article.Issue?.ToString() ?? string.Empty;
        ArticlePagesRangeEntry.Text = article.PagesRange ?? string.Empty;

        await LoadWorksDropdownAsync(article.WorkId);
        ArticleJournalPicker.SelectedIndex = _journals.FindIndex(j => j.JournalId == article.JournalId);
    }

    private async void OnDeleteArticleClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: ArticleDetailsSnapshotDTO article })
            return;

        bool confirm = await DisplayAlertAsync(
            "تأكيد الحذف",
            $"هل تريد حذف المقال العلمي #{article.ArticleId} ({article.Title})؟",
            "نعم، حذف",
            "إلغاء");

        if (!confirm)
            return;

        try
        {
            Result result = await Task.Run(() => _articleService.DeleteArticle(article.ArticleId));
            StatusBanner.ShowResult(result, $"تم حذف المقال العلمي #{article.ArticleId} بنجاح.");
            if (result.IsSuccess)
            {
                if (_editingArticleId == article.ArticleId)
                    ResetArticleForm();

                await SearchArticlesAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void OnFillSampleArticleClicked(object? sender, EventArgs e)
    {
        ArticleVolumeEntry.Text = Random.Shared.Next(1, 25).ToString();
        ArticleIssueEntry.Text = Random.Shared.Next(1, 12).ToString();
        int startPage = Random.Shared.Next(1, 120);
        ArticlePagesRangeEntry.Text = $"{startPage}-{startPage + 14}";

        if (_works.Count > 0 && ArticleWorkPicker.SelectedIndex < 0)
            ArticleWorkPicker.SelectedIndex = 0;

        if (_journals.Count > 0 && ArticleJournalPicker.SelectedIndex < 0)
            ArticleJournalPicker.SelectedIndex = 0;

        StatusBanner.ShowInfo("تمت تعبئة بيانات مقال علمي تجريبي لاختبار OP-06 (تأكد أن العمل المختار له مؤلف مسند في OP-04).");
    }

    private void OnResetArticleFormClicked(object? sender, EventArgs e)
    {
        ResetArticleForm();
        StatusBanner.Clear();
    }

    private void ResetArticleForm()
    {
        _editingArticleId = null;
        _editingArticleWorkId = 0;
        ArticleFormTitleLabel.Text = "تسجيل مقال علمي جديد (OP-06)";
        ArticleEditBadge.IsVisible = false;
        SaveArticleButton.Text = "تسجيل المقال (OP-06)";

        ArticleVolumeEntry.Text = string.Empty;
        ArticleIssueEntry.Text = string.Empty;
        ArticlePagesRangeEntry.Text = string.Empty;
    }

    // =========================================================================
    // TAB 2: Academic Journals (IJournalService)
    // =========================================================================

    private async void OnSearchJournalsClicked(object? sender, EventArgs e)
    {
        try
        {
            string? term = string.IsNullOrWhiteSpace(JournalSearchEntry.Text) ? null : JournalSearchEntry.Text.Trim();
            List<JournalDTO> results = await Task.Run(() =>
                _journalService.SearchJournals(term).OrderByDescending(j => j.JournalId).ToList());

            JournalsCollectionView.ItemsSource = results;
            JournalsCountLabel.Text = $"النتائج: {results.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSaveJournalClicked(object? sender, EventArgs e)
    {
        var dto = new JournalDTO
        {
            JournalId = _editingJournalId ?? 0,
            JournalName = JournalNameEntry.Text ?? string.Empty,
            Issn = string.IsNullOrWhiteSpace(JournalIssnEntry.Text) ? null : JournalIssnEntry.Text
        };

        SaveJournalButton.IsEnabled = false;
        try
        {
            if (_editingJournalId.HasValue)
            {
                Result result = await Task.Run(() => _journalService.UpdateJournal(dto));
                StatusBanner.ShowResult(result, $"تم تحديث المجلة العلمية #{dto.JournalId} بنجاح.");
                if (result.IsSuccess)
                {
                    ResetJournalForm();
                    await LoadJournalsListAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _journalService.CreateJournal(dto));
                StatusBanner.ShowResult(result, $"تم إنشاء المجلة العلمية بنجاح! (JournalId = {result.Value}).");
                if (result.IsSuccess)
                {
                    ResetJournalForm();
                    await LoadJournalsListAsync();
                }
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            SaveJournalButton.IsEnabled = true;
        }
    }

    private void OnEditJournalClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: JournalDTO journal })
            return;

        _editingJournalId = journal.JournalId;
        JournalFormTitleLabel.Text = "تعديل مجلة علمية";
        JournalEditIdLabel.Text = $"#{journal.JournalId}";
        JournalEditBadge.IsVisible = true;
        SaveJournalButton.Text = "حفظ التعديلات";

        JournalNameEntry.Text = journal.JournalName;
        JournalIssnEntry.Text = journal.Issn ?? string.Empty;
    }

    private async void OnDeleteJournalClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: JournalDTO journal })
            return;

        bool confirm = await DisplayAlertAsync(
            "تأكيد الحذف",
            $"هل تريد حذف المجلة '{journal.JournalName}' (#{journal.JournalId})؟",
            "نعم، حذف",
            "إلغاء");

        if (!confirm)
            return;

        try
        {
            Result result = await Task.Run(() => _journalService.DeleteJournal(journal.JournalId));
            StatusBanner.ShowResult(result, $"تم حذف المجلة #{journal.JournalId} بنجاح.");
            if (result.IsSuccess)
            {
                if (_editingJournalId == journal.JournalId)
                    ResetJournalForm();

                await LoadJournalsListAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnShowJournalArticlesClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: JournalDTO journal })
            return;

        try
        {
            Result<IEnumerable<ArticleDetailsSnapshotDTO>> result =
                await Task.Run(() => _articleService.GetArticlesByJournalId(journal.JournalId, activeWorksOnly: false));

            if (result.IsFailure)
            {
                StatusBanner.ShowError(result.ErrorCode, result.ErrorMessage);
                return;
            }

            List<ArticleDetailsSnapshotDTO> items = result.Value?.ToList() ?? [];
            JournalArticlesHeaderLabel.Text = $"مقالات المجلة #{journal.JournalId} — {journal.JournalName} ({items.Count})";
            JournalArticlesBodyLabel.Text = items.Count == 0
                ? "لا توجد مقالات مرتبطة بهذه المجلة حالياً."
                : string.Join("  •  ", items.Select(a => $"#{a.ArticleId} {a.Title} (Vol.{a.Volume?.ToString() ?? "-"})"));

            JournalArticlesPreviewBox.IsVisible = true;
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void OnFillSampleJournalClicked(object? sender, EventArgs e)
    {
        int p1 = Random.Shared.Next(1000, 9999);
        int p2 = Random.Shared.Next(1000, 9999);
        JournalNameEntry.Text = $"مجلة Codex للهندسة والعلوم {p1}";
        JournalIssnEntry.Text = $"{p1}-{p2}";
        StatusBanner.ShowInfo("تمت تعبئة بيانات مجلة علمية تجريبية.");
    }

    private void OnResetJournalFormClicked(object? sender, EventArgs e)
    {
        ResetJournalForm();
        StatusBanner.Clear();
    }

    private void ResetJournalForm()
    {
        _editingJournalId = null;
        JournalFormTitleLabel.Text = "إضافة مجلة علمية جديدة";
        JournalEditBadge.IsVisible = false;
        SaveJournalButton.Text = "إنشاء المجلة";

        JournalNameEntry.Text = string.Empty;
        JournalIssnEntry.Text = string.Empty;
    }
}
