using CollectionPin.Scripts;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace CollectionPin.Patchs
{
    [HarmonyPatch(typeof(CollectableItem))]
    public static class CollectableItemPatch
    {
        private static readonly Dictionary<string, int> reelbugOrder = BuildReelbugOrder();

        private static Dictionary<string, int> BuildReelbugOrder()
        {
            var order = new Dictionary<string, int>(System.StringComparer.Ordinal);
            var lists = Resources.FindObjectsOfTypeAll<CollectableItemReelbugList>();
            foreach (var list in lists)
            {
                int index = 0;
                foreach (var reelbug in list.GetReelbugItems())
                {
                    if (!order.ContainsKey(reelbug.name))
                        order.Add(reelbug.name, index);
                    index++;
                }
                if (order.Count > 0)
                    break;
            }
            return order;
        }

        [HarmonyPatch(nameof(CollectableItem.Collect))]
        [HarmonyPrefix]
        private static void Collect(CollectableItem __instance, out int __state)
        {
            __state = __instance.GetSavedAmount();
        }

        [HarmonyPatch(nameof(CollectableItem.Collect))]
        [HarmonyPostfix]
        private static void Collect(CollectableItem __instance, int __state)
        {
            int currentAmount = __instance.GetSavedAmount();
            if (currentAmount == __state)
                return;

            if (__instance is CollectableItemReelbug
                && __state <= 1 && currentAmount > __state
                && !PlayerData.instance.ReelbugsDeposited.GetData(__instance.name).IsDeposited
                && ModConfig.Ins.DebugMode.Value)
            {
                string order = reelbugOrder.TryGetValue(__instance.name, out int index)
                    ? index.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : "unknown";
                Scripts.CollectionPin.DebugLog.LogInfo($"[NewFishPopup] id={__instance.name} boardOrder={order}");
            }

            string name = __instance.name;
            //Debug.Log(name);
            string id = name switch
            {
                "Mossberry" => "moss_berry_fruit",
                "Shell Flower" => "Nectar Pickup",
                "Plasmium" => "pustule_set_small (1)",
                _ => string.Empty
            };
            if (!string.IsNullOrEmpty(id))
            {
                var objs = Object.FindObjectsByType<PersistentBoolItem>(FindObjectsSortMode.None);
                foreach (var obj in objs)
                {
                    if (obj.ItemData.ID != id)
                        continue;

                    CollectionPinManager.Ins.MatchPickCollectable(obj.ItemData);
                    break;
                }
            }
        }
    }
}
