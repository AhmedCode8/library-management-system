using LibraryManagementSystem.Business.Contracts;

namespace LibraryManagementSystem.MauiUI.Views;

public partial class DashboardPage : ContentPage
{
    private readonly IMemberTypeService _memberTypeService;
    private readonly IMemberService _memberService;
    private readonly IWorkService _workService;
    private readonly IAuthorService _authorService;
    private readonly IBookElecService _bookElecService;
    private readonly IJournalService _journalService;
    private readonly IArticleService _articleService;
    private readonly IPublisherService _publisherService;
    private readonly IBookPrintService _bookPrintService;
    private readonly IPhysicalItemService _physicalItemService;

    public DashboardPage(
        IMemberTypeService memberTypeService,
        IMemberService memberService,
        IWorkService workService,
        IAuthorService authorService,
        IBookElecService bookElecService,
        IJournalService journalService,
        IArticleService articleService,
        IPublisherService publisherService,
        IBookPrintService bookPrintService,
        IPhysicalItemService physicalItemService)
    {
        InitializeComponent();

        _memberTypeService = memberTypeService;
        _memberService = memberService;
        _workService = workService;
        _authorService = authorService;
        _bookElecService = bookElecService;
        _journalService = journalService;
        _articleService = articleService;
        _publisherService = publisherService;
        _bookPrintService = bookPrintService;
        _physicalItemService = physicalItemService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadStatsAsync();
    }

    private async void OnRefreshStatsClicked(object? sender, EventArgs e)
    {
        await LoadStatsAsync();
    }

    private async void OnNavigateClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: string route })
        {
            await Shell.Current.GoToAsync(route);
        }
    }

    private async Task LoadStatsAsync()
    {
        RefreshStatsButton.IsEnabled = false;
        try
        {
            var stats = await Task.Run(() => (
                MemberTypes: _memberTypeService.GetAllPolicies().Count(),
                Members: _memberService.SearchMembersCatalog(null, null, null).Count(),
                Works: _workService.SearchWorksCatalog().Count(),
                Authors: _authorService.SearchAuthorsCatalog().Count(),
                ElectronicBooks: _bookElecService.SearchElectronicBooksCatalog().Count(),
                Journals: _journalService.GetAllJournals().Count(),
                Articles: _articleService.SearchArticlesCatalog().Count(),
                Publishers: _publisherService.SearchPublishersCatalog().Count(),
                PrintedBooks: _bookPrintService.SearchPrintedBooksCatalog().Count(),
                PhysicalItems: _physicalItemService.SearchPhysicalItemsInventory().Count()
            ));

            MemberTypesCountLabel.Text = stats.MemberTypes.ToString();
            MembersCountLabel.Text = stats.Members.ToString();
            WorksCountLabel.Text = stats.Works.ToString();
            AuthorsCountLabel.Text = stats.Authors.ToString();
            ElectronicBooksCountLabel.Text = stats.ElectronicBooks.ToString();
            JournalsCountLabel.Text = stats.Journals.ToString();
            ArticlesCountLabel.Text = stats.Articles.ToString();
            PublishersCountLabel.Text = stats.Publishers.ToString();
            PrintedBooksCountLabel.Text = stats.PrintedBooks.ToString();
            PhysicalItemsCountLabel.Text = stats.PhysicalItems.ToString();

            StatusBanner.ShowSuccess("تم الاتصال بقاعدة البيانات وتحديث جميع إحصائيات OP-01 إلى OP-09 بنجاح.");
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            RefreshStatsButton.IsEnabled = true;
        }
    }
}
