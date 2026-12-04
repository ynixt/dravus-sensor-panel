using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using DravusSensorPanel.Models;
using DravusSensorPanel.Models.Dtos;
using DravusSensorPanel.Models.Sensors;
using DravusSensorPanel.Views.Windows;

namespace DravusSensorPanel.Services;

public class SensorPanelService {
    private SensorPanel? _sensorPanel;
    private readonly StartupService? _startupService;

    public SensorPanel SensorPanel {
        get => _sensorPanel!;
        private set => _sensorPanel = value;
    }


    private readonly SensorPanelFileService _sensorPanelFileService;

    public SensorPanelService(SensorPanelFileService sensorPanelFileService, StartupService? startupService) {
        _sensorPanelFileService = sensorPanelFileService;
        _startupService = startupService;
    }

    public PanelItem? GetItemById(string id) {
        return _sensorPanel == null ? null : PanelItemHierarchy.FindById(_sensorPanel.Items, id);
    }

    public async Task LoadSensorPanelAsync(Func<Task<bool>> confirmMigration) {
        Screen display = GetPrimaryDisplay() ?? GetAllDisplays()[0];
        SensorPanelDto? panel = await _sensorPanelFileService.LoadWithMigrationAsync(
            SensorPanelFileService.DefaultSensorPanelPath, confirmMigration);

        SensorPanel = panel?.ToModel() ?? new SensorPanel { Display = display };

        ChangeSensorPanelXY(SensorPanel.X, SensorPanel.Y);

        foreach ( PanelItem item in PanelItemHierarchy.Flatten(SensorPanel.Items) ) {
            if ( item is PanelItemSensor { Sensor: not null } itemSensor ) {
                itemSensor.Sensor.InUse = true;
            }
        }

        NormaliseSort();

        SensorPanel.StartWithSystem = _startupService?.IsEnabled() ?? false;
    }

    public void InstallImportedPanel(string filePath) {
        Screen display = GetPrimaryDisplay() ?? GetAllDisplays()[0];
        int displayIndex = GetAllDisplays().ToList().IndexOf(display);
        _sensorPanelFileService.InstallImportedPanel(filePath, displayIndex);
    }

    public void ChangeSensorPanelXY(int x, int y) {
        int panelW = SensorPanel.Width;
        int panelH = SensorPanel.Height;

        SensorPanel.X = Math.Clamp(
            x,
            0,
            Math.Max(SensorPanel.Display.WorkingArea.Width - panelW, 0)
        );

        SensorPanel.Y = Math.Clamp(
            y,
            0,
            Math.Max(SensorPanel.Display.WorkingArea.Height - panelH, 0)
        );
    }

    public void SavePanel(string filePath = SensorPanelFileService.DefaultSensorPanelPath) {
        SensorPanelDto panel = SensorPanel.ToDto();
        _sensorPanelFileService.Save(panel, filePath);
        if ( filePath == SensorPanelFileService.DefaultSensorPanelPath ) {
            SensorPanel.SdkVersion = panel.SdkVersion;
        }
    }

    public void SortItems() {
        MainWindow.IgnoreCollectionChanged = true;
        List<PanelItem> sorted = SensorPanel.Items.OrderBy(item => item.Sort).ToList();
        SensorPanel.Items.Clear();
        foreach ( PanelItem item in sorted ) {
            SensorPanel.Items.Add(item);
        }

        MainWindow.IgnoreCollectionChanged = false;
    }

    private void NormaliseSort() {
        int i = 0;
        foreach ( PanelItem item in SensorPanel.Items.OrderBy(it => it.Sort) ) {
            item.Sort = i++;
        }
    }

    public void UpSortItem(PanelItem item) {
        if ( item.Sort == 0 ) return;

        item.Sort--;

        IEnumerable<PanelItem> conflicting = SensorPanel.Items.Where(i => i.Sort == item.Sort && i != item);
        int i = item.Sort + 1;

        foreach ( PanelItem panelItem in conflicting ) {
            panelItem.Sort = i++;
        }

        SortItems();
        NormaliseSort();
        SavePanel();
    }

    public void DownSortItem(PanelItem item) {
        if ( item.Sort == SensorPanel.Items.Count - 1 ) return;

        item.Sort++;

        IEnumerable<PanelItem> conflicting = SensorPanel.Items.Where(i => i.Sort == item.Sort && i != item);
        int i = item.Sort - 1;

        foreach ( PanelItem panelItem in conflicting ) {
            panelItem.Sort = i--;
        }

        SortItems();
        NormaliseSort();
        SavePanel();
    }

    public void AddNewItem(PanelItem item, bool persist = true) {
        AddNewItem(item, null, persist);
    }

    public void AddNewItem(PanelItem item, PanelItemGroup? parent, bool persist = true) {
        if ( parent != null ) {
            parent.Children.Add(item);
        }
        else {
            SensorPanel.Items.Add(item);
        }

        if ( item is PanelItemSensor { Sensor: not null } itemSensor ) {
            itemSensor.Sensor.InUse = true;
        }

        item.Reload();

        if ( persist ) {
            int siblingCount = parent != null ? parent.Children.Count : SensorPanel.Items.Count;
            if ( siblingCount != 0 && item.Sort == 0 ) {
                item.Sort = siblingCount;
            }

            if ( parent == null ) {
                SortItems();
                NormaliseSort();
            }

            SavePanel();
        }
    }

    private bool CheckIfSensorIsInUse(Sensor sensor) {
        return PanelItemHierarchy.Flatten(SensorPanel.Items)
                                .FirstOrDefault(s => s is PanelItemSensor pis && pis.Sensor?.Id == sensor.Id) != null;
    }

    public void EditItem(PanelItem item, PanelItem oldItem, bool persist = true) {
        PanelItem? foundOld = PanelItemHierarchy.FindById(SensorPanel.Items, oldItem.Id);
        PanelItemGroup? parentOfOld = foundOld?.Parent;

        if ( item.Type == oldItem.Type ) {
            item.Reload();
        }
        else {
            RemoveItem(oldItem, false, false);
            AddNewItem(item, parentOfOld, false);
        }

        if ( oldItem is PanelItemSensor { Sensor: not null } oldItemSensor ) {
            oldItemSensor.Sensor.InUse = CheckIfSensorIsInUse(oldItemSensor.Sensor);
        }

        if ( item is PanelItemSensor { Sensor: not null } itemSensor ) {
            itemSensor.Sensor.InUse = CheckIfSensorIsInUse(itemSensor.Sensor);
        }

        if ( persist ) {
            SavePanel();

            if ( item is PanelItemImage itemImage && oldItem is PanelItemImage oldItemImage ) {
                if ( itemImage.ImagePath != oldItemImage.ImagePath ) {
                    DeleteImageFromItem(oldItemImage);
                }
            }
        }
    }

    /// <summary>Wraps the given items (same parent) in a new <see cref="PanelItemGroup"/> at the first item index.</summary>
    public bool TryGroupItems(IReadOnlyList<PanelItem> items) {
        if ( items.Count < 2 ) {
            return false;
        }

        PanelItemGroup? commonParent = items[0].Parent;
        if ( items.Any(i => i.Parent != commonParent) ) {
            return false;
        }

        IList<PanelItem> list = commonParent == null ? SensorPanel.Items : commonParent.Children;
        int firstIndex = items.Min(i => list.IndexOf(i));
        if ( firstIndex < 0 ) {
            return false;
        }

        int minX = items.Min(i => i.X);
        int minY = items.Min(i => i.Y);

        var group = new PanelItemGroup {
            Description = "Group",
            X = minX,
            Y = minY,
            ZIndex = items.Max(i => i.ZIndex),
            Transparency = 0,
        };

        foreach ( PanelItem member in items.OrderBy(i => list.IndexOf(i)).ToList() ) {
            member.X -= minX;
            member.Y -= minY;
            list.Remove(member);
            group.Children.Add(member);
        }

        list.Insert(firstIndex, group);

        SortItems();
        NormaliseSort();
        SavePanel();
        return true;
    }

    /// <summary>Lifts children to the group's parent and removes the group. Preserves effective position and transparency.</summary>
    public bool TryUngroup(PanelItemGroup group) {
        PanelItem? found = PanelItemHierarchy.FindById(SensorPanel.Items, group.Id);
        if ( found is not PanelItemGroup foundGroup ) {
            return false;
        }

        IList<PanelItem> list = foundGroup.Parent == null ? SensorPanel.Items : foundGroup.Parent.Children;
        int index = list.IndexOf(foundGroup);
        if ( index < 0 ) {
            return false;
        }

        List<PanelItem> children = foundGroup.Children.ToList();
        list.RemoveAt(index);

        if ( children.Count == 0 ) {
            SortItems();
            NormaliseSort();
            SavePanel();
            return true;
        }

        foreach ( PanelItem child in children ) {
            child.X += foundGroup.X;
            child.Y += foundGroup.Y;
            child.Transparency = Math.Min(100, child.Transparency + foundGroup.Transparency);
            foundGroup.Children.Remove(child);
            list.Insert(index++, child);
        }

        SortItems();
        NormaliseSort();
        SavePanel();
        return true;
    }

    public void RemoveItem(PanelItem item, bool persist = true, bool removeImage = true) {
        PanelItem? panelFound = PanelItemHierarchy.FindById(SensorPanel.Items, item.Id);

        if ( panelFound == null ) {
            return;
        }

        List<PanelItem> subtree = PanelItemHierarchy.Flatten(panelFound).ToList();
        HashSet<Sensor> sensorsToRefresh = subtree
                                           .OfType<PanelItemSensor>()
                                           .Select(p => p.Sensor)
                                           .Where(s => s != null)
                                           .Cast<Sensor>()
                                           .ToHashSet();

        if ( removeImage ) {
            foreach ( PanelItemImage imageItem in subtree.OfType<PanelItemImage>() ) {
                DeleteImageFromItem(imageItem);
            }
        }

        RemoveFromTree(panelFound);

        foreach ( Sensor sensor in sensorsToRefresh ) {
            sensor.InUse = CheckIfSensorIsInUse(sensor);
        }

        if ( persist ) {
            NormaliseSort();
            SavePanel();
        }
    }

    private void RemoveFromTree(PanelItem panelFound) {
        if ( panelFound.Parent != null ) {
            panelFound.Parent.Children.Remove(panelFound);
        }
        else {
            SensorPanel.Items.Remove(panelFound);
        }
    }

    private void DeleteImageFromItem(PanelItem item) {
        if ( item is PanelItemImage panelItemImage ) {
            if ( File.Exists(panelItemImage.ImagePath) ) {
                File.Delete(panelItemImage.ImagePath);
            }
        }
    }

    private IReadOnlyList<Screen> GetAllDisplays() {
        Window window = ( Application.Current!.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime )!
            .MainWindow!;

        return window.Screens.All;
    }

    public Screen? GetPrimaryDisplay() {
        Window window = ( Application.Current!.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime )!
            .MainWindow!;

        return window.Screens.Primary;
    }
}
