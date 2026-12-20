using CollectionPin.Scripts;
using HarmonyLib;
using UnityEngine;

namespace CollectionPin.Patchs
{
    [HarmonyPatch(typeof(FullQuestBase))]
    public static class FullQuestBasePatch
    {
        [HarmonyPatch(nameof(FullQuestBase.BeginQuest))]
        [HarmonyPrefix]
        private static void BeginQuest(FullQuestBase __instance, out bool __state)
        {
            __state = __instance.IsAccepted;
        }

        [HarmonyPatch(nameof(FullQuestBase.BeginQuest))]
        [HarmonyPostfix]
        private static void BeginQuest(FullQuestBase __instance, bool __state)
        {
            if (__state || !__instance.IsAccepted)
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log("Quest accepted: " + __instance.name);
            CollectionPinManager.RefreshVisiblePins();
        }

        [HarmonyPatch(nameof(FullQuestBase.TryEndQuest))]
        [HarmonyPrefix]
        private static void TryEndQuest(FullQuestBase __instance, out bool __state)
        {
            __state = __instance.IsCompleted;
        }

        [HarmonyPatch(nameof(FullQuestBase.TryEndQuest))]
        [HarmonyPostfix]
        private static void TryEndQuest(FullQuestBase __instance, bool __result, bool __state)
        {
            if (__state || !__result || !__instance.IsCompleted)
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log("Quest completed: " + __instance.name);
            CollectionPinManager.RefreshVisiblePins();
        }
    }
}
