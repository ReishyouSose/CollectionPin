using BepInEx;
using HarmonyLib;
using System;
using UnityEngine;

namespace CollectionPin.Scripts
{
    [BepInPlugin(Guid, "CollectionPin", Version)]
    public class CollectionPin : BaseUnityPlugin
    {
        public const string Guid = "Reits.CollectionPin";
        public const string Version = "1.0.3.3";
        public void Awake()
        {
            ModConfig.Create(Config);

            // 逐类打补丁：某个补丁匹配不上时只让那一个失效并记日志，
            // 不至于像 PatchAll 那样整包抛出、把剩下的补丁也全带掉
            var harmony = new Harmony(Guid);
            foreach (Type type in typeof(CollectionPin).Assembly.GetTypes())
            {
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    Logger.LogError($"补丁 {type.FullName} 未能应用: {e.Message}");
                }
            }
        }
    }
}
