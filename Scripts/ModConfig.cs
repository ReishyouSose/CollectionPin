using BepInEx.Configuration;
using CollectionPin.Scripts.Enums;
using System;
using System.Collections.Generic;

namespace CollectionPin.Scripts
{
    public class ModConfig
    {
        internal static ModConfig Ins { get; private set; } = null!;
        public ConfigEntry<bool> DebugMode;
        public ConfigEntry<bool> GodMode;
        public ConfigEntry<bool> MapLock;
        public ConfigEntry<bool> AbilityLock;
        public ConfigEntry<bool> ExtraLock;
        public ConfigEntry<bool> ToolExplicit;
        public ConfigEntry<bool> FishExplicit;
        public ConfigEntry<bool> PinsAbovePlayer;
        public Dictionary<PinType, ConfigEntry<bool>> PinsFilter;
        public ModConfig(ConfigFile file)
        {
            Ins = this;
            DebugMode = file.Bind("General", "DebugMode", false,
                "启用地图图钉编辑快捷键和存档数据变更日志。\nEnable map pin editing shortcuts and player data change logs.");
            GodMode = file.Bind("General", "GodMode", false,
                "与 DebugMode 同时开启时启用 999 钉伤害和免伤。\nRequires DebugMode to enable 999 nail damage and invulnerability.");
            MapLock = file.Bind("Lock", "Map", true, "Hide when hasn't map\n未获得地图时隐藏标记");
            AbilityLock = file.Bind("Lock", "Ability", true, "Hide when ability is lock\n未获得能力时隐藏");
            ExtraLock = file.Bind("Lock", "Extra", true, "Hide when extra conditions not met\n额外条件不满足时隐藏");
            ToolExplicit = file.Bind("Explicit", "Tool", false, "Show explicit tool details\n显示具体工具贴图");
            FishExplicit = file.Bind("Explicit", "Fish", false, "Show explicit fish details\n显示具体鱼类贴图");
            PinsAbovePlayer = file.Bind("General", "PinsAbovePlayer", true,
                "图钉与地图上的玩家头像重叠时，优先显示收集钉及其容器。下次开图生效。\nDraw collection pins and their containers above the player marker. Applies when opening the map.");
            PinsFilter = new Dictionary<PinType, ConfigEntry<bool>>();
            var dict = new Dictionary<string, ConfigEntry<bool>>();
            foreach (var pin in Enum.GetValues(typeof(PinType)))
            {
                PinType pinType = (PinType)pin;
                string key = GetPinConfigKey(pinType);
                if (string.IsNullOrEmpty(key))
                    continue;
                if (!dict.TryGetValue(key, out var entry))
                    entry = file.Bind("PinsFilter", key, true);
                PinsFilter[pinType] = entry;
            }
        }
        private string GetPinConfigKey(PinType pin)
        {
            switch (pin)
            {
                case PinType.Map:
                case PinType.NewIsland:
                    return "Map";
                case PinType.NormalRod:
                case PinType.LavaRod:
                case PinType.PlasmifiedRod:
                case PinType.Fish:
                    return "Fish";
                case PinType.Unknown:
                case PinType.Container:
                    return string.Empty;
            }
            int type = (int)pin;
            int row = type / 9;
            switch (row)
            {
                // 消耗品 / 任务类：浆果、机心、食物、鱼
                case 3:
                case 4:
                case 5:
                    return "Quest";
                // 遗物：骨卷轴 … 神秘蛋
                case 6:
                    return "Relic";
                // 钥匙类：石板、钥匙、饵、挂坠
                case 7:
                case 8:
                    return "KeyItem";
                // 纹章
                case 9:
                    return "Crest";
                default:
                    return pin.ToString();
            }
        }
        private static bool InRange(int pin, PinType left, PinType right)
            => (int)left <= pin && pin <= (int)right;
        public static void Create(ConfigFile file)
        {
            Ins = new ModConfig(file);
        }
    }
}
