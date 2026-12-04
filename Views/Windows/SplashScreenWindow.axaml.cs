using System;
using System.Collections.Generic;
using System.IO;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using DravusSensorPanel.Services;
using DravusSensorPanel.Services.InfoExtractors;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;

namespace DravusSensorPanel.Views.Windows;

public partial class SplashScreenWindow : WindowViewModel {
    private int _loadingState;
    private Bitmap _loadingImage;
    private readonly IDisposable? _loadingDisposable;
    private readonly List<Bitmap> _loadingImages = new();

    private Func<MainWindow>? mainWindowFactory = null;

    public Bitmap LoadingImage {
        get => _loadingImage;
        set => RaiseAndSetIfChanged(ref _loadingImage, value);
    }

    public SplashScreenWindow() : this(null, null, null) {
    }

    public SplashScreenWindow(
        IEnumerable<InfoExtractor>? infoExtractors,
        Func<MainWindow>? mainWindowFactory,
        SensorPanelService? sensorPanelService) {
        DataContext = this;
        InitializeComponent();

        LoadAllLoadingImages();
        LoadingImage = _loadingImages[0];

        Closed += (_, __) => {
            _loadingDisposable?.Dispose();
            _loadingImages.ForEach(i => i.Dispose());
        };

        _loadingDisposable = Observable.Interval(TimeSpan.FromMilliseconds(300)).Subscribe(_ => {
            _loadingState = ( _loadingState + 1 ) % _loadingImages.Count;
            Dispatcher.UIThread.Post(() => { LoadingImage = _loadingImages[_loadingState]; });
        });

        if ( mainWindowFactory == null || infoExtractors == null || sensorPanelService == null ) {
            return;
        }

        new Thread(o => {
            DateTime now = DateTime.Now;
            foreach ( InfoExtractor infoExtractor in infoExtractors ) {
                infoExtractor.Start();
                infoExtractor.Dispose();
            }

            int elapsed = ( DateTime.Now - now ).Milliseconds;
            int remaining = 3000 - elapsed;
            Console.WriteLine($"Loaded in {elapsed}ms. Will wait {remaining}ms.");

            if ( remaining > 0 ) Thread.Sleep(remaining);

            Dispatcher.UIThread.Post(async () => {
                try {
                    await sensorPanelService.LoadSensorPanelAsync(ConfirmMigrationAsync);
                }
                catch ( Exception error ) when ( error is IOException or UnauthorizedAccessException ) {
                    await MessageBoxManager.GetMessageBoxStandard("Panel migration",
                        $"The panel could not be saved. {error.Message}").ShowAsPopupAsync(this);
                    await sensorPanelService.LoadSensorPanelAsync(() => Task.FromResult(false));
                }

                MainWindow mainWindow = mainWindowFactory.Invoke();
                if ( Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop ) {
                    desktop.MainWindow = mainWindow;
                }
                mainWindow.Show();
                Close();
            });
        }).Start();
    }

    private async Task<bool> ConfirmMigrationAsync() {
        ButtonResult result = await MessageBoxManager.GetMessageBoxStandard(
            "Migrate sensor panel",
            "This panel uses an older SDK version. Migrate its sensor references and save the updated panel? " +
            "If you cancel, unavailable sensors will remain blank. The prompt will return on the next launch unless the panel is saved.",
            ButtonEnum.OkCancel).ShowAsPopupAsync(this);

        return result == ButtonResult.Ok;
    }

    private string GetLoadingImageUrl(int i) {
        return "avares://DravusSensorPanel/Assets/loading/loading-" + i + ".png";
    }

    private void LoadAllLoadingImages() {
        for ( int i = 0; i < 3; i++ ) {
            _loadingImages.Add(new Bitmap(AssetLoader.Open(new Uri(GetLoadingImageUrl(i)))));
        }
    }
}
