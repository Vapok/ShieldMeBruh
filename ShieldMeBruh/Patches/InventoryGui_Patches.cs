using HarmonyLib;
using ShieldMeBruh.Features;

namespace ShieldMeBruh.Patches;

public static class InventoryGui_Patches
{
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
    private static class ShowInventoryPatch
    {
        private static void Postfix(InventoryGui __instance, bool __runOriginal)
        {
            if (__runOriginal && ShieldMeBruh.AutoShield != null && __instance != null)
                ShieldMeBruh.AutoShield.SetActiveInstance(__instance.m_playerGrid);
        }
    }

    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting))]
    private static class DoCraftingPatch
    {
        private static bool _upgradingMarkedShield;
        private static bool _upgradingExcludedWeapon;
        private static Vector2i _upgradePosition = new Vector2i(-1, -1);

        private static void Prefix(InventoryGui __instance, Player player)
        {
            _upgradingMarkedShield = false;
            _upgradingExcludedWeapon = false;
            _upgradePosition = new Vector2i(-1, -1);

            if (__instance == null || __instance.m_craftUpgradeItem == null || player == null || player != Player.m_localPlayer)
                return;

            Inventory playerInventory = player.GetInventory();
            if (playerInventory == null || !playerInventory.ContainsItem(__instance.m_craftUpgradeItem))
                return;

            _upgradingMarkedShield = AutoShield.IsMarkedShield(__instance.m_craftUpgradeItem);
            _upgradingExcludedWeapon = ShieldMeBruh.WeaponExclusion != null && ShieldMeBruh.WeaponExclusion.IsExcluded(__instance.m_craftUpgradeItem);

            if (_upgradingMarkedShield || _upgradingExcludedWeapon)
            {
                _upgradePosition = __instance.m_craftUpgradeItem.m_gridPos;
            }
        }

        private static void Postfix(Player player, bool __runOriginal)
        {
            if (!__runOriginal || (!_upgradingMarkedShield && !_upgradingExcludedWeapon))
                return;

            if (player == null || player != Player.m_localPlayer || player.GetInventory() == null)
                return;

            if (_upgradePosition.x < 0 || _upgradePosition.y < 0)
                return;

            ItemDrop.ItemData upgradedItem = player.GetInventory().GetItemAt(_upgradePosition.x, _upgradePosition.y);
            if (upgradedItem == null || upgradedItem.m_shared == null)
                return;

            if (_upgradingMarkedShield && upgradedItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield && ShieldMeBruh.AutoShield != null)
            {
                AutoShield.SetShieldMarked(upgradedItem, true);
                ShieldMeBruh.AutoShield.SelectedShield = upgradedItem;
            }

            if (_upgradingExcludedWeapon &&
                upgradedItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon &&
                ShieldMeBruh.WeaponExclusion != null &&
                !ShieldMeBruh.WeaponExclusion.IsExcluded(upgradedItem))
            {
                ShieldMeBruh.WeaponExclusion.ToggleExclusion(upgradedItem);
            }
        }

        private static void Finalizer()
        {
            _upgradingMarkedShield = false;
            _upgradingExcludedWeapon = false;
            _upgradePosition = new Vector2i(-1, -1);
        }
    }
}
