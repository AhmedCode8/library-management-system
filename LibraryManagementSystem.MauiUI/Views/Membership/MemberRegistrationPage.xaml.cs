using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.MauiUI.Views.Membership;

public partial class MemberRegistrationPage : ContentPage
{
    private readonly IMemberService _memberService;
    private readonly IMemberTypeService _memberTypeService;

    private List<MemberTypeDTO> _policies = [];

    public MemberRegistrationPage(IMemberService memberService, IMemberTypeService memberTypeService)
    {
        InitializeComponent();
        _memberService = memberService;
        _memberTypeService = memberTypeService;

        GenderPicker.ItemsSource = new List<string> { "غير محدد", "Male", "Female" };
        GenderPicker.SelectedIndex = 0;
        ExpiryDatePicker.Date = DateTime.Today.AddYears(1);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDataAsync();
    }

    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var data = await Task.Run(() => (
                Policies: _memberTypeService.GetAllPolicies().ToList(),
                Members: _memberService.SearchMembersCatalog(null, null, null).OrderByDescending(m => m.MemberId).ToList()
            ));

            _policies = data.Policies;
            PolicyPicker.ItemsSource = _policies
                .Select(p => $"#{p.TypeId} — {p.TypeName} (كتب: {p.MaxBooksAllowed} | أيام: {p.LoanDurationDays})")
                .ToList();

            if (_policies.Count > 0 && PolicyPicker.SelectedIndex < 0)
            {
                PolicyPicker.SelectedIndex = 0;
            }

            MembersCollectionView.ItemsSource = data.Members;
            MembersCountLabel.Text = $"الإجمالي: {data.Members.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnRegisterClicked(object? sender, EventArgs e)
    {
        int typeId = PolicyPicker.SelectedIndex >= 0 && PolicyPicker.SelectedIndex < _policies.Count
            ? _policies[PolicyPicker.SelectedIndex].TypeId
            : 0;

        MemberGender? gender = GenderPicker.SelectedIndex switch
        {
            1 => MemberGender.Male,
            2 => MemberGender.Female,
            _ => null
        };

        var dto = new MemberDTO
        {
            UniversityId = UniversityIdEntry.Text ?? string.Empty,
            FullName = FullNameEntry.Text ?? string.Empty,
            Email = EmailEntry.Text ?? string.Empty,
            PhoneNumber = string.IsNullOrWhiteSpace(PhoneEntry.Text) ? null : PhoneEntry.Text,
            Address = string.IsNullOrWhiteSpace(AddressEntry.Text) ? null : AddressEntry.Text,
            Gender = gender,
            TypeId = typeId,
            ExpiryDate = ExpiryDatePicker.Date ?? DateTime.Today.AddYears(1)
        };

        RegisterButton.IsEnabled = false;
        try
        {
            Result<int> result = await Task.Run(() => _memberService.RegisterNewMember(dto));
            StatusBanner.ShowResult(result, $"تم تسجيل العضو بنجاح! المعرّف المُنشأ (MemberId = {result.Value}).");

            if (result.IsSuccess)
            {
                ClearForm();
                await LoadDataAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            RegisterButton.IsEnabled = true;
        }
    }

    private void OnFillSampleClicked(object? sender, EventArgs e)
    {
        string suffix = Random.Shared.Next(1000, 9999).ToString();
        UniversityIdEntry.Text = $"UNI-2026-{suffix}";
        FullNameEntry.Text = $"طالب تجريبي {suffix}";
        EmailEntry.Text = $"member.{suffix}@codexacademy.edu";
        PhoneEntry.Text = $"050123{suffix}";
        AddressEntry.Text = "الرياض - الحي الجامعي";
        GenderPicker.SelectedIndex = 1;
        ExpiryDatePicker.Date = DateTime.Today.AddYears(1);

        if (_policies.Count > 0 && PolicyPicker.SelectedIndex < 0)
        {
            PolicyPicker.SelectedIndex = 0;
        }

        StatusBanner.ShowInfo("تمت تعبئة بيانات تجريبية جاهزة — اضغط 'تسجيل العضو (OP-01)' للاختبار.");
    }

    private void OnClearFormClicked(object? sender, EventArgs e)
    {
        ClearForm();
        StatusBanner.Clear();
    }

    private void ClearForm()
    {
        UniversityIdEntry.Text = string.Empty;
        FullNameEntry.Text = string.Empty;
        EmailEntry.Text = string.Empty;
        PhoneEntry.Text = string.Empty;
        AddressEntry.Text = string.Empty;
        GenderPicker.SelectedIndex = 0;
        ExpiryDatePicker.Date = DateTime.Today.AddYears(1);
    }
}
