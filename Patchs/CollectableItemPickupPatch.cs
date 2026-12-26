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

            // The game saves the persistent bool before EndPickup. Match the
            // registered pin now so it disappears without waiting for a map refresh.
            CollectionPinManager.Ins?.MatchPickCollectable(item.ItemData);
        }
    }
}
