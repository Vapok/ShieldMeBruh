using HarmonyLib;
using Jotunn.Managers;
using ShieldMeBruh.Features;

namespace ShieldMeBruh.Patches;

public static class MoveProtection
{
    private static int _internalPlayerMoveDepth;

    private static Inventory GetLocalPlayerInventory()
    {
        Player player = Player.m_localPlayer;
        return player != null ? player.GetInventory() : null;
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), typeof(Inventory), typeof(ItemDrop.ItemData))]
    private static class MoveItemPatch
    {
        private static void Prefix(Inventory __instance, Inventory fromInventory, ItemDrop.ItemData item)
        {
            if (GUIManager.IsHeadless() || DeathEvent.DeathInProgress)
                return;

            if (__instance == null || fromInventory == null || item == null || ShieldMeBruh.AutoShield == null)
                return;

            Inventory playerInventory = GetLocalPlayerInventory();
            if (playerInventory == null)
                return;

            if (fromInventory == playerInventory && __instance != playerInventory && AutoShield.IsMarkedShield(item))
            {
                ShieldMeBruh.AutoShield.UnmarkItemOnRemoval(item);
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int))]
    private static class MoveItemToThisPatch
    {
        private static void Prefix(Inventory __instance, Inventory fromInventory, ItemDrop.ItemData item, ref bool __state)
        {
            __state = false;

            if (GUIManager.IsHeadless() || __instance == null || fromInventory == null || item == null || ShieldMeBruh.AutoShield == null)
                return;

            Inventory playerInventory = GetLocalPlayerInventory();
            if (playerInventory == null)
                return;

            if (fromInventory == playerInventory && __instance == playerInventory)
            {
                _internalPlayerMoveDepth++;
                __state = true;
                return;
            }

            if (!DeathEvent.DeathInProgress && fromInventory == playerInventory && __instance != playerInventory && AutoShield.IsMarkedShield(item))
            {
                ShieldMeBruh.AutoShield.UnmarkItemOnRemoval(item);
            }
        }

        private static void Finalizer(bool __state)
        {
            if (__state && _internalPlayerMoveDepth > 0)
            {
                _internalPlayerMoveDepth--;
            }
        }
    }

    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem), typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(Vector2i))]
    private static class DropItemPatch
    {
        private static void Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, ref bool __state)
        {
            __state = false;

            if (GUIManager.IsHeadless() || __instance == null || fromInventory == null || item == null)
                return;

            Inventory playerInventory = GetLocalPlayerInventory();
            if (playerInventory == null)
                return;

            if (__instance.m_inventory == playerInventory && fromInventory == playerInventory)
            {
                _internalPlayerMoveDepth++;
                __state = true;
            }
        }

        private static void Finalizer(bool __state)
        {
            if (__state && _internalPlayerMoveDepth > 0)
            {
                _internalPlayerMoveDepth--;
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItem), typeof(ItemDrop.ItemData))]
    private static class RemoveItemPatch
    {
        private static void Prefix(Inventory __instance, ItemDrop.ItemData item)
        {
            if (GUIManager.IsHeadless() || _internalPlayerMoveDepth > 0 || DeathEvent.DeathInProgress)
                return;

            if (__instance == null || item == null || ShieldMeBruh.AutoShield == null)
                return;

            Inventory playerInventory = GetLocalPlayerInventory();
            if (playerInventory != null && __instance == playerInventory && AutoShield.IsMarkedShield(item))
            {
                ShieldMeBruh.AutoShield.UnmarkItemOnRemoval(item);
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveOneItem), typeof(ItemDrop.ItemData))]
    private static class RemoveOneItemPatch
    {
        private static void Prefix(Inventory __instance, ItemDrop.ItemData item)
        {
            if (GUIManager.IsHeadless() || _internalPlayerMoveDepth > 0 || DeathEvent.DeathInProgress)
                return;

            if (__instance == null || item == null || ShieldMeBruh.AutoShield == null)
                return;

            Inventory playerInventory = GetLocalPlayerInventory();
            if (playerInventory != null && __instance == playerInventory && item.m_stack <= 1 && AutoShield.IsMarkedShield(item))
            {
                ShieldMeBruh.AutoShield.UnmarkItemOnRemoval(item);
            }
        }
    }

    [HarmonyPatch(typeof(ItemStand), nameof(ItemStand.UpdateAttach))]
    private static class ItemStandUpdateAttachPatch
    {
        private static void Prefix(ZNetView ___m_nview, ItemDrop.ItemData ___m_queuedItem)
        {
            if (GUIManager.IsHeadless() || ___m_nview == null || !___m_nview.IsValid() || !___m_nview.IsOwner() || ___m_queuedItem == null || ShieldMeBruh.AutoShield == null)
                return;

            Inventory playerInventory = GetLocalPlayerInventory();
            if (playerInventory != null && playerInventory.ContainsItem(___m_queuedItem) && AutoShield.IsMarkedShield(___m_queuedItem))
            {
                ShieldMeBruh.AutoShield.UnmarkItemOnRemoval(___m_queuedItem);
            }
        }
    }

    [HarmonyPatch(typeof(ArmorStand), nameof(ArmorStand.UpdateAttach))]
    private static class ArmorStandUpdateAttachPatch
    {
        private static void Prefix(ZNetView ___m_nview, ItemDrop.ItemData ___m_queuedItem)
        {
            if (GUIManager.IsHeadless() || ___m_nview == null || !___m_nview.IsValid() || !___m_nview.IsOwner() || ___m_queuedItem == null || ShieldMeBruh.AutoShield == null)
                return;

            Inventory playerInventory = GetLocalPlayerInventory();
            if (playerInventory != null && playerInventory.ContainsItem(___m_queuedItem) && AutoShield.IsMarkedShield(___m_queuedItem))
            {
                ShieldMeBruh.AutoShield.UnmarkItemOnRemoval(___m_queuedItem);
            }
        }
    }
}
