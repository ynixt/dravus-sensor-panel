using System.Collections.Generic;
using System.Linq;

namespace DravusSensorPanel.Models;

public static class PanelItemHierarchy {
    public static IEnumerable<PanelItem> Flatten(IEnumerable<PanelItem> roots) {
        foreach ( PanelItem item in roots ) {
            foreach ( PanelItem flat in Flatten(item) ) {
                yield return flat;
            }
        }
    }

    public static IEnumerable<PanelItem> Flatten(PanelItem item) {
        yield return item;
        if ( item is PanelItemGroup group ) {
            foreach ( PanelItem child in group.Children ) {
                foreach ( PanelItem flat in Flatten(child) ) {
                    yield return flat;
                }
            }
        }
    }

    public static PanelItem? FindById(IEnumerable<PanelItem> roots, string id) {
        return Flatten(roots).FirstOrDefault(i => i.Id == id);
    }

    public static IEnumerable<PanelItemImage> AllImages(IEnumerable<PanelItem> roots) {
        return Flatten(roots).OfType<PanelItemImage>();
    }
}
