using UnityEngine;
using OWML.Common;

namespace CheeseTools.src.Utils {
    public static class ItemsUtil {
        public static ItemTool ItemTool => Locator.GetToolModeSwapper()?.GetItemCarryTool();

        public static void PickUpItem(OWItem item) {
            if (item == null || item.gameObject == null) {
                CheeseTools.Console.WriteLine("Item is null", MessageType.Error);
                return;
            }
            OWItem heldItem = ItemTool.GetHeldItem();
            if (heldItem != null) {
                if (heldItem.GetItemType() == item.GetItemType()) return;
                AstroObject timber = Locator.GetAstroObject(AstroObject.Name.TimberHearth);
                ItemTool.DropItemInstantly(timber.GetRootSector(), timber.transform);
            }
            ItemTool.PickUpItemInstantly(item);
        }

        public static DreamLanternItem GetDreamLantern() {
            foreach (DreamLanternItem lantern in Resources.FindObjectsOfTypeAll<DreamLanternItem>()) {
                if (lantern.IsInteractable() && lantern.GetLanternType() == DreamLanternType.Functioning) {
                    return lantern;
                }
            }
            return null;
        }

        public static WarpCoreItem GetWarpCore() {
            foreach (WarpCoreItem warpCore in Resources.FindObjectsOfTypeAll<WarpCoreItem>()) {
                if (warpCore.GetWarpCoreType() == WarpCoreType.Vessel) {
                    return warpCore;
                }
            }
            return null;
        }
    }
}
