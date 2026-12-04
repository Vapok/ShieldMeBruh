using HarmonyLib;

namespace ShieldMeBruh.Patches;

public static class InventoryGrid_Patches
{
    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.UpdateGui))]
    public static class InventoryGridUpdateGuiPatch
    {
        private static bool _initializedElement;
        private static InventoryGrid _boundGrid;
        private static int _boundElementCount = -1;

        public static void ResetInitializedElement()
        {
            _initializedElement = false;
            _boundGrid = null;
            _boundElementCount = -1;
        }

        [HarmonyPriority(Priority.First)]
        private static void Prefix(InventoryGrid __instance, ref bool __state)
        {
            __state = false;

            if (__instance == null || __instance.m_inventory == null || InventoryGui.instance == null || __instance != InventoryGui.instance.m_playerGrid)
                return;

            int width = __instance.m_inventory.GetWidth();
            int height = __instance.m_inventory.GetHeight();

            if (__instance.m_width != width || __instance.m_height != height || !_initializedElement || _boundGrid != __instance)
            {
                __state = true;
                _initializedElement = false;
            }
        }

        private static void Postfix(InventoryGrid __instance, ref bool __state, bool __runOriginal)
        {
            if (!__runOriginal || __instance == null || InventoryGui.instance == null || __instance != InventoryGui.instance.m_playerGrid)
                return;

            if (ShieldMeBruh.WeaponExclusion != null)
                ShieldMeBruh.WeaponExclusion.UpdateGridElements(__instance);

            if (ShieldMeBruh.AutoShield != null)
                ShieldMeBruh.AutoShield.UpdateGridElements(__instance);

            int elementCount = __instance.m_elements != null ? __instance.m_elements.Count : 0;
            if (!__state && _boundElementCount == elementCount)
                return;

            if (__instance.m_elements != null && ShieldMeBruh.AutoShield != null)
            {
                for (int i = 0; i < __instance.m_elements.Count; i++)
                {
                    InventoryElement element = __instance.m_elements[i];
                    if (element == null || element.gameObject == null)
                        continue;

                    UIInputHandler inputHandler = element.gameObject.GetComponentInChildren<UIInputHandler>();
                    if (inputHandler != null)
                    {
                        inputHandler.m_onMiddleDown -= ShieldMeBruh.AutoShield.OnMiddleClick;
                        inputHandler.m_onMiddleDown += ShieldMeBruh.AutoShield.OnMiddleClick;
                    }
                }
            }

            _boundGrid = __instance;
            _boundElementCount = elementCount;
            _initializedElement = true;
        }
    }
}
