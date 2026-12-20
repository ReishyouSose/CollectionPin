using CollectionPin.Scripts;
using HarmonyLib;
using UnityEngine;

namespace CollectionPin.Patchs
{
    [HarmonyPatch(typeof(ToolItem))]
    public static class ToolItemPatch
    {
        [HarmonyPatch(nameof(ToolItem.Unlock))]
        [HarmonyPrefix]
        private static void Unlock(ToolItem __instance, out bool __state)
        {
            __state = __instance.IsUnlocked;
        }

        [HarmonyPatch(nameof(ToolItem.Unlock))]
        [HarmonyPostfix]
        private static void Unlock(ToolItem __instance, bool __state)
        {
            if (__state || !__instance.IsUnlocked)
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log("Unlock tool: " + __instance.name);
            CollectionPinManager.RefreshVisiblePins();
        }
    }

    [HarmonyPatch(typeof(ToolCrest))]
    public static class ToolCrestPatch
    {
        [HarmonyPatch(nameof(ToolCrest.Unlock))]
        [HarmonyPrefix]
        private static void Unlock(ToolCrest __instance, out bool __state)
        {
            __state = __instance.IsUnlocked;
        }

        [HarmonyPatch(nameof(ToolCrest.Unlock))]
        [HarmonyPostfix]
        private static void Unlock(ToolCrest __instance, bool __state)
        {
            if (__state || !__instance.IsUnlocked)
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log("Unlock crest: " + __instance.name);
            CollectionPinManager.RefreshVisiblePins();
        }
    }
}
