using Avalonia;
using DravusSensorPanel.Models;

namespace DravusSensorPanel.Views.PanelItemsInfo;

public partial class PanelItemInfoGroup : PanelItemInfo {
    public static readonly StyledProperty<PanelItemGroup?> PanelItemProperty =
        AvaloniaProperty.Register<PanelItemInfoGroup, PanelItemGroup?>(nameof(PanelItem));

    public PanelItemGroup? PanelItem {
        get => GetValue(PanelItemProperty);
        set => SetValue(PanelItemProperty, value);
    }

    public PanelItemInfoGroup() : this(false) {
    }

    public PanelItemInfoGroup(bool editMode) : base(editMode) {
        InitializeComponent();
    }

    public override bool IsValid() {
        return PanelItem != null && PanelItem.Description.Trim().Length > 0;
    }
}
