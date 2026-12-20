using CollectionPin.Scripts;
using HarmonyLib;
using UnityEngine;

namespace CollectionPin.Patchs
{
    [HarmonyPatch(typeof(CollectableItemPickup))]
    public static class CollectableItemPickupPatch
    {
        [HarmonyPatch(nameof(CollectableItemPickup.EndPickup))]
        [HarmonyPostfix]
        private static void EndPickup(CollectableItemPickup __instance, bool didPickup)
        {
            if (!didPickup)
                return;

            if (!__instance.TryGetComponent<PersistentBoolItem>(out var item))
                return;

            var data = item.itemData;
            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log($"Pickup {data.SceneName} {data.ID}");
            CollectionPinManager.Ins.MatchCollectable(item.itemData);
        }
    }
}
