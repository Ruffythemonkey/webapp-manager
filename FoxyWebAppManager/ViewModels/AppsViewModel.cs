using CommunityToolkit.Mvvm.ComponentModel;
using FoxyWebAppManager.Models;
using FoxyWebAppManager.Extensions;
using FoxyWebAppManager.Helpers;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;

namespace FoxyWebAppManager.ViewModels;

public partial class AppsViewModel : BaseViewModel
{

    public static Visibility IsWebAppEditShow(ObservableCollection<TaskbarTab> tabs)
        => tabs.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    [ObservableProperty]
    public partial List<FireFoxProfile> FoxProfiles { get; set; }

    [ObservableProperty]
    public partial FireFoxProfile SelectedProfil { get; set; }

    public ObservableCollection<TaskbarTab> WebApps { get; set; } = [];

    [ObservableProperty]
    public partial TaskbarTab SelectedWebApp { get; set; }

    [ObservableProperty]
    public partial string Icon { get; set; } = "/Assets/WindowIcon.ico";

    [RelayCommand]
    private async Task PickIcon() => Icon = await SelectedWebApp.SetIconAsync(SelectedProfil);

    [RelayCommand]
    private async Task UpdateWebApp()
    {
        try
        {
            var id = SelectedWebApp.id;
            SelectedWebApp.UpdateWebApp(Icon, SelectedProfil);

            //reload the list to show a changed name
            OnSelectedProfilChanged(SelectedProfil);
            _dispatcherQueue.TryEnqueue(() => SelectedWebApp = WebApps.FirstOrDefault(x => x.id == id)!);
        }
        catch (Exception ex)
        {
            await ex.ShowMessageUI();
        }
    }

    [RelayCommand]
    private async Task RemoveWebAppUi(TaskbarTab item)
    {
        try
        {
            this.RemoveWebApp(item, SelectedProfil);
        }
        catch (Exception ex)
        {
            await ex.ShowMessageUI();
        }
    }

    //Todo: Bug, wenn null
    partial void OnFoxProfilesChanged(List<FireFoxProfile> value)
         => _dispatcherQueue.TryEnqueue(() => SelectedProfil = value.GetPreferredProfile()!);

    partial void OnSelectedProfilChanged(FireFoxProfile value)
    {
        WebApps.Clear();
        if (value is FireFoxProfile p)
        {
            foreach (var item in p.GetMainFolder().GetJson().GetAvailableWebApps())
            {
                WebApps.Add(item);
            }
        }
        _dispatcherQueue.TryEnqueue(() => SelectedWebApp = WebApps.FirstOrDefault()!);
    }

    partial void OnSelectedWebAppChanged(TaskbarTab value)
    {
        if (value is TaskbarTab tab)
        {
            Icon = tab.GetIcon(SelectedProfil);
        }
        else
        {
            Icon = "/Assets/WindowIcon.ico";
        }
    }

    public override void OnNavigatedFrom() { }

    public override void OnNavigatedTo(object parameter)
       => this.ProfilesWithWebApps();
}
