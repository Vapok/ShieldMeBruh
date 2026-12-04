using HarmonyLib;
using ShieldMeBruh.Features;

namespace ShieldMeBruh.Patches;

public static class Humanoid_Patches
{
    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
    private static class HumanoidEquipItemPatch
    {
        private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, ref bool __result,
            ItemDrop.ItemData ___m_leftItem, bool __runOriginal)
        {
            Player player = __instance as Player;
            if (player == null || player != Player.m_localPlayer || player.m_inventory == null || item == null || item.m_shared == null || ShieldMeBruh.AutoShield == null || !ShieldMeBruh.AutoShield.FeatureInitialized || !__runOriginal)
                return;

            if (ShieldMeBruh.WeaponExclusion != null && ShieldMeBruh.WeaponExclusion.IsExcluded(item))
                return;

            if (__result && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon && ___m_leftItem == null)
            {
                ItemDrop.ItemData markedShield = ShieldMeBruh.AutoShield.FindMarkedShield(player);
                if (markedShield != null)
                {
                    player.EquipItem(markedShield);
                }
            }
        }
    }

    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UnequipItem))]
    private static class HumanoidUnequipItemPatch
    {
        private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, ItemDrop.ItemData ___m_leftItem, bool __runOriginal)
        {
            Player player = __instance as Player;
            if (player == null || player != Player.m_localPlayer || player.m_inventory == null || item == null || item.m_shared == null || ___m_leftItem == null || ___m_leftItem.m_shared == null || ShieldMeBruh.AutoShield == null || !ShieldMeBruh.AutoShield.FeatureInitialized || !__runOriginal)
                return;

            if (ShieldMeBruh.WeaponExclusion != null && ShieldMeBruh.WeaponExclusion.IsExcluded(item))
                return;

            if (ShieldMeBruh.AutoShield.EnableAutoUnequip != null &&
                ShieldMeBruh.AutoShield.EnableAutoUnequip.Value &&
                item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon)
            {
                ItemDrop.ItemData markedShield = ShieldMeBruh.AutoShield.FindMarkedShield(player);
                if (markedShield != null && ___m_leftItem == markedShield)
                {
                    player.UnequipItem(markedShield);
                }
            }
        }
    }
}
