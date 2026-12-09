using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.MauiUI.Views.Membership;

public partial class MemberEligibilityPage : ContentPage
{
    private readonly IMemberService _memberService;
    private readonly IMemberTypeService _memberTypeService;

    private List<MemberTypeDTO> _policies = [];
    private MemberDTO? _selectedMemberForEdit;

    // Exact uppercase SQL values for search filter + strongly-typed Enum values for ChangeMemberStatus
    private static readonly List<string> StatusValues = ["ACTIVE", "SUSPENDED", "EXPIRED"];
    private static readonly List<MembershipStatus> StatusEnums =
    [
        MembershipStatus.Active,
        MembershipStatus.Suspended,
        MembershipStatus.Expired
    ];

    public MemberEligibilityPage(IMemberService memberService, IMemberTypeService memberTypeService)
    {
        InitializeComponent();
        _memberService = memberService;
        _memberTypeService = memberTypeService;

        StatusFilterPicker.ItemsSource = new List<string> { "الكل", "ACTIVE", "SUSPENDED", "EXPIRED" };
        StatusFilterPicker.SelectedIndex = 0;

        ChangeStatusPicker.ItemsSource = StatusValues;
        ChangeStatusPicker.SelectedIndex = 0;

        EditGenderPicker.ItemsSource = new List<string> { "غير محدد", "Male", "Female" };
        EditGenderPicker.SelectedIndex = 0;

        RenewDatePicker.Date = DateTime.Today.AddYears(1);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPoliciesAndSearchAsync();
    }

    private async Task LoadPoliciesAndSearchAsync()
    {
        try
        {
            _policies = await Task.Run(() => _memberTypeService.GetAllPolicies().ToList());

            var filterOptions = new List<string> { "كل السياسات" };
            filterOptions.AddRange(_policies.Select(p => $"#{p.TypeId} — {p.TypeName}"));
            TypeFilterPicker.ItemsSource = filterOptions;
            if (TypeFilterPicker.SelectedIndex < 0) TypeFilterPicker.SelectedIndex = 0;

            EditPolicyPicker.ItemsSource = _policies.Select(p => $"#{p.TypeId} — {p.TypeName}").ToList();

            await SearchCatalogAsync();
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
            string? statusFilter = StatusFilterPicker.SelectedIndex > 0
                ? StatusValues[StatusFilterPicker.SelectedIndex - 1]
                : null;
            int? typeIdFilter = TypeFilterPicker.SelectedIndex > 0 && TypeFilterPicker.SelectedIndex - 1 < _policies.Count
                ? _policies[TypeFilterPicker.SelectedIndex - 1].TypeId
                : null;

            List<MemberDTO> members = await Task.Run(() =>
                _memberService.SearchMembersCatalog(searchTerm, statusFilter, typeIdFilter)
                    .OrderByDescending(m => m.MemberId)
                    .ToList());

            MembersCollectionView.ItemsSource = members;
            CatalogCountLabel.Text = $"النتائج: {members.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnQuickCheckMemberClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MemberDTO member })
            return;

        CheckMemberIdEntry.Text = member.MemberId.ToString();
        PopulateEditForm(member);
        await RunEligibilityCheckAsync(member.MemberId);
    }

    private void OnSelectMemberForEditClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MemberDTO member })
            return;

        CheckMemberIdEntry.Text = member.MemberId.ToString();
        PopulateEditForm(member);
        StatusBanner.ShowInfo($"تم تحديد العضو #{member.MemberId} ({member.FullName}) للتعديل أو التجديد.");
    }

    private async void OnCheckEligibilityClicked(object? sender, EventArgs e)
    {
        if (!int.TryParse(CheckMemberIdEntry.Text?.Trim(), out int memberId))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال رقم عضو صحيح (MemberId).");
            return;
        }

        await RunEligibilityCheckAsync(memberId);
    }

    private async Task RunEligibilityCheckAsync(int memberId)
    {
        CheckEligibilityButton.IsEnabled = false;
        try
        {
            Result<MemberCreditSnapshotDTO> result = await Task.Run(() => _memberService.ValidateAndRefreshEligibility(memberId));

            if (result.IsSuccess && result.Value is not null)
            {
                MemberCreditSnapshotDTO s = result.Value;
                SnapshotHeaderLabel.Text = $"#{s.MemberId} — {s.FullName}";
                SnapshotStatusLabel.Text = $"مؤهل • {s.Status}";
                SnapshotIdentityLabel.Text = $"الجامعي: {s.UniversityId}  |  البريد: {s.Email}";
                SnapshotDatesLabel.Text = $"التسجيل: {s.RegistrationDate:yyyy-MM-dd}  |  الانتهاء: {s.ExpiryDate:yyyy-MM-dd}";
                SnapshotPolicyNameLabel.Text = s.TypeName;
                SnapshotMaxBooksLabel.Text = $"{s.MaxBooksAllowed} كتب";
                SnapshotLoanDaysLabel.Text = $"{s.LoanDurationDays} يوم";
                SnapshotDailyFineLabel.Text = $"{s.DailyFineAmount:F2}";
                SnapshotMaxRenewalsLabel.Text = $"{s.MaxRenewals} مرات";

                CreditSnapshotCard.IsVisible = true;
                StatusBanner.ShowSuccess($"العضو #{s.MemberId} مؤهل للاستعارة وفق سياسة '{s.TypeName}'.");
            }
            else
            {
                CreditSnapshotCard.IsVisible = false;
                StatusBanner.ShowError(result.ErrorCode, result.ErrorMessage);
                // Refresh catalog so any lazy transition to EXPIRED is reflected immediately
                await SearchCatalogAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
        finally
        {
            CheckEligibilityButton.IsEnabled = true;
        }
    }

    private async void OnRenewCardClicked(object? sender, EventArgs e)
    {
        if (!int.TryParse(CheckMemberIdEntry.Text?.Trim(), out int memberId))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى تحديد أو إدخال رقم العضو (MemberId) أولاً.");
            return;
        }

        DateTime newExpiry = RenewDatePicker.Date ?? DateTime.Today.AddYears(1);

        try
        {
            Result result = await Task.Run(() => _memberService.RenewMemberCard(memberId, newExpiry));
            StatusBanner.ShowResult(result, $"تم تجديد بطاقة العضو #{memberId} حتى {newExpiry:yyyy-MM-dd}.");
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

    private async void OnChangeStatusClicked(object? sender, EventArgs e)
    {
        if (!int.TryParse(CheckMemberIdEntry.Text?.Trim(), out int memberId))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى تحديد أو إدخال رقم العضو (MemberId) أولاً.");
            return;
        }

        if (ChangeStatusPicker.SelectedIndex < 0)
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى اختيار الحالة الجديدة.");
            return;
        }

        MembershipStatus newStatus = StatusEnums[ChangeStatusPicker.SelectedIndex];

        try
        {
            Result result = await Task.Run(() => _memberService.ChangeMemberStatus(memberId, newStatus));
            StatusBanner.ShowResult(result, $"تم تغيير حالة العضو #{memberId} إلى {newStatus}.");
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

    private async void OnUpdateProfileClicked(object? sender, EventArgs e)
    {
        if (_selectedMemberForEdit is null)
        {
            StatusBanner.ShowError("ERR_UI_SELECT", "يرجى اختيار عضو من القائمة بالضغط على 'تعديل' أولاً.");
            return;
        }

        int typeId = EditPolicyPicker.SelectedIndex >= 0 && EditPolicyPicker.SelectedIndex < _policies.Count
            ? _policies[EditPolicyPicker.SelectedIndex].TypeId
            : 0;

        MemberGender? gender = EditGenderPicker.SelectedIndex switch
        {
            1 => MemberGender.Male,
            2 => MemberGender.Female,
            _ => null
        };

        var dto = new MemberDTO
        {
            MemberId = _selectedMemberForEdit.MemberId,
            UniversityId = EditUniversityIdEntry.Text ?? string.Empty,
            FullName = EditFullNameEntry.Text ?? string.Empty,
            Email = EditEmailEntry.Text ?? string.Empty,
            PhoneNumber = string.IsNullOrWhiteSpace(EditPhoneEntry.Text) ? null : EditPhoneEntry.Text,
            Address = string.IsNullOrWhiteSpace(EditAddressEntry.Text) ? null : EditAddressEntry.Text,
            Gender = gender,
            TypeId = typeId,
            ExpiryDate = _selectedMemberForEdit.ExpiryDate
        };

        try
        {
            Result result = await Task.Run(() => _memberService.UpdateMemberProfile(dto));
            StatusBanner.ShowResult(result, $"تم تحديث بيانات العضو #{dto.MemberId} بنجاح.");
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

    private void PopulateEditForm(MemberDTO member)
    {
        _selectedMemberForEdit = member;
        SelectedEditMemberLabel.Text = $"جاري تعديل العضو #{member.MemberId}";

        EditUniversityIdEntry.Text = member.UniversityId;
        EditFullNameEntry.Text = member.FullName;
        EditEmailEntry.Text = member.Email;
        EditPhoneEntry.Text = member.PhoneNumber ?? string.Empty;
        EditAddressEntry.Text = member.Address ?? string.Empty;

        EditGenderPicker.SelectedIndex = member.Gender switch
        {
            MemberGender.Male => 1,
            MemberGender.Female => 2,
            _ => 0
        };

        int policyIndex = _policies.FindIndex(p => p.TypeId == member.TypeId);
        EditPolicyPicker.SelectedIndex = policyIndex;

        int statusIndex = StatusValues.IndexOf(member.Status.ToString().ToUpperInvariant());
        if (statusIndex >= 0) ChangeStatusPicker.SelectedIndex = statusIndex;
    }
}
