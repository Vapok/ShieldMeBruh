using HarmonyLib;

namespace ShieldMeBruh.Patches;

public static class DeathEvent
{
    public static bool DeathInProgress = false;

    [HarmonyPatch(typeof(Player), nameof(Player.OnDeath))]
    private static class OnDeathEventPatch
    {
        private static void Prefix(Player __instance)
        {
            if (__instance == null || __instance != Player.m_localPlayer || ShieldMeBruh.AutoShield == null)
                return;

            DeathInProgress = true;
        }

        private static void Postfix(Player __instance, bool __runOriginal)
        {
            if (!__runOriginal || __instance == null || __instance != Player.m_localPlayer || ShieldMeBruh.AutoShield == null)
                return;

            ShieldMeBruh.AutoShield.SetShieldStatus(false);
        }

        private static void Finalizer()
        {
            DeathInProgress = false;
        }
    }

    [HarmonyPatch(typeof(TombStone), nameof(TombStone.OnTakeAllSuccess))]
    private static class TombstoneTakeAllEventPatch
    {
        private static void Postfix(TombStone __instance, bool __runOriginal)
        {
            if (!__runOriginal || Game.instance == null || __instance == null || Player.m_localPlayer == null || ShieldMeBruh.AutoShield == null)
                return;

            if (!__instance.IsOwner())
                return;

            DeathInProgress = false;
            ShieldMeBruh.AutoShield.FindMarkedShield(Player.m_localPlayer);
        }
    }
}
