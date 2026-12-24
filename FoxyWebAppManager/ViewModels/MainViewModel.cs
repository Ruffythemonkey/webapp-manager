using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.WinUI;
using FoxyWebAppManager.Extensions;
using FoxyWebAppManager.Helpers;
using FoxyWebAppManager.Models;

namespace FoxyWebAppManager.ViewModels;

public partial class MainViewModel : BaseViewModel
{
    
    private bool CanWebAppSaveExecute => IsValidHost && File.Exists(FireFoxData.Path);

    [ObservableProperty]
    public partial bool IsValidHost { get; set; }

    [ObservableProperty]
    public partial List<FireFoxProfile> FoxProfiles { get; set; }

    [ObservableProperty]
    public partial FireFoxProfile SelectedFireFoxProfile { get; set; }

    [ObservableProperty]
    public partial string FavIcon { get; set; } = "/Assets/WindowIcon.ico";

    [ObservableProperty]
    public partial FireFoxData FireFoxData { get; set; } = FireFoxDataExtensions.GetSavedFireFoxData();

    [ObservableProperty]
    public partial string WebHost { get; set; }

    public bool PinToTaskbar
    {
        get => App.Settings.PinToTaskbar;
        set => App.Settings.PinToTaskbar = value;
    }

    [ObservableProperty]
    public partial string? WebAppName { get; set; }

    [ObservableProperty]
    public partial bool IsCustomizeUserStyle { get; set; }

    [RelayCommand]
    private async Task OpenFireFoxPath() => await this.OpenFireFoxPathEx();

    [RelayCommand(CanExecute =nameof(CanWebAppSaveExecute))]
    private async Task OpenFavIconFromPath() => await this.OpenIconPathEx();

    [RelayCommand(CanExecute = nameof(CanWebAppSaveExecute))]
    private async Task SaveWebApp()
    {
        try
        {
            var webApp = await SelectedFireFoxProfile.CreateWebApp(new Uri(WebHost.ToUriSchemeString()), FireFoxData.Path, FavIcon, WebAppName);

            //empty the form for the next Web-App, an empty host also resets icon and buttons
            WebAppName = string.Empty;
            WebHost = string.Empty;

            if (PinToTaskbar && await TaskbarPinHelper.PinAsync(webApp.id) == TaskbarPinResult.Unavailable)
                await new NotSupportedException("PinNotPossible".GetLocalized()).ShowMessageUI();
        }
        catch (Exception ex)
        {

           await ex.ShowMessageUI();
        }
    }

    [RelayCommand]
    private void SwitchUserChrome(bool activate) =>
    new FireFoxCssHelper(SelectedFireFoxProfile).ActivateUserChrome(activate);

    partial void OnWebHostChanged(string value)
      => _ = this.ChangeFavIconByWebHostChanged();

    public override void OnNavigatedFrom(){}

    public override void OnNavigatedTo(object parameter)
        => FoxProfiles ??= FireFoxIniParser.LoadProfilesFromInstalledFF().WithExistingFolder();

    partial void OnSelectedFireFoxProfileChanged(FireFoxProfile value) 
        => IsCustomizeUserStyle = new FireFoxCssHelper(SelectedFireFoxProfile).IsUserChromeActive;

    partial void OnFoxProfilesChanged(List<FireFoxProfile> value)
    {
        if (value.Count > 0)
        {
            SelectedFireFoxProfile ??= value.GetPreferredProfile()!;
        }
    }

}
