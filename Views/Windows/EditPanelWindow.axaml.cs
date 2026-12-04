using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Models.TreeDataGrid;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using Avalonia.Interactivity;
using DravusSensorPanel.Enums;
using DravusSensorPanel.Models;
using DravusSensorPanel.Services;

namespace DravusSensorPanel.Views.Windows;

public partial class EditPanelWindow : WindowViewModel {
    public ObservableCollection<PanelItem> PanelItems { get; }

    public HierarchicalTreeDataGridSource<PanelItem> ItemsTreeSource { get; }

    private PanelItem? _selectedItem;
    private IReadOnlyList<PanelItem> _treeSelectedItems = [];
    private readonly Func<PanelItem?, PanelItemFormWindow>? _panelItemFormWindowFactory;
    private readonly Func<PanelSettingsWindow>? _panelSettingsWindowFactory;
    private readonly Func<SplashScreenWindow>? _splashScreenWindowFactory;
    private readonly Func<SensorPanelFinderWindow>? _sensorPanelFinderWindowFactory;
    private readonly SensorPanelService? _sensorPanelService;
    private readonly SensorPanelImportService? _sensorPanelImportService;

    public MainWindow? MainWindow { get; set; }

    public PanelItem? SelectedItem {
        get => _selectedItem;
        set {
            if ( !SetField(ref _selectedItem, value) ) return;

            MainWindow?.UnselectControls();
            if ( SelectedItem != null ) {
                MainWindow?.SelectItem(SelectedItem);
            }

            NotifyTreeToolbarProperties();
        }
    }

    public bool CanGroupSelection =>
        _sensorPanelService != null &&
        _treeSelectedItems.Count >= 2 &&
        _treeSelectedItems.All(i => i.Parent == _treeSelectedItems[0].Parent);

    public bool CanUngroupSelection => SelectedItem is PanelItemGroup;

    public bool CanReorderRootSelectedItem => SelectedItem != null && SelectedItem.Parent == null;

    private void NotifyTreeToolbarProperties() {
        OnPropertyChanged(nameof(CanGroupSelection));
        OnPropertyChanged(nameof(CanUngroupSelection));
        OnPropertyChanged(nameof(CanReorderRootSelectedItem));
    }

    // Empty constructor to preview works on IDE
    public EditPanelWindow() : this(null, null, null, null, null, null) {
    }

    public EditPanelWindow(
        Func<PanelItem?, PanelItemFormWindow>? panelItemFormWindowFactory,
        SensorPanelService? sensorPanelService,
        Func<PanelSettingsWindow>? panelSettingsWindowFactory,
        SensorPanelImportService? sensorPanelImportService,
        Func<SplashScreenWindow>? splashScreenWindowFactory,
        Func<SensorPanelFinderWindow>? sensorPanelFinderWindowFactory) {
        DataContext = this;
        _panelItemFormWindowFactory = panelItemFormWindowFactory;
        _sensorPanelService = sensorPanelService;
        _panelSettingsWindowFactory = panelSettingsWindowFactory;
        _sensorPanelImportService = sensorPanelImportService;
        _splashScreenWindowFactory = splashScreenWindowFactory;
        _sensorPanelFinderWindowFactory = sensorPanelFinderWindowFactory;

        PanelItems = sensorPanelService?.SensorPanel.Items ?? new ObservableCollection<PanelItem>();
        ItemsTreeSource = CreateItemsTreeSource(PanelItems);
        Closed += OnWindowClosed;

        InitializeComponent();
    }

    private static HierarchicalTreeDataGridSource<PanelItem> CreateItemsTreeSource(ObservableCollection<PanelItem> roots) {
        return new HierarchicalTreeDataGridSource<PanelItem>(roots) {
            Columns = {
                new HierarchicalExpanderColumn<PanelItem>(
                    new TextColumn<PanelItem, string>(
                        "Description",
                        r => r.Description,
                        new GridLength(1, GridUnitType.Star),
                        null),
                    r => r is PanelItemGroup g ? g.Children : Enumerable.Empty<PanelItem>(),
                    null,
                    null),
                new TextColumn<PanelItem, SensorPanelItemType>(
                    "Type",
                    r => r.Type,
                    new GridLength(120, GridUnitType.Pixel),
                    null),
                new TextColumn<PanelItem, int>(
                    "X (abs.)",
                    r => r.EffectiveX,
                    new GridLength(72, GridUnitType.Pixel),
                    null),
                new TextColumn<PanelItem, int>(
                    "Y (abs.)",
                    r => r.EffectiveY,
                    new GridLength(72, GridUnitType.Pixel),
                    null),
                new TextColumn<PanelItem, int>(
                    "Z",
                    r => r.ZIndex,
                    new GridLength(56, GridUnitType.Pixel),
                    null),
                new TextColumn<PanelItem, int>(
                    "Transp. (abs.)",
                    r => r.EffectiveTransparency,
                    new GridLength(96, GridUnitType.Pixel),
                    null),
            },
        };
    }

    public async void NewItemClick(object sender, RoutedEventArgs args) {
        if ( _panelItemFormWindowFactory != null ) {
            PanelItemFormWindow window = _panelItemFormWindowFactory(null);

            var item = await window.ShowDialog<PanelItem?>(this);

            if ( item != null ) {
                _sensorPanelService?.AddNewItem(item);
                SelectedItem = item;
            }
        }
    }

    public void ModifyItemClick(object sender, RoutedEventArgs args) {
        OpenModifyItemDialog();
    }

    public async void OpenModifyItemDialog() {
        if ( _panelItemFormWindowFactory != null && SelectedItem != null ) {
            PanelItem originalItem = SelectedItem;
            PanelItem clone = SelectedItem.Clone();
            PanelItemFormWindow window = _panelItemFormWindowFactory(originalItem);

            var item = await window.ShowDialog<PanelItem?>(this);

            if ( item != null ) {
                _sensorPanelService?.EditItem(item, clone);
                SelectedItem = item;
            } else {
                PanelItemGroup? parent = originalItem.Parent;
                _sensorPanelService?.RemoveItem(originalItem, false, false);
                _sensorPanelService?.AddNewItem(clone, parent, false);
                if ( parent == null ) {
                    _sensorPanelService?.SortItems();
                }

                SelectedItem = clone;
            }
        }
    }

    public void CloneItemClick(object sender, RoutedEventArgs args) {
        if ( _panelItemFormWindowFactory != null && SelectedItem != null ) {
            PanelItem clone = SelectedItem.ToDto().ToModel();
            clone.Id = Guid.NewGuid().ToString("N");
            clone.Description += " (clone)";
            _sensorPanelService?.AddNewItem(clone, SelectedItem.Parent);
            SelectedItem = clone;
        }
    }

    public void DeleteItemClick(object sender, RoutedEventArgs args) {
        if ( SelectedItem != null ) {
            _sensorPanelService?.RemoveItem(SelectedItem);
            SelectedItem = null;
        }
    }

    public async void PanelSettingsClick(object sender, RoutedEventArgs args) {
        if ( _panelSettingsWindowFactory != null ) {
            PanelSettingsWindow window = _panelSettingsWindowFactory();

            SensorPanel originalPanel = _sensorPanelService!.SensorPanel.Clone();
            var modifiedPanel = await window.ShowDialog<SensorPanel?>(this);

            if ( modifiedPanel == null ) {
                _sensorPanelService!.SensorPanel.CopyFrom(originalPanel);
            }
            else {
                _sensorPanelService!.SavePanel();
            }
        }
    }

    private async void ImportClick(object? sender, RoutedEventArgs e) {
        if ( !await _sensorPanelImportService!.ImportUsingDialog(this) ) return;

        RestartApp();
    }

    private void RestartApp() {
        SplashScreenWindow? splashScreen = _splashScreenWindowFactory?.Invoke();
        if ( splashScreen == null ) return;

        if ( Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop ) {
            desktop.MainWindow = splashScreen;
        }
        splashScreen.Show();

        MainWindow?.CloseWithoutKillApp();
        Close();
    }

    private void ExportClick(object? sender, RoutedEventArgs e) {
        _sensorPanelImportService?.ExportUsingDialog(this);
    }

    private void OnWindowClosed(object? sender, EventArgs e) {
        MainWindow?.UnselectControls();
    }

    private void UpItemClick(object? sender, RoutedEventArgs e) {
        if ( SelectedItem?.Parent != null ) {
            return;
        }

        if ( SelectedItem != null ) {
            PanelItem selectedItem = SelectedItem;
            SelectedItem = null;
            _sensorPanelService?.UpSortItem(selectedItem);
            SelectedItem = selectedItem;
        }
    }

    private void DownItemClick(object? sender, RoutedEventArgs e) {
        if ( SelectedItem?.Parent != null ) {
            return;
        }

        if ( SelectedItem != null ) {
            PanelItem selectedItem = SelectedItem;
            SelectedItem = null;
            _sensorPanelService?.DownSortItem(selectedItem);
            SelectedItem = selectedItem;
        }
    }

    private void EditPanelWindow_OnLoaded(object? sender, RoutedEventArgs e) {
        if ( this.FindControl<TreeDataGrid>("PanelItemsTree") is not { } tree ) {
            return;
        }

        if ( tree.RowSelection is ITreeSelectionModel treeSelection ) {
            treeSelection.SingleSelect = false;
        }

        if ( tree.RowSelection is ITreeDataGridRowSelectionModel<PanelItem> rowSelection ) {
            rowSelection.SelectionChanged += (_, _) => SyncSelectionFromTree(rowSelection);
        }
    }

    private void SyncSelectionFromTree(ITreeDataGridRowSelectionModel<PanelItem> rowSelection) {
        IReadOnlyList<PanelItem?> selected = rowSelection.SelectedItems;
        if ( selected.Count == 0 ) {
            _treeSelectedItems = [];
            SelectedItem = null;
            return;
        }

        _treeSelectedItems = selected.Where(i => i != null).Cast<PanelItem>().ToList();
        SelectedItem = _treeSelectedItems.Count > 0 ? _treeSelectedItems[^1] : null;
    }

    private void PanelItemsTree_OnDoubleTapped(object? sender, TappedEventArgs e) {
        OpenModifyItemDialog();
    }

    private void GroupItemsClick(object? sender, RoutedEventArgs e) {
        if ( _sensorPanelService == null || !CanGroupSelection ) {
            return;
        }

        if ( _sensorPanelService.TryGroupItems(_treeSelectedItems.ToList()) ) {
            NotifyTreeToolbarProperties();
        }
    }

    private void UngroupClick(object? sender, RoutedEventArgs e) {
        if ( _sensorPanelService == null || SelectedItem is not PanelItemGroup group ) {
            return;
        }

        if ( _sensorPanelService.TryUngroup(group) ) {
            SelectedItem = null;
            NotifyTreeToolbarProperties();
        }
    }

    private void InputElement_OnKeyUp(object? sender, KeyEventArgs e) {
        if ( e.Key == Key.Escape ) {
            Close();
        }
    }

    private async void SensorPanelFinderClick(object? sender, RoutedEventArgs e) {
        if ( _sensorPanelFinderWindowFactory == null || _sensorPanelImportService == null ) return;

        SensorPanelFinderWindow window = _sensorPanelFinderWindowFactory();

        string? path = await window.ShowDialog<string?>(this);

        if ( path != null ) {
            _sensorPanelImportService.Import(path);
            RestartApp();
        }
    }
}
