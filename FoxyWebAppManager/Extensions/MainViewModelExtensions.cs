using FoxyWebAppManager.Helpers;
using FoxyWebAppManager.Models;
using FoxyWebAppManager.ViewModels;
using Microsoft.Windows.Storage.Pickers;

namespace FoxyWebAppManager.Extensions
{
    public static class MainViewModelExtensions
    {
        extension(MainViewModel viewModel)
        {
            /// <summary>
            /// Open New FF Path and save it in a json in LocalAppFolder
            /// </summary>
            /// <returns></returns>
            public async Task OpenFireFoxPathEx()
            {
                var openPicker = new FileOpenPicker(App.MainWindow.AppWindow.Id);
                openPicker.FileTypeFilter.Add(".exe");
                var file = await openPicker.PickSingleFileAsync();
                if (file != null)
                {
                    var ffd = new FireFoxData() { Path = file.Path };
                    ffd.Save();
                    viewModel.FireFoxData = ffd;
                }
            }

            /// <summary>
            /// OpenDialog For Lnk Icons
            /// </summary>
            /// <returns></returns>
            public async Task OpenIconPathEx()
            {
                var openPicker = new FileOpenPicker(App.MainWindow.AppWindow.Id);
                openPicker.FileTypeFilter.Add(".ico");
                openPicker.FileTypeFilter.Add(".png");
                openPicker.FileTypeFilter.Add(".jpg");
                openPicker.FileTypeFilter.Add(".jpeg");
                var file = await openPicker.PickSingleFileAsync();
                if (file != null)
                {
                    viewModel.FavIcon = file.Path;
                }
            }

            public async Task ChangeFavIconByWebHostChanged()
            {
                var input = viewModel.WebHost;
                try
                {
                    var url = input.ToUriSchemeString();
                    
                    if (url.IsUrl() && await url.IsDnsResolvableUrlAsync())
                    {
                        //a missing favicon must not block saving, the user can pick an own icon
                        string loadedFavIcon;
                        try
                        {
                            loadedFavIcon = await FavIconHelper.IconLoadAsync(new Uri(url));
                        }
                        catch (Exception)
                        {
                            loadedFavIcon = viewModel.DefaultFavIcon;
                        }

                        viewModel._dispatcherQueue.TryEnqueue(() =>
                        {
                            //the address was changed while loading
                            if (viewModel.WebHost != input) return;

                            viewModel.IsValidHost = true;
                            viewModel.FavIcon = loadedFavIcon;
                        });
                    }
                    else
                    {
                        viewModel._dispatcherQueue.TryEnqueue(() =>
                        {
                            if (viewModel.WebHost != input) return;

                            viewModel.IsValidHost = false;
                            viewModel.FavIcon = viewModel.DefaultFavIcon;
                        });
                    }


                }
                catch (Exception)
                {

                    viewModel._dispatcherQueue.TryEnqueue(() =>
                    {
                        if (viewModel.WebHost != input) return;

                        viewModel.IsValidHost = false;
                        viewModel.FavIcon = viewModel.DefaultFavIcon;
                    });
                }
                finally
                {
                    viewModel._dispatcherQueue.TryEnqueue(() =>
                    {
                        viewModel.SaveWebAppCommand.NotifyCanExecuteChanged();
                        viewModel.OpenFavIconFromPathCommand.NotifyCanExecuteChanged();
                    });
                }

            }

            public string DefaultFavIcon
            {
                get => Path.Combine(AppContext.BaseDirectory, "Assets", "WindowIcon.ico");
            }

        }
    }
}
