using CollectionPin.Scripts;
using HarmonyLib;
using UnityEngine;

namespace CollectionPin.Patchs
{
    [HarmonyPatch(typeof(PlayerData))]
    public static class PlayerDataPatch
    {
        [HarmonyPatch(nameof(PlayerData.SetToolData))]
        [HarmonyPrefix]
        private static void SetToolData(PlayerData __instance, string toolName, out bool __state)
        {
            __state = __instance.Tools.GetData(toolName).IsUnlocked;
        }

        [HarmonyPatch(nameof(PlayerData.SetToolData))]
        [HarmonyPostfix]
        private static void SetToolData(PlayerData __instance, string toolName, bool __state)
        {
            if (__state || !__instance.Tools.GetData(toolName).IsUnlocked)
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log("Unlock tool: " + toolName);
            CollectionPinManager.RefreshVisiblePins();
        }

        [HarmonyPatch("get_nailDamage")]
        [HarmonyPostfix]
        private static void GetNailDamage(ref int __result)
        {
            if (ModConfig.Ins.DebugMode.Value && ModConfig.Ins.GodMode.Value)
                __result = 999;
        }

        [HarmonyPatch(nameof(PlayerData.TakeHealth))]
        [HarmonyPrefix]
        private static void TakeHealth(ref int amount)
        {
            if (ModConfig.Ins.DebugMode.Value && ModConfig.Ins.GodMode.Value)
                amount = 0;
        }

        [HarmonyPatch(nameof(PlayerData.SetBool))]
        [HarmonyPrefix]
        private static void SetBool(PlayerData __instance, string boolName, out bool __state)
        {
            __state = __instance.GetBool(boolName);
        }

        [HarmonyPatch(nameof(PlayerData.SetBool))]
        [HarmonyPostfix]
        private static void SetBool(PlayerData __instance, string boolName, bool value, bool __state)
        {
            bool currentValue = __instance.GetBool(boolName);
            if (__state == currentValue)
                return;

            if (CollectionPinManager.IsIgnored(boolName))
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log($"PlayerData bool changed: {boolName} = {currentValue} (was {__state})");
            CollectionPinManager.RefreshVisiblePins();
        }

        [HarmonyPatch(nameof(PlayerData.SetInt))]
        [HarmonyPrefix]
        private static void SetInt(PlayerData __instance, string intName, out int __state)
        {
            __state = __instance.GetInt(intName);
        }

        [HarmonyPatch(nameof(PlayerData.SetInt))]
        [HarmonyPostfix]
        private static void SetInt(PlayerData __instance, string intName, int value, int __state)
        {
            int currentValue = __instance.GetInt(intName);
            if (__state == currentValue || CollectionPinManager.IsIgnored(intName))
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log($"PlayerData int changed: {intName} = {currentValue} (was {__state})");
            CollectionPinManager.RefreshVisiblePins();
        }

        [HarmonyPatch(nameof(PlayerData.SetFloat))]
        [HarmonyPrefix]
        private static void SetFloat(PlayerData __instance, string floatName, out float __state)
        {
            __state = __instance.GetFloat(floatName);
        }

        [HarmonyPatch(nameof(PlayerData.SetFloat))]
        [HarmonyPostfix]
        private static void SetFloat(PlayerData __instance, string floatName, float value, float __state)
        {
            float currentValue = __instance.GetFloat(floatName);
            if (__state.Equals(currentValue))
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log($"PlayerData float changed: {floatName} = {currentValue} (was {__state})");
        }

        [HarmonyPatch(nameof(PlayerData.SetString))]
        [HarmonyPrefix]
        private static void SetString(PlayerData __instance, string stringName, out string __state)
        {
            __state = __instance.GetString(stringName);
        }

        [HarmonyPatch(nameof(PlayerData.SetString))]
        [HarmonyPostfix]
        private static void SetString(PlayerData __instance, string stringName, string value, string __state)
        {
            string currentValue = __instance.GetString(stringName);
            if (string.Equals(__state, currentValue, System.StringComparison.Ordinal))
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log($"PlayerData string changed: {stringName} = {currentValue} (was {__state})");
        }

        [HarmonyPatch(nameof(PlayerData.SetVector3))]
        [HarmonyPrefix]
        private static void SetVector3(PlayerData __instance, string vectorName, out Vector3 __state)
        {
            __state = __instance.GetVector3(vectorName);
        }

        [HarmonyPatch(nameof(PlayerData.SetVector3))]
        [HarmonyPostfix]
        private static void SetVector3(PlayerData __instance, string vectorName, Vector3 value, Vector3 __state)
        {
            Vector3 currentValue = __instance.GetVector3(vectorName);
            if (__state.Equals(currentValue))
                return;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log($"PlayerData Vector3 changed: {vectorName} = {currentValue} (was {__state})");
        }
    }
}
