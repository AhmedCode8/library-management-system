using LibraryManagementSystem.Business.Contracts;

namespace LibraryManagementSystem.MauiUI.Views;

public partial class DashboardPage : ContentPage
{
    private readonly IMemberTypeService _memberTypeService;
    private readonly IMemberService _memberService;
    private readonly IWorkService _workService;
    private readonly IAuthorService _authorService;
    private readonly IBookElecService _bookElecService;

    public DashboardPage(
        IMemberTypeService memberTypeService,
        IMemberService memberService,
        IWorkService workService,
        IAuthorService authorService,
        IBookElecService bookElecService)
    {
        InitializeComponent();

        _memberTypeService = memberTypeService;
        _memberService = memberService;
        _workService = workService;
        _authorService = authorService;
        _bookElecService = bookElecService;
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
                ElectronicBooks: _bookElecService.SearchElectronicBooksCatalog().Count()
            ));

            MemberTypesCountLabel.Text = stats.MemberTypes.ToString();
            MembersCountLabel.Text = stats.Members.ToString();
            WorksCountLabel.Text = stats.Works.ToString();
            AuthorsCountLabel.Text = stats.Authors.ToString();
            ElectronicBooksCountLabel.Text = stats.ElectronicBooks.ToString();

            StatusBanner.ShowSuccess("تم الاتصال بقاعدة البيانات وتحديث الإحصائيات بنجاح.");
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
