using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;

namespace StudyProgress.AndroidApp.Views;

public partial class SettingsPage : ContentPage
{
    private SettingsViewModel? ViewModel => BindingContext as SettingsViewModel;

    public SettingsPage(AppStateService appStateService)
    {
        InitializeComponent();
        BindingContext = new SettingsViewModel(appStateService);
    }

    private void OnGradingRadioCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (!e.Value || ViewModel is null) return;
        if (sender is RadioButton { BindingContext: SettingOptionItem item })
            ViewModel.SelectGradingCommand.Execute(item);
    }

    private void OnDecimalsRadioCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (!e.Value || ViewModel is null) return;
        if (sender is RadioButton { BindingContext: SettingOptionItem item })
            ViewModel.SelectDecimalsCommand.Execute(item);
    }

    private void OnThemeRadioCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (!e.Value || ViewModel is null) return;
        if (sender is RadioButton { BindingContext: SettingOptionItem item })
            ViewModel.SelectThemeCommand.Execute(item);
    }

    

    private void OnLanguageRadioCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (!e.Value || ViewModel is null) return;
        if (sender is RadioButton { BindingContext: SettingOptionItem item })
            ViewModel.SelectLanguageCommand.Execute(item);
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Shell.Current is not null && Shell.Current.Navigation.ModalStack.Count > 0)
        {
            await Shell.Current.Navigation.PopModalAsync();
            return;
        }

        if (Shell.Current is not null && Shell.Current.Navigation.NavigationStack.Count > 1)
        {
            await Shell.Current.GoToAsync("..");
            return;
        }

        if (Navigation.ModalStack.Count > 0)
        {
            await Navigation.PopModalAsync();
            return;
        }

        if (Navigation.NavigationStack.Count > 1)
        {
            await Navigation.PopAsync();
        }
    }
}