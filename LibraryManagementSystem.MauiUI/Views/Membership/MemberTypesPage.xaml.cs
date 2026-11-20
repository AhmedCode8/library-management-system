using System.Globalization;
using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.MauiUI.Views.Membership;

public partial class MemberTypesPage : ContentPage
{
    private readonly IMemberTypeService _memberTypeService;
    private int? _editingTypeId;

    public MemberTypesPage(IMemberTypeService memberTypeService)
    {
        InitializeComponent();
        _memberTypeService = memberTypeService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPoliciesAsync();
    }

    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        StatusBanner.Clear();
        await LoadPoliciesAsync();
    }

    private async Task LoadPoliciesAsync()
    {
        try
        {
            List<MemberTypeDTO> policies = await Task.Run(() => _memberTypeService.GetAllPolicies().ToList());
            PoliciesCollectionView.ItemsSource = policies;
            CountLabel.Text = $"الإجمالي: {policies.Count}";
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (!int.TryParse(MaxBooksEntry.Text?.Trim(), out int maxBooks))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال رقم صحيح صالح للحد الأقصى للكتب.");
            return;
        }

        if (!int.TryParse(LoanDurationEntry.Text?.Trim(), out int loanDuration))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال رقم صحيح صالح لمدة الإعارة بالأيام.");
            return;
        }

        if (!decimal.TryParse(DailyFineEntry.Text?.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal dailyFine)
            && !decimal.TryParse(DailyFineEntry.Text?.Trim(), out dailyFine))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال قيمة رقمية صالحة للغرامة اليومية.");
            return;
        }

        if (!int.TryParse(MaxRenewalsEntry.Text?.Trim(), out int maxRenewals))
        {
            StatusBanner.ShowError("ERR_UI_PARSE", "يرجى إدخال رقم صحيح صالح لأقصى عدد تجديدات.");
            return;
        }

        var dto = new MemberTypeDTO
        {
            TypeId = _editingTypeId ?? 0,
            TypeName = TypeNameEntry.Text ?? string.Empty,
            MaxBooksAllowed = maxBooks,
            LoanDurationDays = loanDuration,
            DailyFineAmount = dailyFine,
            MaxRenewals = maxRenewals
        };

        SaveButton.IsEnabled = false;
        try
        {
            if (_editingTypeId.HasValue)
            {
                Result result = await Task.Run(() => _memberTypeService.UpdatePolicy(dto));
                StatusBanner.ShowResult(result, $"تم تحديث سياسة العضوية #{dto.TypeId} بنجاح.");
                if (result.IsSuccess)
                {
                    ResetForm();
                    await LoadPoliciesAsync();
                }
            }
            else
            {
                Result<int> result = await Task.Run(() => _memberTypeService.CreatePolicy(dto));
                StatusBanner.ShowResult(result, $"تم إنشاء سياسة العضوية بنجاح (TypeId = {result.Value}).");
                if (result.IsSuccess)
                {
                    ResetForm();
                    await LoadPoliciesAsync();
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

    private void OnEditItemClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MemberTypeDTO policy })
            return;

        _editingTypeId = policy.TypeId;
        FormTitleLabel.Text = "تعديل سياسة عضوية";
        EditingIdLabel.Text = $"#{policy.TypeId}";
        EditingBadge.IsVisible = true;
        SaveButton.Text = "حفظ التعديلات";

        TypeNameEntry.Text = policy.TypeName;
        MaxBooksEntry.Text = policy.MaxBooksAllowed.ToString();
        LoanDurationEntry.Text = policy.LoanDurationDays.ToString();
        DailyFineEntry.Text = policy.DailyFineAmount.ToString("0.00", CultureInfo.InvariantCulture);
        MaxRenewalsEntry.Text = policy.MaxRenewals.ToString();
    }

    private async void OnDeleteItemClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MemberTypeDTO policy })
            return;

        bool confirm = await DisplayAlertAsync(
            "تأكيد الحذف",
            $"هل تريد حذف السياسة '{policy.TypeName}' (#{policy.TypeId})؟",
            "نعم، حذف",
            "إلغاء");

        if (!confirm)
            return;

        try
        {
            Result result = await Task.Run(() => _memberTypeService.DeletePolicy(policy.TypeId));
            StatusBanner.ShowResult(result, $"تم حذف سياسة العضوية #{policy.TypeId} بنجاح.");
            if (result.IsSuccess)
            {
                if (_editingTypeId == policy.TypeId)
                    ResetForm();

                await LoadPoliciesAsync();
            }
        }
        catch (Exception ex)
        {
            StatusBanner.ShowException(ex);
        }
    }

    private void OnResetFormClicked(object? sender, EventArgs e)
    {
        ResetForm();
        StatusBanner.Clear();
    }

    private void ResetForm()
    {
        _editingTypeId = null;
        FormTitleLabel.Text = "إضافة سياسة جديدة";
        EditingBadge.IsVisible = false;
        SaveButton.Text = "إنشاء السياسة";

        TypeNameEntry.Text = string.Empty;
        MaxBooksEntry.Text = string.Empty;
        LoanDurationEntry.Text = string.Empty;
        DailyFineEntry.Text = "0.00";
        MaxRenewalsEntry.Text = "2";
    }
}
