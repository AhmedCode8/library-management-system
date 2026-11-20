using LibraryManagementSystem.Business.Common;

namespace LibraryManagementSystem.MauiUI.Views.Controls;

/// <summary>
/// Reusable status banner for displaying Business Layer Result / Result&lt;T&gt; outcomes clearly.
/// </summary>
public partial class ResultBanner : ContentView
{
    public ResultBanner()
    {
        InitializeComponent();
    }

    public void ShowSuccess(string message)
    {
        ApplyTheme("#ECFDF5", "#A7F3D0", "#065F46");
        CodeLabel.Text = "[SUCCESS]";
        MessageLabel.Text = message;
        IsVisible = true;
    }

    public void ShowError(string errorCode, string errorMessage)
    {
        ApplyTheme("#FEF2F2", "#FECACA", "#991B1B");
        CodeLabel.Text = string.IsNullOrWhiteSpace(errorCode) ? "[ERROR]" : $"[{errorCode}]";
        MessageLabel.Text = errorMessage;
        IsVisible = true;
    }

    public void ShowInfo(string message)
    {
        ApplyTheme("#EFF6FF", "#BFDBFE", "#1E40AF");
        CodeLabel.Text = "[INFO]";
        MessageLabel.Text = message;
        IsVisible = true;
    }

    public void ShowResult(Result result, string successMessage)
    {
        if (result.IsSuccess)
        {
            ShowSuccess(successMessage);
        }
        else
        {
            ShowError(result.ErrorCode, result.ErrorMessage);
        }
    }

    public void ShowException(Exception ex)
    {
        ShowError("ERR_DB_CONNECTION", $"تعذر تنفيذ العملية مقابل قاعدة البيانات: {ex.Message}");
    }

    public void Clear()
    {
        IsVisible = false;
        CodeLabel.Text = string.Empty;
        MessageLabel.Text = string.Empty;
    }

    private void ApplyTheme(string bgHex, string borderHex, string textHex)
    {
        BannerBorder.BackgroundColor = Color.FromArgb(bgHex);
        BannerBorder.Stroke = new SolidColorBrush(Color.FromArgb(borderHex));
        var textColor = Color.FromArgb(textHex);
        CodeLabel.TextColor = textColor;
        MessageLabel.TextColor = textColor;
    }

    private void OnDismissClicked(object? sender, EventArgs e)
    {
        Clear();
    }
}
