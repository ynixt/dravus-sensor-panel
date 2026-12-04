using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using DravusSensorPanel.Enums;
using DravusSensorPanel.Models.Dtos;

namespace DravusSensorPanel.Models;

public sealed class PanelItemGroup : PanelItem {
    public ObservableCollection<PanelItem> Children { get; } = new();

    public override SensorPanelItemType Type => SensorPanelItemType.Group;

    public PanelItemGroup() {
        Children.CollectionChanged += OnChildrenCollectionChanged;
    }

    private void OnChildrenCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) {
        if ( e.NewItems != null ) {
            foreach ( PanelItem item in e.NewItems ) {
                item.Parent = this;
            }
        }

        if ( e.OldItems != null ) {
            foreach ( PanelItem item in e.OldItems ) {
                item.Parent = null;
            }
        }
    }

    /// <summary>Assigns <see cref="PanelItem.Parent"/> for nested descendants (e.g. after <see cref="Clone"/>).</summary>
    public void AssignParentsRecursive() {
        foreach ( PanelItem child in Children ) {
            child.Parent = this;
            if ( child is PanelItemGroup g ) {
                g.AssignParentsRecursive();
            }
        }
    }

    public override void Dispose() {
        foreach ( PanelItem child in Children.ToList() ) {
            child.Dispose();
        }

        base.Dispose();
    }

    public override PanelItem Clone() {
        var clone = new PanelItemGroup {
            Id = Id,
            X = X,
            Y = Y,
            ZIndex = ZIndex,
            Transparency = Transparency,
            Description = Description,
            Sort = Sort,
        };

        foreach ( PanelItem child in Children ) {
            clone.Children.Add(child.Clone());
        }

        clone.AssignParentsRecursive();
        return clone;
    }

    public override PanelItemGroupDto ToDto() {
        return new PanelItemGroupDto {
            Id = Id,
            X = X,
            Y = Y,
            ZIndex = ZIndex,
            Transparency = Transparency,
            Description = Description,
            Type = Type,
            Sort = Sort,
            Children = Children.Select(c => c.ToDto()).ToList(),
        };
    }
}
