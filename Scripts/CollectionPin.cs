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
        public const string Version = "1.1.0.1";
        internal static BepInEx.Logging.ManualLogSource DebugLog { get; private set; } = null!;

        private void Update()
        {
            var manager = CollectionPinManager.Ins;
            if (manager == null || manager._gameMap == null)
                return;

            if (ModConfig.Ins.DebugMode.Value && Input.GetKey(KeyCode.LeftControl)
                && Input.GetKey(KeyCode.LeftShift) && Input.GetKeyDown(KeyCode.F11))
            {
                manager.SetPinPreview(!manager.PreviewAllPins);
                return;
            }

        }
        public void Awake()
        {
            ModConfig.Create(Config);
            DebugLog = Logger;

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
