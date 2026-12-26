using CollectionPin.Scripts.Enums;
using System;
using UnityEngine;

namespace CollectionPin.Scripts.MonoBehaviours
{
    public abstract class PinController : MonoBehaviour
    {
        public PinType Pin { get; protected set; }
        public int? Icon { get; protected set; }
        public string GetBool { get; protected set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string ID { get; set; } = string.Empty;
        public bool Collected { get; set; }
        public DataValidType ValidType { get; protected set; }
        /// <summary>检测额外条件失败时不允许显示</summary>
        public Func<PlayerData, bool>? ExtraCondition;
        /// <summary>zone 点位所属的岛名；为空表示这条点不限制在哪座岛显示</summary>
        public string? PinIsland { get; protected set; }

        /// <summary>
        /// 游戏此刻显示哪张地图，就只显示属于那张图的点。
        /// 游戏用 IsOnIslandMap 二分：在岛上只开当前岛的地图块，岛外关掉所有岛屿块。
        /// </summary>
        protected bool IsOnDisplayedIsland()
        {
            var manager = CollectionPinManager.Ins;
            if (manager == null)
                return true;

            string island = manager.CurrentIsland;
            if (string.IsNullOrEmpty(PinIsland))
                return island.Length == 0;  // 没有岛屿归属的点，只在岛外显示

            // 有岛屿归属的点：只有当游戏正显示这座岛的图时才显示
            return island.Length > 0
                && string.Equals(PinIsland.Trim(), island.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public void AnalysisData()
        {
            if (string.IsNullOrEmpty(GetBool))
            {
                Debug.Log("Empty Getbool");
                return;
            }

            string[] info = GetBool.Split('|');
            Key = info[0];

            switch (Key)
            {
                case "pdb":
                    ValidType = DataValidType.PlayerDataBool;
                    ID = info[1];
                    break;
                case "pdi" when info.Length == 3:
                    ValidType = DataValidType.PlayerDataInt;
                    Key = info[1];
                    ID = info[2];
                    break;
                case "pdi":
                    ValidType = DataValidType.PlayerDataInt;
                    Key = info[1];
                    ID = info[2];
                    break;
                case "qr":
                    ValidType = DataValidType.QuestReward;
                    ID = info[1];
                    break;
                case "inv":
                    ValidType = DataValidType.Inv;
                    ID = info[1];
                    break;
                case "qst":
                    ValidType = DataValidType.QuestState;
                    Key = info[1];
                    ID = info.Length > 2 ? info[2] : "2";
                    break;
                default:
                    switch (Pin)
                    {
                        case PinType.BoneScroll:
                        case PinType.WeaverEffigy:
                        case PinType.ChoralCommandment:
                        case PinType.RuneHarp:
                        case PinType.Cylinder:
                        case PinType.ArcanaEgg:
                            ValidType = DataValidType.Relic;
                            return;
                        case PinType.RedTool:
                        case PinType.BlueTool:
                        case PinType.YellowTool:
                            ValidType = DataValidType.Tool;
                            return;
                        case PinType.WebShot:
                            if (ExtraCondition == null)
                                break;
                            ValidType = DataValidType.Tool;
                            return;
                        case PinType.HunterV2:
                        case PinType.HunterV3:
                        case PinType.Reaper:
                        case PinType.Wanderer:
                        case PinType.Warrior:
                        case PinType.Witch:
                        case PinType.ToolMaster:
                        case PinType.Spell:
                        case PinType.Seafarer:
                            ValidType = DataValidType.Crest;
                            return;
                        case PinType.SilkHeart:
                            ValidType = DataValidType.SceneVisited;
                            return;
                        case PinType.Fish:
                            // 渔获图鉴：GetBool 直接就是 Fish 资源名（如 "Fish Blue Jelly"），不需要前缀
                            ValidType = DataValidType.Fish;
                            ID = info[0];
                            return;
                        case PinType.Container:
                            ValidType = DataValidType.Container;
                            if (info.Length > 1)
                                ID = info[1];
                            return;
                    }
                    ValidType = DataValidType.SceneData;
                    ID = info.Length == 2 ? info[1] : Pin switch
                    {
                        PinType.MaskShard => "Heart Piece",
                        PinType.SilkSpool => "Silk Spool",
                        PinType.CraftMetal => "Collectable Item Pickup - Tool Metal",
                        PinType.MossBerry => "moss_berry_fruit",
                        PinType.PollipHeart => "Nectar Pickup",
                        PinType.PlasmifiedBlood => "pustule_set_small (1)",
                        _ => "Collectable Item Pickup",
                    };
                    break;
            }
        }

        protected void SetZone(string? zone)
        {
            PinIsland = string.IsNullOrWhiteSpace(zone) ? null : zone.Trim();
        }
        public bool CollectedCheck(PlayerData pd)
        {
            switch (ValidType)
            {
                case DataValidType.SceneData:
                    var scene = SceneData.instance.persistentBools;
                    return scene.TryGetValue(Key, ID, out var data) && data.Value;
                case DataValidType.PlayerDataBool:
                    return pd.GetBool(ID);
                case DataValidType.PlayerDataInt:
                    string id = ID[1..];
                    if (!int.TryParse(id, out int value))
                    {
                        Debug.Log("pdi target parse failed");
                        break;
                    }
                    int current = pd.GetInt(Key);
                    switch (ID[0])
                    {
                        case '>':
                            return current > value;
                        case '=':
                            return current == value;
                        case '<':
                            return current < value;
                    }
                    Debug.Log("Compare char valid failed");
                    break;
                case DataValidType.Relic:
                    return pd.Relics.GetData(GetBool.StartsWith("relic|", StringComparison.Ordinal) ? ID : GetBool).IsCollected;
                case DataValidType.Inv:
                    return pd.Collectables.GetData(ID).Amount > 0;
                case DataValidType.Tool:
                    var tools = pd.Tools;
                    var keys = GetBool.StartsWith("tool|", StringComparison.Ordinal)
                        ? new[] { ID } : GetBool.Split('|');
                    foreach (var key in keys)
                    {
                        if (tools.GetData(key).IsUnlocked)
                        {
                            return true;
                        }
                    }
                    break;
                case DataValidType.Crest:
                    return pd.ToolEquips.GetData(Key).IsUnlocked;
                case DataValidType.SceneVisited:
                    return pd.scenesVisited.Contains(GetBool);
                case DataValidType.QuestReward:
                    return pd.QuestCompletionData.GetData(ID).IsCompleted;
                case DataValidType.QuestState:
                    if (!int.TryParse(ID, out int target))
                    {
                        Debug.Log("qst state parse failed");
                        return false;
                    }
                    switch (target)
                    {
                        case 0:
                            return pd.QuestCompletionData.GetData(Key).IsAccepted;
                        case 1:
                            return QuestActive(pd.QuestCompletionData.GetData(Key));
                        case 2:
                            return pd.QuestCompletionData.GetData(Key).IsCompleted;
                        case 3:
                            return !pd.QuestCompletionData.GetData(Key).IsCompleted;
                        default:
                            Debug.Log("Invalid quest state target");
                            return true;
                    }
                case DataValidType.Container:
                    return TryGetComponent<PinContainer>(out var container) && !container.Refresh();
                case DataValidType.Fish:
                    // 钓到过 = 背包里还有，或已提交到渔获板（提交会把鱼取走，Amount 归零）
                    return pd.Collectables.GetData(ID).Amount > 0 || pd.ReelbugsDeposited.GetData(ID).IsDeposited;
            }
            return false;
        }

        public Func<PlayerData, bool>? AnalysisExtra(string? Extra)
        {
            if (Extra == null)
                return null;
            string[] infos = Extra.Split('|');
            switch (infos[0])
            {
                case "meetAntMerchant":
                    return new Func<PlayerData, bool>(pd => !pd.scenesMapped.Contains("Ant_Merchant_left") || pd.SeenAntMerchantDead);
                case "antMerchantAlive":
                    return new Func<PlayerData, bool>(pd => !pd.scenesMapped.Contains("Ant_Merchant_left") && !pd.SeenAntMerchantDead);
                case "noBoat":
                    return new Func<PlayerData, bool>(pd => pd.BayBoatbugTargetScene != "Bay_01" && !pd.UnlockedBaySubmersible);
                case "hasBoat":
                    return new Func<PlayerData, bool>(pd => pd.BayBoatbugTargetScene == "Bay_01" || pd.UnlockedBaySubmersible);
                case "airshipFallDown":
                    return new Func<PlayerData, bool>(pd => pd.bayPirateBossFinalEncountered && pd.bayHugeGullChasedFromTavern);
                case "bayPeace":
                    return new Func<PlayerData, bool>(pd => pd.BoatbugReturned && pd.defeatedBayGull);
            }

            if (infos.Length < 2 || string.IsNullOrWhiteSpace(infos[1]))
            {
                if (ModConfig.Ins.DebugMode.Value)
                    Debug.LogWarning($"CollectionPin: Extra \"{Extra}\" 缺少参数，已忽略");
                return null;
            }
            string key = infos[1];
            switch (infos[0])
            {
                case "pdb":
                    bool target = infos.Length < 3;// 没有指定目标值时默认 true，但是有指定目标就是有3个参数了
                    return new Func<PlayerData, bool>(pd => pd.GetBool(key) == target);
                case "pdi":
                    if (!int.TryParse(infos[2][1..], out int value))
                    {
                        Debug.Log("pdi params not enough");
                        break;
                    }
                    switch (infos[2][0])
                    {
                        case '>':
                            return new Func<PlayerData, bool>(pd => pd.GetInt(key) > value);
                        case '=':
                            return new Func<PlayerData, bool>(pd => pd.GetInt(key) == value);
                        case '<':
                            return new Func<PlayerData, bool>(pd => pd.GetInt(key) < value);
                    }
                    Debug.Log("Compare char valid failed");
                    break;
                case "qst":
                    if (infos.Length < 3)
                    {
                        value = 0;
                    }
                    else if (!int.TryParse(infos[2], out value))
                    {
                        Debug.Log("Quest state parse failed");
                        break;
                    }
                    switch (value)
                    {
                        case 0:
                            return new Func<PlayerData, bool>(pd => pd.QuestCompletionData.GetData(key).IsAccepted);
                        case 1:
                            return new Func<PlayerData, bool>(pd => QuestActive(pd.QuestCompletionData.GetData(key)));
                        case 2:
                            return new Func<PlayerData, bool>(pd => pd.QuestCompletionData.GetData(key).IsCompleted);
                        case 3:
                            return new Func<PlayerData, bool>(pd => !pd.QuestCompletionData.GetData(key).IsCompleted);
                    }
                    Debug.Log("Invalid quest state target");
                    break;
                case "tool":
                    return new Func<PlayerData, bool>(pd => pd.Tools.GetData(key).IsUnlocked);
                case "inv":
                    if (!int.TryParse(infos[2], out value))
                    {
                        Debug.Log("Inv target valid failed");
                        break;
                    }
                    return new Func<PlayerData, bool>(pd => pd.Collectables.GetData(key).Amount >= value);
            }

            // 兼容旧版手动目录；新目录把岛屿归属写在 Zone 字段。
            if (string.Equals(infos[0], "zone", StringComparison.OrdinalIgnoreCase))
            {
                SetZone(infos.Length > 1 ? infos[1] : null);
                return null;
            }

            return null;
        }
        public static bool QuestActive(QuestCompletionData.Completion quest)
            => quest.IsAccepted && !quest.IsCompleted;

        public override string ToString()
        {
            return $"Pin:{Pin}  GetBool:{GetBool}";
        }
    }
}
