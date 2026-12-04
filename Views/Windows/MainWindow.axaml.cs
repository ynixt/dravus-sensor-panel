using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reactive.Linq;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using DravusSensorPanel.Models;
using DravusSensorPanel.Services;
using DravusSensorPanel.Services.InfoExtractors;
using DynamicData;
using LiveChartsCore.SkiaSharpView.Avalonia;
using MsBox.Avalonia;
using MsBox.Avalonia.Base;
using MsBox.Avalonia.Dto;
using MsBox.Avalonia.Enums;
using MsBox.Avalonia.Models;
using ReactiveUI;
using Control = Avalonia.Controls.Control;
using MouseButton = Avalonia.Input.MouseButton;

namespace DravusSensorPanel.Views.Windows;

public partial class MainWindow : WindowViewModel {
    private readonly IEnumerable<InfoExtractor>? _infoExtractors;
    private readonly Func<EditPanelWindow>? _editPanelWindowFactory;
    private readonly Func<AboutWindow>? _aboutWindowFactory;
    private readonly Func<PanelItem?, PanelItemFormWindow>? _panelItemFormWindowFactory;
    private readonly UtilService? _utilService;

    private readonly Dictionary<string, Border> _controlsById = new();
    private readonly Dictionary<PanelItemGroup, NotifyCollectionChangedEventHandler> _groupChildrenHandlers = new();
    private readonly SensorPanelService? _sensorPanelService;
    private readonly List<Border> _selectedControls = [];
    private readonly StartupService? _startupService;

    private Window? _editWindowOpen;
    private IDisposable? _subscriptionDisposable;
    private List<IDisposable>? _windowPropertiesDisposables;
    private PanelItem? _itemDragging;
    private Point? _lastMousePosition;
    private bool _dontCloseApp;
    private bool _isUpdatingPanelFromWindow;
    private PanelItem? SelectedItem;

    // Empty constructor to preview works on IDE
    public MainWindow() : this(null, null, null, null, null, null, null) {
    }

    public MainWindow(
        Func<EditPanelWindow>? editPanelWindowFactory,
        SensorPanelService? sensorPanelService,
        IEnumerable<InfoExtractor>? infoExtractors,
        Func<PanelItem?, PanelItemFormWindow>? panelItemFormWindowFactory,
        UtilService? utilService,
        Func<AboutWindow>? aboutWindowFactory,
        StartupService? startupService) {
        DataContext = this;

        InitializeComponent();

        _editPanelWindowFactory = editPanelWindowFactory;
        _sensorPanelService = sensorPanelService;
        _infoExtractors = infoExtractors;
        _panelItemFormWindowFactory = panelItemFormWindowFactory;
        _utilService = utilService;
        _aboutWindowFactory = aboutWindowFactory;
        _startupService = startupService;

        Closed += OnWindowClosed;
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;

        if ( _sensorPanelService != null && _infoExtractors != null ) {
            TrackSensorsValue();

            _sensorPanelService.SensorPanel.Items.CollectionChanged += OnCollectionChanged;

            ChangeWindowPropertiesUsingPanel(_sensorPanelService!.SensorPanel);

            foreach ( PanelItem item in _sensorPanelService.SensorPanel.Items ) {
                item.Reload();

                AddToCanvas(item);
            }

            if ( _sensorPanelService.SensorPanel.Items.Count == 0 ) {
                Dispatcher.UIThread.Post(() => { ShowHelpPopup(); });
            }
        }
    }

    public void CloseWithoutKillApp() {
        _dontCloseApp = true;
        Close();
    }

    private void ChangeWindowPropertiesUsingPanel(SensorPanel sensorPanel) {
        const int throttleSeconds = 500;

        _windowPropertiesDisposables?.ForEach(d => d.Dispose());

        Width = sensorPanel.Width;
        Height = sensorPanel.Height;
        ApplyPanelPosition(sensorPanel, sensorPanel.X, sensorPanel.Y);
        ApplyPanelWindowState(sensorPanel, sensorPanel.Maximized);
        ChangeBar(sensorPanel.HideBar);
        Background = sensorPanel.BackgroundBrush;

        _windowPropertiesDisposables = [
            sensorPanel.WhenAnyValue(sp => sp.BackgroundBrush)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(newBackground => { Background = newBackground; }),
            sensorPanel.WhenAnyValue(sp => sp.Width)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(newWidth => { Width = newWidth; }),
            sensorPanel.WhenAnyValue(sp => sp.Height)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(newHeight => { Height = newHeight; }),
            sensorPanel.WhenAnyValue(sp => sp.X)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(newX => {
                           if ( _isUpdatingPanelFromWindow || WindowState == WindowState.Maximized ) return;

                           ApplyPanelPosition(sensorPanel, newX, sensorPanel.Y);
                       }),
            sensorPanel.WhenAnyValue(sp => sp.Y)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(newY => {
                           if ( _isUpdatingPanelFromWindow || WindowState == WindowState.Maximized ) return;

                           ApplyPanelPosition(sensorPanel, sensorPanel.X, newY);
                       }),
            sensorPanel.WhenAnyValue(sp => sp.Display)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(_ => {
                           if ( _isUpdatingPanelFromWindow ) return;

                           MoveWindowToPanelDisplay(sensorPanel);
                       }),
            sensorPanel.WhenAnyValue(sp => sp.Maximized)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(isMaximized => { ApplyPanelWindowState(sensorPanel, isMaximized); }),
            sensorPanel.WhenAnyValue(sp => sp.HideBar)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(ChangeBar),
            sensorPanel.WhenAnyValue(sp => sp.StartWithSystem)
                       .ObserveOn(RxApp.MainThreadScheduler)
                       .Subscribe(startWithSystem => {
                           if ( startWithSystem ) {
                               _startupService?.Enable();
                           }
                           else {
                               _startupService?.Disable();
                           }
                       }),
            Observable.FromEventPattern<EventHandler<SizeChangedEventArgs>, SizeChangedEventArgs>(
                          h => SizeChanged += h,
                          h => SizeChanged -= h
                      )
                      .Throttle(TimeSpan.FromMilliseconds(throttleSeconds))
                      .ObserveOn(RxApp.MainThreadScheduler)
                      .Select(e => e.EventArgs)
                      .Subscribe(OnMainWindowSizeChanged),
            Observable.FromEventPattern<EventHandler<PixelPointEventArgs>, PixelPointEventArgs>(
                          h => PositionChanged += h,
                          h => PositionChanged -= h
                      )
                      .Throttle(TimeSpan.FromMilliseconds(throttleSeconds))
                      .ObserveOn(RxApp.MainThreadScheduler)
                      .Select(e => e.EventArgs)
                      .Subscribe(OnMainWindowPositionChange),
            this.GetObservable(WindowStateProperty)
                .DistinctUntilChanged()
                .ObserveOn(RxApp.MainThreadScheduler)
                .Subscribe(OnMainWindowStateChanged),
        ];
    }

    private void ChangeBar(bool shouldHide) {
        // ExtendClientAreaToDecorationsHint = shouldHide;
        // ExtendClientAreaChromeHints =
        //     shouldHide ? ExtendClientAreaChromeHints.NoChrome : ExtendClientAreaChromeHints.Default;
        SystemDecorations = shouldHide ? SystemDecorations.None : SystemDecorations.Full;
    }

    private void ApplyPanelPosition(SensorPanel sensorPanel, int x, int y) {
        Position = GetPanelPosition(sensorPanel, x, y);
    }

    private void ApplyPanelWindowState(SensorPanel sensorPanel, bool isMaximized) {
        if ( isMaximized ) {
            if ( WindowState == WindowState.Maximized ) {
                MoveWindowToPanelDisplay(sensorPanel);
                return;
            }

            Position = GetPanelPosition(sensorPanel, sensorPanel.X, sensorPanel.Y);
            WindowState = WindowState.Maximized;
            return;
        }

        if ( WindowState == WindowState.Maximized ) {
            WindowState = WindowState.Normal;
        }
    }

    private void MoveWindowToPanelDisplay(SensorPanel sensorPanel) {
        PixelPoint targetPosition = GetPanelPosition(sensorPanel, sensorPanel.X, sensorPanel.Y);

        if ( WindowState != WindowState.Maximized ) {
            Position = targetPosition;
            return;
        }

        Screen currentDisplay = GetWindowDisplay(sensorPanel.Display);
        if ( AreDisplaysEquivalent(currentDisplay, sensorPanel.Display) ) return;

        WindowState = WindowState.Normal;
        Position = targetPosition;
        WindowState = WindowState.Maximized;
    }

    private PixelPoint GetPanelPosition(SensorPanel sensorPanel, int x, int y) {
        PixelRect workingArea = sensorPanel.Display.WorkingArea;

        return new PixelPoint(workingArea.TopLeft.X + x, workingArea.TopLeft.Y + y);
    }

    private Screen GetWindowDisplay(Screen fallbackDisplay, PixelPoint? position = null) {
        if ( position.HasValue ) {
            return Screens.ScreenFromPoint(position.Value)
                ?? Screens.ScreenFromWindow(this)
                ?? fallbackDisplay;
        }

        return Screens.ScreenFromWindow(this)
            ?? Screens.ScreenFromPoint(Position)
            ?? fallbackDisplay;
    }

    private static bool AreDisplaysEquivalent(Screen? left, Screen? right) {
        if ( left == null || right == null ) return false;

        return left.Bounds == right.Bounds && left.WorkingArea == right.WorkingArea;
    }

    private void TrackSensorsValue() {
        _subscriptionDisposable?.Dispose();
        _subscriptionDisposable = Observable
                                  .Interval(TimeSpan.FromMilliseconds(1000))
                                  .ObserveOn(RxApp.MainThreadScheduler).Subscribe(_ => {
                                      _infoExtractors?.ToList().ForEach(e => e.Update());
                                  });
    }

    private void OnWindowClosed(object? sender, EventArgs e) {
        _subscriptionDisposable?.Dispose();
        _windowPropertiesDisposables?.ForEach(d => d.Dispose());
        _windowPropertiesDisposables = null;
        _infoExtractors?.ToList().ForEach(i => i.Dispose());

        if ( _dontCloseApp ) return;

        var desktop = Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        desktop?.Shutdown();
    }

    private void OnMainWindowSizeChanged(SizeChangedEventArgs e) {
        if ( _sensorPanelService is { SensorPanel.HideBar: false } ) {
            bool changed = false;

            if ( _sensorPanelService.SensorPanel.Width != ( int ) e.NewSize.Width ) {
                _sensorPanelService.SensorPanel.Width = ( int ) e.NewSize.Width;
                changed = true;
            }

            if ( _sensorPanelService.SensorPanel.Height != ( int ) e.NewSize.Height ) {
                _sensorPanelService.SensorPanel.Height = ( int ) e.NewSize.Height;
                changed = true;
            }

            if ( changed ) {
                _sensorPanelService.SavePanel();
            }
        }
    }

    private void OnMainWindowStateChanged(WindowState windowState) {
        if ( _sensorPanelService != null ) {
            SensorPanel sensorPanel = _sensorPanelService.SensorPanel;
            bool isMaximized = windowState == WindowState.Maximized;
            if ( isMaximized ) {
                MoveWindowToPanelDisplay(sensorPanel);
            }

            if ( sensorPanel.Maximized != isMaximized ) {
                sensorPanel.Maximized = isMaximized;

                _sensorPanelService.SavePanel();
            }
        }
    }

    private void OnMainWindowPositionChange(PixelPointEventArgs e) {
        if ( _sensorPanelService == null || WindowState == WindowState.Maximized ) return;

        bool changed = false;
        SensorPanel sensorPanel = _sensorPanelService.SensorPanel;
        Screen currentDisplay = GetWindowDisplay(sensorPanel.Display, e.Point);
        int newX = e.Point.X - currentDisplay.WorkingArea.TopLeft.X;
        int newY = e.Point.Y - currentDisplay.WorkingArea.TopLeft.Y;
        PixelPoint targetPosition = e.Point;

        _isUpdatingPanelFromWindow = true;
        try {
            if ( !AreDisplaysEquivalent(sensorPanel.Display, currentDisplay) ) {
                sensorPanel.Display = currentDisplay;
                changed = true;
            }

            int previousX = sensorPanel.X;
            int previousY = sensorPanel.Y;

            _sensorPanelService.ChangeSensorPanelXY(newX, newY);

            if ( sensorPanel.X != previousX || sensorPanel.Y != previousY ) {
                changed = true;
            }

            targetPosition = GetPanelPosition(sensorPanel, sensorPanel.X, sensorPanel.Y);
        }
        finally {
            _isUpdatingPanelFromWindow = false;
        }

        if ( targetPosition != e.Point ) {
            ApplyPanelPosition(sensorPanel, sensorPanel.X, sensorPanel.Y);
        }

        if ( changed ) {
            _sensorPanelService.SavePanel();
        }
    }

    public void UnselectControls() {
        SelectedItem = null;

        if ( _selectedControls.Count > 0 ) {
            foreach ( Border selectedControl in _selectedControls ) {
                selectedControl.BorderThickness = new Thickness(0);
            }

            _selectedControls.Clear();
        }
    }

    public void SelectItem(PanelItem item, bool alsoMarkAllOthers = false) {
        Border border = _controlsById[item.Id];
        SelectedItem = item;

        SelectControl(border, alsoMarkAllOthers);
    }

    private void SelectControl(Border? border, bool alsoMarkAllOthers = false) {
        if ( border != null ) {
            border.BorderThickness = new Thickness(2);
            border.BorderBrush = Brushes.Red;
            _selectedControls.Add(border);
        }

        if ( alsoMarkAllOthers ) {
            foreach ( Border value in _controlsById.Values ) {
                if ( value == border ) continue;

                value.BorderThickness = new Thickness(2);
                value.BorderBrush = Brushes.Yellow;
                _selectedControls.Add(value);
            }
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e) {
        if ( _itemDragging == null && e.Key == Key.LeftCtrl ) {
            SelectControl(null, true);
        }
    }

    private void OnKeyUp(object? sender, KeyEventArgs e) {
        if ( _itemDragging == null && e.Key == Key.LeftCtrl ) {
            UnselectControls();
        }
    }

    private void PanelContainer_OnPointerPressed(object? sender, PointerPressedEventArgs e) {
        if ( _sensorPanelService == null ) return;

        PointerPoint pointerPoint = e.GetCurrentPoint(this);

        if ( pointerPoint.Properties.IsLeftButtonPressed ) {
            if ( e.KeyModifiers == KeyModifiers.None &&
                 _sensorPanelService.SensorPanel is { Maximized: false, HideBar: true } ) {
                BeginMoveDrag(e);
            }
            else if ( e.KeyModifiers == KeyModifiers.Control ) {
                Point p = e.GetPosition(CanvasPanel);
                var hit = CanvasPanel.InputHitTest(p) // devolve IInputElement?
                    as Control;
                if ( hit is not null && hit != CanvasPanel ) {
                    _itemDragging = GetPanelItemFromControlName(hit);

                    if ( _itemDragging != null ) {
                        UnselectControls();
                        SelectItem(_itemDragging, true);
                    }
                }
            }
        }
    }

    private void PanelContainer_OnPointerMoved(object? sender, PointerEventArgs e) {
        PointerPoint currentPoint = e.GetCurrentPoint(this);

        if ( _lastMousePosition != null ) {
            if ( currentPoint.Properties.IsLeftButtonPressed && e.KeyModifiers == KeyModifiers.Control &&
                 _itemDragging != null ) {
                Point diff = currentPoint.Position - _lastMousePosition.Value;

                int diffX = ( int ) diff.X;
                int diffY = ( int ) diff.Y;

                if ( diffX != 0 || diffY != 0 ) {
                    _itemDragging.X += diffX;
                    _itemDragging.Y += diffY;
                }
            }
        }

        _lastMousePosition = currentPoint.Position;
    }

    private void PanelContainer_PointerReleased(object? sender, PointerReleasedEventArgs e) {
        UnselectControls();

        if ( _itemDragging != null && _sensorPanelService != null ) {
            _sensorPanelService.SavePanel();
        }

        _itemDragging = null;
        _lastMousePosition = null;

        if ( e.InitialPressMouseButton == MouseButton.Right && sender is Control target ) {
            List<MenuItem> menuItems = [];

            Point p = e.GetPosition(CanvasPanel);
            var hit = CanvasPanel.InputHitTest(p)
                as Control;

            menuItems.Add(new MenuItem {
                Header = "Add Item",
                Command = ReactiveCommand.Create(() => { OpenAddPanelItem(p); }),
            });

            if ( hit is not null && hit != CanvasPanel ) {
                PanelItem? item = GetPanelItemFromControlName(hit);
                if ( item != null ) {
                    SelectItem(item);

                    menuItems.Add(new MenuItem {
                        Header = "Edit Item",
                        Command = ReactiveCommand.Create(() => { OpenEditPanelItem(item); }),
                    });

                    menuItems.Add(new MenuItem {
                        Header = "Remove Item",
                        Command = ReactiveCommand.Create(() => { OpenRemovePanelItem(item); }),
                    });

                    menuItems.Add(new MenuItem {
                        Header = "Move item to back",
                        Command = ReactiveCommand.Create(() => { ChangeZIndex(item, item.ZIndex - 1); }),
                    });

                    menuItems.Add(new MenuItem {
                        Header = "Move item to front",
                        Command = ReactiveCommand.Create(() => { ChangeZIndex(item, item.ZIndex + 1); }),
                    });
                }
            }

            menuItems.Add(new MenuItem {
                Header = "-",
            });

            menuItems.Add(new MenuItem {
                Header = "Edit Panel",
                Command = ReactiveCommand.Create(() => {
                    UnselectControls();
                    OpenEditPanel();
                }),
            });

            menuItems.Add(new MenuItem {
                Header = "-",
            });

            menuItems.Add(new MenuItem {
                Header = "About",
                Command = ReactiveCommand.Create(() => {
                    UnselectControls();

                    AboutWindow? aboutWindow = _aboutWindowFactory?.Invoke();
                    aboutWindow?.ShowDialog(this);
                }),
            });

            menuItems.Add(new MenuItem {
                Header = "Help",
                Command = ReactiveCommand.Create(() => {
                    UnselectControls();
                    ShowHelpPopup();
                }),
            });

            var menu = new ContextMenu {
                ItemsSource = menuItems,
            };
            menu.Open(target);
        }
    }

    private void ChangeZIndex(PanelItem item, int newZIndex) {
        item.ZIndex = newZIndex;
        _sensorPanelService?.SavePanel();
        UnselectControls();
    }

    private void OpenEditPanel() {
        if ( _editWindowOpen == null ) {
            _editWindowOpen = _editPanelWindowFactory?.Invoke();

            if ( _editWindowOpen != null ) {
                ( _editWindowOpen as EditPanelWindow )!.MainWindow = this;
                _editWindowOpen.Show();
                _editWindowOpen.Closed += (_, _) => _editWindowOpen = null;
            }
        }
        else {
            _editWindowOpen.Activate();
        }
    }

    private async void OpenAddPanelItem(Point point) {
        if ( _editWindowOpen == null ) {
            _editWindowOpen = _panelItemFormWindowFactory?.Invoke(null);

            if ( _editWindowOpen != null ) {
                PanelItem createdPanelItem = ( _editWindowOpen as PanelItemFormWindow )!.PanelItem;

                createdPanelItem.X = ( int ) point.X;
                createdPanelItem.Y = ( int ) point.Y;

                if ( SelectedItem != null ) {
                    createdPanelItem.ZIndex = SelectedItem.ZIndex + 1;
                }

                var item = await _editWindowOpen.ShowDialog<PanelItem?>(this);

                if ( item != null ) {
                    _sensorPanelService?.AddNewItem(item);
                }

                _editWindowOpen = null;
                UnselectControls();
            }
        }
        else {
            _editWindowOpen.Activate();
        }
    }

    private async void OpenEditPanelItem(PanelItem selectedItem) {
        if ( _editWindowOpen == null ) {
            _editWindowOpen = _panelItemFormWindowFactory?.Invoke(selectedItem);

            PanelItem originalItem = selectedItem;
            PanelItem clone = selectedItem.Clone();

            if ( _editWindowOpen != null ) {
                var item = await _editWindowOpen.ShowDialog<PanelItem?>(this);

                if ( item != null ) {
                    _sensorPanelService?.EditItem(item, clone);
                }
                else {
                    PanelItemGroup? parent = originalItem.Parent;
                    _sensorPanelService?.RemoveItem(originalItem, false, false);
                    _sensorPanelService?.AddNewItem(clone, parent, false);
                    if ( parent == null ) {
                        _sensorPanelService?.SortItems();
                    }
                }

                _editWindowOpen = null;
                UnselectControls();
            }
        }
        else {
            _editWindowOpen.Activate();

            if ( _editWindowOpen is EditPanelWindow editWindow ) {
                editWindow.SelectedItem = selectedItem;
                editWindow.OpenModifyItemDialog();
            }
        }
    }

    private async void OpenRemovePanelItem(PanelItem item) {
        IMsBox<ButtonResult> confirmationBox = MessageBoxManager
            .GetMessageBoxStandard(
                "Confirmation",
                $"Do you confirm the deletion of {item.Description}?",
                ButtonEnum.YesNo);

        ButtonResult result = await confirmationBox.ShowAsPopupAsync(this);

        if ( result == ButtonResult.Yes ) {
            _sensorPanelService?.RemoveItem(item);
        }
        else {
            UnselectControls();
        }
    }

#region Draw items on canvas

    /// <summary>
    ///     This is an ugly thing to not break SensorPanelService.SortItems
    /// </summary>
    public static bool IgnoreCollectionChanged { get; set; }

    private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e) {
        if ( IgnoreCollectionChanged ) return;

        if ( e.NewItems != null ) {
            foreach ( PanelItem item in e.NewItems ) {
                AddToCanvas(item);
            }
        }

        if ( e.OldItems != null ) {
            foreach ( PanelItem item in e.OldItems ) {
                RemoveFromCanvasRecursive(item);
            }
        }

        TrackSensorsValue();
    }

    private void AddToCanvas(PanelItem item) {
        AddToCanvas(CanvasPanel, item);
    }

    private void AddToCanvas(Canvas host, PanelItem item) {
        if ( item is PanelItemGroup group ) {
            var innerCanvas = new Canvas();
            var border = new Border {
                DataContext = group,
                Child = innerCanvas,
                Background = Brushes.Transparent,
            };

            border.Name = MountNameForControl(group, false);
            border.Bind(Canvas.LeftProperty, new Binding(nameof(PanelItem.X)));
            border.Bind(Canvas.TopProperty, new Binding(nameof(PanelItem.Y)));
            border.Bind(ZIndexProperty, new Binding(nameof(PanelItem.ZIndex)));
            host.Children.Add(border);
            _controlsById[group.Id] = border;

            var handler = new NotifyCollectionChangedEventHandler(( _, args ) => OnGroupChildrenChanged(innerCanvas, args));
            _groupChildrenHandlers[group] = handler;
            group.Children.CollectionChanged += handler;

            foreach ( PanelItem child in group.Children ) {
                AddToCanvas(innerCanvas, child);
            }

            return;
        }

        var panel = new Grid {
            ColumnDefinitions = new ColumnDefinitions {
                new[] {
                    new ColumnDefinition { Width = GridLength.Star }, new ColumnDefinition { Width = GridLength.Auto },
                },
            },
        };
        Control? control = null;

        switch ( item ) {
            case IPanelItemText itemText:
                control = new Label { DataContext = itemText };

                control.Bind(ContentProperty, new Binding(nameof(itemText.Label)));
                control.Bind(FontSizeProperty, new Binding(nameof(itemText.FontSize)));
                control.Bind(FontFamilyProperty, new Binding(nameof(itemText.FontFamily)));
                control.Bind(ForegroundProperty, new Binding(nameof(itemText.ForegroundBrush)));
                break;
            case PanelItemImage itemImage:
                control = new Image { DataContext = itemImage, Stretch = Stretch.Uniform };

                control.Bind(Image.SourceProperty, new Binding(nameof(itemImage.ImageBitmap)));
                break;
            case PanelItemChart itemChart:
                control = new CartesianChart { DataContext = itemChart, AnimationsSpeed = TimeSpan.Zero };
                control.Bind(CartesianChart.YAxesProperty, new Binding(nameof(itemChart.YAxes)));
                control.Bind(CartesianChart.XAxesProperty, new Binding(nameof(itemChart.XAxes)));
                control.Bind(CartesianChart.SeriesProperty, new Binding(nameof(itemChart.Series)));
                control.Bind(BackgroundProperty, new Binding(nameof(itemChart.BackgroundBrush)));

                break;
        }

        if ( control != null ) {
            control.Name = MountNameForControl(item, false);

            var border = new Border {
                DataContext = item,
                BorderThickness = new Thickness(0),
                Child = panel,
            };

            host.Children.Add(border);

            border.Bind(ZIndexProperty, new Binding(nameof(item.ZIndex)));
            border.Bind(Canvas.LeftProperty, new Binding(nameof(item.X)));
            border.Bind(Canvas.TopProperty, new Binding(nameof(item.Y)));
            border.Bind(OpacityProperty, new Binding(nameof(item.EffectiveOpacity)));

            panel.Children.Add(control);

            if ( item is PanelItemValue itemValue ) {
                panel.Children.Add(CreateUnitLabel(itemValue));

                control.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Right);
            }

            _controlsById[item.Id] = border;

            if ( item is IPanelItemHorizontalSizeable ) {
                panel.Bind(WidthProperty, new Binding(nameof(IPanelItemHorizontalSizeable.Width)));
            }

            if ( item is IPanelItemVerticalSizeable ) {
                panel.Bind(HeightProperty, new Binding(nameof(IPanelItemVerticalSizeable.Height)));
            }

            if ( item is IPanelItemTextAlignment ) {
                control.Bind(TextBlock.TextAlignmentProperty,
                    new Binding(nameof(IPanelItemTextAlignment.TextAlignment)));
            }

            if ( item is IPanelItemText ) {
                control.InvalidateMeasure();
                control.Measure(CanvasPanel.Bounds.Size);
            }
        }
    }

    private void OnGroupChildrenChanged(Canvas innerCanvas, NotifyCollectionChangedEventArgs e) {
        if ( e.NewItems != null ) {
            foreach ( PanelItem child in e.NewItems ) {
                AddToCanvas(innerCanvas, child);
            }
        }

        if ( e.OldItems != null ) {
            foreach ( PanelItem child in e.OldItems ) {
                RemoveFromCanvasRecursive(child);
            }
        }
    }

    private void RemoveFromCanvasRecursive(PanelItem item) {
        if ( item is PanelItemGroup group ) {
            if ( _groupChildrenHandlers.Remove(group, out NotifyCollectionChangedEventHandler? handler) ) {
                group.Children.CollectionChanged -= handler;
            }

            foreach ( PanelItem child in group.Children.ToList() ) {
                RemoveFromCanvasRecursive(child);
            }
        }

        if ( _controlsById.Remove(item.Id, out Border? border) ) {
            RemoveBorderFromVisualParent(border);
        }
    }

    private static void RemoveBorderFromVisualParent(Border border) {
        if ( border.Parent is Panel panel ) {
            panel.Children.Remove(border);
        }
    }

    private Label CreateUnitLabel(PanelItemValue item) {
        var label = new Label { DataContext = item };

        label.Bind(IsVisibleProperty, new Binding(nameof(item.ShowUnit)));
        label.Bind(ContentProperty, new Binding(nameof(item.DisplayedUnitSymbol)));
        label.Bind(FontSizeProperty, new Binding(nameof(item.FontSize)));
        label.Bind(FontFamilyProperty, new Binding(nameof(item.FontFamily)));
        label.Bind(ForegroundProperty, new Binding(nameof(item.UnitForegroundBrush)));
        label.SetValue(Grid.ColumnProperty, 1);
        label.Name = MountNameForControl(item, true);
        label.Margin = new Thickness(5, 0, 0, 0);

        return label;
    }

#endregion

    private string MountNameForControl(PanelItem item, bool isForUnitLabel) {
        string name = "$-" + item.Id + "-$" + item.Description;

        if ( isForUnitLabel ) {
            name += "-Unit";
        }

        return name;
    }

    private PanelItem? GetPanelItemFromControlName(Control? control) {
        string? name = GetFirstControlName(control);
        if ( name == null ) return null;

        const string pattern = @"\$-(.*?)-\$";
        Match match = Regex.Match(name, pattern);

        if ( match.Success ) {
            string id = match.Groups[1].Value;

            return _sensorPanelService?.GetItemById(id);
        }

        return null;
    }

    private string? GetFirstControlName(StyledElement? control) {
        if ( control == null ) return null;

        if ( !string.IsNullOrEmpty(control.Name) && control.Name.StartsWith("$-", StringComparison.Ordinal) ) {
            return control.Name;
        }

        return GetFirstControlName(control.Parent);
    }

    private async void ShowHelpPopup() {
        IMsBox<string>? popup = MessageBoxManager
            .GetMessageBoxCustom(
                new MessageBoxCustomParams {
                    ButtonDefinitions = new List<ButtonDefinition> {
                        new() { Name = "Ok", IsDefault = true },
                        new() { Name = "GitHub" },
                    },
                    ContentTitle = "Help",
                    ContentMessage = """
                                     Click with the right mouse button on panel to add/edit/remove new items.
                                     You can also drag items using ctrl.
                                     Needing more help? Go to our github :)
                                     """,
                });

        string choise = await popup.ShowAsPopupAsync(this);

        if ( choise == "GitHub" ) {
            _utilService.OpenGithub(this);
        }
    }
}
