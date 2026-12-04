using System;
using Avalonia.Media;
using DravusSensorPanel.Enums;
using DravusSensorPanel.Models.Dtos;
using ReactiveUI.Reactive;

namespace DravusSensorPanel.Models;

public interface IPanelItemSizeable : IPanelItemHorizontalSizeable, IPanelItemVerticalSizeable {
    public new int Width { get; set; }
    public new int Height { get; set; }
}

public interface IPanelItemHorizontalSizeable {
    public int Width { get; set; }
}

public interface IPanelItemVerticalSizeable {
    public int Height { get; set; }
}

public interface IPanelItemTextAlignment {
    public TextAlignment TextAlignment { get; set; }
}

public interface IPanelItemText {
    // TODO: FontStyle (normal, italic, oblic)
    // TODO: FontWeight
    // TODO: Border
    string Label { get; }
    int FontSize { get; set; }
    FontFamily FontFamily { get; set; }
    Color Foreground { get; set; }

    IBrush ForegroundBrush { get; }
}

public interface IPanelItemEditableText : IPanelItemText {
    new string Label { get; set; }
}

public abstract class PanelItem : SuperReactiveObject, IDisposable {
    private string _description = string.Empty;
    private int _zIndex;
    private int _x;
    private int _y;
    private int _sort;
    private int _transparency;
    private PanelItemGroup? _parent;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>When set, <see cref="X"/>, <see cref="Y"/> and <see cref="Transparency"/> are relative to this parent group.</summary>
    public PanelItemGroup? Parent {
        get => _parent;
        internal set {
            if ( !SetField(ref _parent, value) ) return;
            NotifySubtreePlacementMetrics();
        }
    }

    public int EffectiveX => X + ( Parent?.EffectiveX ?? 0 );

    public int EffectiveY => Y + ( Parent?.EffectiveY ?? 0 );

    /// <summary>Transparency values along the parent chain are summed (0–100).</summary>
    public int EffectiveTransparency => Math.Min(100, Transparency + ( Parent?.EffectiveTransparency ?? 0 ));

    public double EffectiveOpacity => 1d - ( EffectiveTransparency / 100d );

    public int ZIndex {
        get => _zIndex;
        set => SetField(ref _zIndex, value);
    }

    public int X {
        get => _x;
        set {
            if ( !SetField(ref _x, value) ) return;
            XChanged(_x);
            NotifyPlacementMetricsAfterSelfChange();
        }
    }

    public int Y {
        get => _y;
        set {
            if ( !SetField(ref _y, value) ) return;
            YChanged(_y);
            NotifyPlacementMetricsAfterSelfChange();
        }
    }


    public int Sort {
        get => _sort;
        set {
            if ( !SetField(ref _sort, value) ) return;
            YChanged(_sort);
        }
    }

    public abstract SensorPanelItemType Type { get; }

    public string Description {
        get => _description;
        set => SetField(ref _description, value);
    }

    public int Transparency {
        get => _transparency;
        set {
            int normalized = Math.Clamp(value, 0, 100);
            if ( !SetField(ref _transparency, normalized) ) return;
            NotifyPlacementMetricsAfterSelfChange();
        }
    }

    public double Opacity => EffectiveOpacity;

    protected void NotifyOwnPlacementMetrics() {
        this.RaisePropertyChanged(nameof(EffectiveX));
        this.RaisePropertyChanged(nameof(EffectiveY));
        this.RaisePropertyChanged(nameof(EffectiveTransparency));
        this.RaisePropertyChanged(nameof(EffectiveOpacity));
        this.RaisePropertyChanged(nameof(Opacity));
    }

    protected void NotifyPlacementMetricsAfterSelfChange() {
        NotifyOwnPlacementMetrics();
        if ( this is PanelItemGroup group ) {
            foreach ( PanelItem child in group.Children ) {
                child.NotifySubtreePlacementMetrics();
            }
        }
    }

    internal void NotifySubtreePlacementMetrics() {
        NotifyOwnPlacementMetrics();
        if ( this is PanelItemGroup group ) {
            foreach ( PanelItem child in group.Children ) {
                child.NotifySubtreePlacementMetrics();
            }
        }
    }

    public virtual void Reload() {
    }

    public virtual void Dispose() {
    }

    public abstract PanelItem Clone();

    public abstract PanelItemDto ToDto();

    protected virtual void XChanged(int newX) {
    }

    protected virtual void YChanged(int newY) {
    }
}
