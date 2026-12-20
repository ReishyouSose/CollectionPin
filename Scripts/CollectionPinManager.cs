using CollectionPin.Scripts.DataStruct;
using CollectionPin.Scripts.Enums;
using CollectionPin.Scripts.MonoBehaviours;
using GlobalEnums;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace CollectionPin.Scripts
{
    public class CollectionPinManager
    {
        internal static CollectionPinManager Ins = null!;
        public Dictionary<string, CollectionPinList> collectionPins = null!;
        public Dictionary<string, ContainerPinsList> containerPins = null!;
        public Dictionary<MapZone, string> zoneToMap = null!;
        public Transform collectionTransform = null!;
        public GameObject pinTemplate = null!;
        public Sprite[] sprites = null!;
        public Sprite[] tools = null!;
        public Sprite[] fishs = null!;
        public Sprite bg = null!;
        public GameMap _gameMap = null!;
        public string assetPath = string.Empty;
        public int counter;
        public CollectionPinData? copy;

        /// <summary>Icon 为 Sea 的容器：内容由所有岛屿点位动态汇总，不需要 JSON 容器数据</summary>
        private readonly List<SeaContainer> seaContainers = new List<SeaContainer>();
        private sealed class SeaContainer
        {
            public CollectionPinController Pin = null!;
            public PinContainer Holder = null!;
        }

        private string activeMapUnlock = string.Empty;
        internal const string ZoneKeyPrefix = "CollectionPin.Zone.";

        /// <summary>解析失败/越界的类型统一收敛到这里（PinType.Unknown，目前 9 号格）</summary>
        internal const PinType UnknownPin = PinType.Unknown;
        /// <summary>UI 状态类 PlayerData，变化与图钉无关，不记日志也不刷新</summary>
        private static readonly HashSet<string> ignoredNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "currentInvPane",
            "disableInventory",
            "disablePause",
            "atBench",
            "hasKilled",
        };
        internal static bool IsIgnored(string name) => ignoredNames.Contains(name);
        private int Counter => counter++;
        private static readonly Func<PlayerData, bool> act3 = new Func<PlayerData, bool>(pd => pd.act3_wokeUp);
        private static readonly Func<PlayerData, bool> notAct3 = new Func<PlayerData, bool>(pd => !pd.act3_wokeUp);

        public void Create(GameMap gameMap)
        {
            Ins = this;
            _gameMap = gameMap;

            Assembly executingAssembly = Assembly.GetExecutingAssembly();
            string location = Path.GetDirectoryName(executingAssembly.Location);
            assetPath = Path.Combine(location, "assets");

            var map = gameMap.fleaPinParents[0];
            var top = map.transform.parent;
            collectionTransform = new GameObject().transform;
            collectionTransform.SetParent(top);
            collectionTransform.name = "CollectionPin";
            pinTemplate = map.GetChild(0).gameObject;//component Mappin SpriteRender

            // 图集按 180px 方格切分，行列数跟随图片尺寸：图片顶部最左那格是 0 号，
            // 索引往上走（索引 0 在顶行，最后一行在底部）
            const int cell = 180;
            Sprite[] SplitTex(string name)
            {
                var bytes = File.ReadAllBytes(Path.Combine(assetPath, $"{name}.png"));
                Texture2D tex = new Texture2D(2, 2) { name = $"CollectionPin_{name}_Atlas" };
                tex.LoadImage(bytes);
                int colCount = tex.width / cell;
                int rowCount = tex.height / cell;
                int total = colCount * rowCount;
                var sprites = new Sprite[total];
                Vector2 center = Vector2.one / 2f;
                for (int i = 0; i < total; i++)
                {
                    int row = rowCount - 1 - i / colCount;
                    var rect = new Rect(i % colCount * cell, row * cell, cell, cell);
                    sprites[i] = Sprite.Create(tex, rect, center);
                }
                return sprites;
            }
            sprites = SplitTex("Pin");
            tools = SplitTex("Tool");
            fishs = SplitTex("Fish");
            var bgTex = new Texture2D(2, 2) { name = "CollectionPin_Container" };
            bgTex.LoadImage(File.ReadAllBytes(Path.Combine(assetPath, "Container.png")));
            bg = Sprite.Create(bgTex, new Rect(0, 0, 260, 260), new Vector2(0, 1), 100, 0,
                SpriteMeshType.FullRect, new Vector4(40, 40, 40, 40));
            zoneToMap = new Dictionary<MapZone, string>()
            {
                {MapZone.NONE, ""},
                {MapZone.TEST_AREA, ""},
                {MapZone.PATH_OF_BONE, "HasBoneforestMap"},
                {MapZone.GREYMOOR, "HasGreymoorMap"},
                {MapZone.SHELLWOOD_THICKET, "HasShellwoodMap"},
                {MapZone.RED_CORAL_GORGE, "HasCoralMap"},
                {MapZone.CITY_OF_SONG, "HasHallsMap"},
                {MapZone.THE_SLAB, "HasSlabMap"},
                {MapZone.GLOOM, ""},
                {MapZone.DUSTPENS, "HasDustpensMap"},
                {MapZone.BELLTOWN, "HasBellhartMap"},
                {MapZone.HUNTERS_NEST, "HasHuntersNestMap"},
                {MapZone.BONETOWN, "HasMossGrottoMap"},
                {MapZone.MOSS_CAVE, "HasMossGrottoMap"},
                {MapZone.PHARLOOM_BAY, "HasBayTownMap"},
                {MapZone.DOCKS, "HasDocksMap"},
                {MapZone.WILDS, "HasWildsMap"},
                {MapZone.WEAVER_SHRINE, "HasWeavehomeMap"},
                {MapZone.BONECHURCH, "HasMossGrottoMap"},
                {MapZone.MOSSTOWN, "HasMossGrottoMap"},
                {MapZone.LIBRARY, "HasLibraryMap"},
                {MapZone.CLOVER, "HasCloverMap"},
                {MapZone.UNDERSTORE, "HasCitadelUnderstoreMap"},
                {MapZone.COG_CORE, "HasCogMap"},
                {MapZone.PEAK, "HasPeakMap"},
                {MapZone.DUST_MAZE, ""},
                {MapZone.WARD, "HasWardMap"},
                {MapZone.HANG, "HasHangMap"},
                {MapZone.ARBORIUM, "HasArboriumMap"},
                {MapZone.CRADLE, "HasCradleMap"},
                {MapZone.PILGRIMS_REST, ""},
                {MapZone.HALFWAY_HOUSE, "HasGreymoorMap"},
                {MapZone.JUDGE_STEPS, "HasJudgeStepsMap"},
                {MapZone.MEMORY, ""},
                {MapZone.CRAWLSPACE, "HasCrawlMap"},
                {MapZone.WISP, "visitedWisp"},
                {MapZone.SWAMP, "HasSwampMap"},
                {MapZone.ABYSS, "HasAbyssMap"},
                {MapZone.AQUEDUCT, "HasAqueductMap"},
                {MapZone.SURFACE, ""},
                {MapZone.FRONT_GATE, "HasSongGateMap"},
                {MapZone.CORAL_CAVERNS,""},
                // 岛屿区域的地图父节点：BAY_FORT 是要塞本体，UNDERSEA 下面是群岛/蓝岛/船三个父节点，
                // 具体归属看 GetMapUnlockKey 对 Parents 的逐个解析。
                // KELP_FOREST 不能写死：海带森林中按 id 开图，不同存档地图可能落在不同父节点，
                // 所以把它交给回退逻辑逐帧判断，保证当前所在岛一定命中某个组
                {MapZone.BAY_FORT, "HasBayFortMap"},
                {MapZone.UNDERSEA, "HasBaySeaMap"},
            };
            ReadJson();
        }
        public void CheckPinActive(MapZone zone)
        {
            ResolveDisplayContext(zone);

            foreach (Transform trans in collectionTransform)
            {
                if (trans.TryGetComponent<CollectionPinController>(out var pin))
                    pin.CheckActive(activeMapUnlock);
                if (trans.TryGetComponent<PinContainer>(out var container))
                    container.Container.SetActive(false);
            }
        }

        /// <summary>
        /// 算出「游戏此刻正在显示哪张地图」：当前岛名 + 对应的地图组。
        /// 和游戏 EnableUnlockedAreas / TryOpenQuickMap 用同一个开关（checkUnlocked 默认 true），
        /// 保证我们显示的点始终跟着游戏实际显示的地图走。
        /// </summary>
        private void ResolveDisplayContext(MapZone zone)
        {
            RefreshCurrentScene();

            string island = string.Empty;
            try
            {
                if (_gameMap != null && _gameMap.IsOnIslandMap(out var group) && group != null)
                    island = group.name;
            }
            catch (Exception)
            {
                // 地图还没准备好时按「不在岛上」处理，宁可少显示也不要堆满别岛的坐标
            }

            currentIsland = island;
            activeMapUnlock = GetMapUnlockKey(zone, island);
        }

        /// <summary>本回合游戏正在显示的岛名；不在岛上时为空字符串，表示显示普通地图</summary>
        private string currentIsland = string.Empty;

        internal string CurrentIsland => currentIsland;

        private string GetMapUnlockKey(MapZone zone, string? island = null)
        {
            if (zone == MapZone.NONE)
                return string.Empty;

            // 岛上：游戏只显示这张岛图，对应的组就是「这张图覆盖的岛」的解锁 bool。
            // 用当前岛组反查，和 IsOnIslandMap 的结论一一对应，不再走下面按场景猜父节点的逻辑。
            if (!string.IsNullOrEmpty(island))
            {
                string islandKey = MapUnlockOfIsland(island, zone);
                if (islandKey.Length > 0)
                    return islandKey;
            }

            int zoneIndex = (int)zone;
            var zoneInfo = (zoneIndex >= 0 && _gameMap.mapZoneInfo != null && zoneIndex < _gameMap.mapZoneInfo.Length)
                ? _gameMap.mapZoneInfo[zoneIndex]
                : null;
            var parents = zoneInfo?.Parents;

            // 岛屿/普通区域统一处理：父节点数量就是候选数
            int candidateCount = 0;
            string? singleCandidate = null;
            bool ambiguous = false;
            if (parents != null)
            {
                foreach (var parent in parents)
                {
                    if (string.IsNullOrEmpty(parent?.PlayerDataBool))
                        continue;
                    candidateCount++;
                    singleCandidate ??= parent.PlayerDataBool;
                    ambiguous |= singleCandidate != parent.PlayerDataBool;
                }
            }

            // 一个区域挂多张地图父节点时（UNDERSEA 下面是 群岛/蓝岛/船），必须按当前场景挑，
            // 否则 zoneToMap 里的固定值会把其它父节点下的点全部屏蔽掉
            if (parents != null && candidateCount > 1)
            {
                RefreshCurrentScene();
                var currentScene = _gameMap.currentScene;
                if (currentScene != null)
                {
                    string found = string.Empty;
                    foreach (var parent in parents)
                    {
                        if (string.IsNullOrEmpty(parent?.PlayerDataBool) || parent.Maps == null)
                            continue;
                        foreach (var cache in parent.Maps)
                        {
                            if (cache == null || !string.Equals(cache.SceneName, currentScene.name, StringComparison.Ordinal))
                                continue;
                            if (string.IsNullOrEmpty(found))
                                found = parent.PlayerDataBool;
                            else if (!string.Equals(found, parent.PlayerDataBool, StringComparison.Ordinal))
                                found = string.Empty; // 场景挂在多张图上，说不清，走下面的兜底
                        }
                    }
                    if (!string.IsNullOrEmpty(found))
                        return found;
                }
            }

            if (zoneToMap.TryGetValue(zone, out var knownKey) && !string.IsNullOrEmpty(knownKey))
                return knownKey;

            if (singleCandidate != null && !ambiguous)
                return singleCandidate;

            return ZoneKeyPrefix + zoneIndex;
        }

        /// <summary>把 currentScene 同步到玩家当前所在场景；失败时保持不变</summary>
        internal void RefreshCurrentScene()
        {
            if (_gameMap == null)
                return;
            try
            {
                _gameMap.UpdateCurrentScene();
            }
            catch (Exception)
            {
                // 地图尚未初始化完成时不能把点位判定带崩
            }
        }

        internal static void RefreshVisiblePins()
        {
            if (Ins == null || Ins.collectionTransform == null)
                return;

            // 玩家可能已经换了场景/岛屿，重新同步一次显示上下文再用
            Ins.ResolveDisplayContext(Ins._gameMap != null ? Ins._gameMap.GetCurrentMapZone() : MapZone.NONE);
            foreach (Transform trans in Ins.collectionTransform)
            {
                if (trans.TryGetComponent<CollectionPinController>(out var pin))
                    pin.CheckActive(Ins.activeMapUnlock);
                // 容器框没有 controller，刷新时只能在这里兜底收起
                if (trans.TryGetComponent<PinContainer>(out var container))
                    container.Container.SetActive(false);
            }
        }

        public void HandleInput(bool placeMode, Transform pointer)
        {
            if (placeMode && Input.GetKeyDown(KeyCode.Delete))
            {
                var pos = pointer.position;
                var v2 = new Vector2(pos.x, pos.y);
                foreach (Transform trans in collectionTransform)
                {
                    if (!trans.TryGetComponent<CollectionPinController>(out var data))
                        continue;
                    var p = trans.position;
                    if (Vector2.Distance(v2, new Vector2(p.x, p.y)) > 0.3f)
                        continue;
                    foreach (var (_, info) in collectionPins)
                    {
                        for (int i = 0; i < info.Pins.Count; i++)
                        {
                            var pin = info.Pins[i];
                            if (pin.Index != data.DataIndex)
                                continue;
                            info.Pins.RemoveAt(i);
                            Debug.Log("Delete " + data);
                            UObj.Destroy(trans.gameObject);
                            return;
                        }
                    }
                }
                return;
            }

            bool ctrl = Input.GetKey(KeyCode.LeftControl);
            bool shift = Input.GetKey(KeyCode.LeftShift);
            bool alt = Input.GetKey(KeyCode.LeftAlt);
            if (!ctrl && !shift && !alt)
                return;

            if (Input.GetKeyDown(KeyCode.Alpha0))
            {
                if (shift)
                {
                    string json = JsonConvert.SerializeObject(collectionPins.Values, Formatting.Indented);
                    File.WriteAllText(Path.Combine(assetPath, "CollectionInfo.json"), json);
                    Debug.Log("Save collection, count " + collectionPins.Sum(x => x.Value.Pins.Count));
                    return;
                }
                if (alt)
                {
                    // 先真正移除旧的图钉和容器框，否则重新加载后旧容器仍挂在场景里、把新的盖住。
                    // DetachChildren 之后 collectionTransform 已为空，只能倒序销毁脱离出去的旧对象
                    for (int i = collectionTransform.childCount - 1; i >= 0; i--)
                    {
                        var child = collectionTransform.GetChild(i);
                        child.SetParent(null, true);
                        UObj.DestroyImmediate(child.gameObject);
                    }
                    ReadJson();
                    Debug.Log("Reload collection");
                    return;
                }
                if (ctrl)
                {
                    var copyPos = pointer.position;
                    var v2 = new Vector2(copyPos.x, copyPos.y);
                    foreach (Transform trans in collectionTransform)
                    {
                        if (!trans.TryGetComponent<CollectionPinController>(out var data))
                            continue;
                        var p = trans.position;
                        if (Vector2.Distance(v2, new Vector2(p.x, p.y)) > 0.3f)
                            continue;
                        copy = GetData(data.DataIndex);
                        if (copy != null)
                            Debug.Log("Copy " + data);
                    }
                    return;
                }
            }

            if (!placeMode)
                return;

            PinType? type = null;
            int alpha = 49;
            for (int i = 0; i < 9; i++)
            {
                int j = i + alpha;
                if (Input.GetKeyDown((KeyCode)j))
                {
                    int index = j - 49 + (alt ? 18 : shift ? 9 : 0);
                    // 固定放置Unknown
                    type = UnknownPin;
                    break;
                }
            }
            if (type == null)
                return;


            // 岛屿地图各岛坐标互相重叠，只有「当前在哪座岛」能区分它们：
            // 放进 JSON 的 Extra，加载时自然走 zone 特判，玩家不必手动填
            string island = CurrentIslandNameOfPin();
            MapZone mapZone = _gameMap.GetCurrentMapZone();
            string key = GetMapUnlockKey(mapZone, island);
            if (string.IsNullOrEmpty(key))
            {
                Debug.LogWarning("CollectionPin: 当前场景没有地图区域，未放置图钉。");
                return;
            }

            var placement = pointer.position;
            if (!collectionPins.TryGetValue(key, out var group))
            {
                group = collectionPins[key] = new CollectionPinList()
                {
                    MapUnlock = key,
                    Pins = new List<CollectionPinData>()
                };
            }

            copy ??= new CollectionPinData()
            {
                PinType = ToTypeRef(type.Value),
                Index = Counter
            };
            if (!string.IsNullOrEmpty(copy.Extra)
                && copy.Extra.StartsWith("zone|", StringComparison.OrdinalIgnoreCase))
            {
                // 复制来的点要跟着当前岛走，否则会把上一个岛的归属一起带过来
                copy.Extra = island.Length == 0 ? null : "zone|" + island;
            }
            else if (string.IsNullOrEmpty(copy.Extra) && island.Length > 0)
            {
                copy.Extra = "zone|" + island;
            }
            var local = AddPinToMap(copy, key,
                new Vector3(placement.x, placement.y, pinTemplate.transform.position.z), false, true);
            copy.X = local.x;
            copy.Y = local.y;
            group.Pins.Add(copy);
            // 新点若属于岛屿，Sea 容器要跟着补上；顺便让新放的 Sea 容器立刻有内容
            RefreshSeaContainers();
            Debug.Log($"CollectionPin: {mapZone} → {key}，图钉坐标 ({local.x}, {local.y})" +
                (string.IsNullOrEmpty(copy.Extra) ? string.Empty : $"，{copy.Extra}"));
            copy = null;
        }
        /// <summary>放置点位时的所属岛名；不在岛上返回空字符串。没解锁地图也要能识别，否则无法在岛上放点</summary>
        internal string CurrentIslandNameOfPin()
        {
            RefreshCurrentScene();
            if (_gameMap == null)
                return string.Empty;
            try
            {
                return _gameMap.IsOnIslandMap(out var group, false, out _) && group != null
                    ? group.name
                    : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>哪一组地图（PlayerDataBool）覆盖了这座岛；没有则返回空</summary>
        internal string MapUnlockOfIsland(string island, MapZone zone)
        {
            if (string.IsNullOrEmpty(island) || _gameMap?.mapZoneInfo == null)
                return string.Empty;

            // 先在当前区域里找，避免同名岛在不同区域时串味
            if (zone != MapZone.NONE)
            {
                string found = FindIslandKeyInZone(island, zone);
                if (!string.IsNullOrEmpty(found))
                    return found;
            }

            for (int i = 0; i < _gameMap.mapZoneInfo.Length; i++)
            {
                if ((MapZone)i == zone)
                    continue;
                string found = FindIslandKeyInZone(island, (MapZone)i);
                if (!string.IsNullOrEmpty(found))
                    return found;
            }
            return string.Empty;
        }

        private string FindIslandKeyInZone(string island, MapZone zone)
        {
            int index = (int)zone;
            if (_gameMap?.mapZoneInfo == null || index < 0 || index >= _gameMap.mapZoneInfo.Length)
                return string.Empty;

            var parents = _gameMap.mapZoneInfo[index]?.Parents;
            if (parents == null)
                return string.Empty;

            foreach (var parent in parents)
            {
                if (parent?.Parent == null || string.IsNullOrEmpty(parent.PlayerDataBool))
                    continue;
                foreach (Transform child in parent.Parent.transform)
                {
                    if (child.name == island && child.GetComponent<GameMapIsolatedSceneGroup>())
                        return parent.PlayerDataBool;
                }
            }
            return string.Empty;
        }

        /// <summary>重新读一遍两份 JSON，并在地图上重建全部图钉</summary>
        private void ReadJson()
        {
            seaContainers.Clear();
            string json = File.ReadAllText(Path.Combine(assetPath, "CollectionInfo.json"));
            var pins = JsonConvert.DeserializeObject<List<CollectionPinList>>(json);
            if (pins == null)
            {
                Debug.Log("Deserialize collection pins info failed");
                //return;
            }
            collectionPins = pins?.ToDictionary(x => x.MapUnlock) ?? new Dictionary<string, CollectionPinList>();
            json = File.ReadAllText(Path.Combine(assetPath, "ContainerInfo.json"));
            var contaienrs = JsonConvert.DeserializeObject<List<ContainerPinsList>>(json);
            if (contaienrs == null)
            {
                Debug.Log("Deserialize container pins info failed");
                //return;
            }
            containerPins = contaienrs?.ToDictionary(x => x.Name) ?? new Dictionary<string, ContainerPinsList>();
            float z = pinTemplate.transform.position.z;
            foreach (var (mapUnlock, zonePin) in collectionPins)
            {
                foreach (var pin in zonePin.Pins)
                {
                    pin.Index = Counter;
                    AddPinToMap(pin, mapUnlock, new Vector3(pin.X, pin.Y, z), true);
                }
            }

            // 全部点位都建好后再填 Sea 容器，否则汇总不到排在后面的岛图点位
            RefreshSeaContainers();
        }

        private CollectionPinData? GetData(int index)
        {
            foreach (var (map, info) in collectionPins)
            {
                foreach (var pin in info.Pins)
                {
                    if (pin.Index == index)
                        return pin;
                }
            }
            return null;
        }
        /// <summary>取图钉图标；越界值统一落到 Unknown 号格（Tool/Fish 图集各自越界时回落到默认图标）</summary>
        internal Sprite GetPinSprite(PinType type, int? icon)
        {
            int index = (int)type;
            if (icon != null)
            {
                int overrideIndex = icon.Value;
                switch (type)
                {
                    case PinType.RedTool:
                    case PinType.BlueTool:
                    case PinType.YellowTool:
                    case PinType.WhiteTool:
                        if (ModConfig.Ins.ToolExplicit.Value
                            && overrideIndex >= 0 && overrideIndex < tools.Length)
                        {
                            return tools[overrideIndex];
                        }
                        break;
                    case PinType.Fish:
                        if (ModConfig.Ins.FishExplicit.Value
                            && overrideIndex >= 0 && overrideIndex < fishs.Length)
                        {
                            return fishs[overrideIndex];
                        }
                        break;
                    default:
                        if (overrideIndex >= 0 && overrideIndex < sprites.Length)
                        {
                            index = overrideIndex;
                        }
                        else if (ModConfig.Ins.DebugMode.Value)
                        {
                            Debug.LogWarning($"CollectionPin: Icon {overrideIndex} 超出图集范围，已忽略");
                        }
                        break;
                }
            }
            if (index < 0 || index >= sprites.Length)
                index = (int)UnknownPin;
            return sprites[index];
        }

        /// <summary>
        /// 把 JSON 里的 Type 解析成 PinType。
        /// 支持数字 "63" 和枚举名 "MaskShard"（三种新类型已经加进枚举，所以 "格罗尔蛋" 也能解析）；
        /// 解析失败、或结果既不在枚举里也超出图表时，统一归到 UnknownPin。
        /// </summary>
        internal PinType ResolvePinType(PinTypeRef? typeRef)
        {
            string text;
            if (typeRef != null && !string.IsNullOrWhiteSpace(typeRef.Value))
                text = typeRef.Value.Trim();
            else
                return UnknownPin;

            PinType type;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                type = (PinType)number;
            else if (!Enum.TryParse(text, ignoreCase: true, out type))
                return UnknownPin;

            // 枚举未定义（比如旧数据里的 65、或写错的字符串）或超出图集格数，一律落 Unknown
            if (!Enum.IsDefined(typeof(PinType), type) || (int)type >= sprites.Length)
                return UnknownPin;

            return type;
        }

        /// <summary>
        /// 解析 Icon：数字直接当图集格号（不做枚举校验，越界由 GetPinSprite 兜底），
        /// 非数字按 PinType 名字取编号。解析不出来返回 null，表示不覆盖。
        /// </summary>
        internal int? ResolveIcon(PinTypeRef? icon)
        {
            if (icon == null || string.IsNullOrWhiteSpace(icon.Value))
                return null;

            string text = icon.Value.Trim();
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                return number;

            if (Enum.TryParse(text, ignoreCase: true, out PinType type) && Enum.IsDefined(typeof(PinType), type))
                return (int)type;

            if (ModConfig.Ins.DebugMode.Value)
                Debug.LogWarning($"CollectionPin: Icon \"{text}\" 既不是格号也不是已知 PinType，已忽略");
            return null;
        }

        /// <summary>把 PinType 写成 JSON 用的字符串：有效枚举项写名字，其余写数字</summary>
        internal static PinTypeRef ToTypeRef(PinType type)
            => Enum.IsDefined(typeof(PinType), type)
                ? new PinTypeRef { Value = type.ToString() }
                : new PinTypeRef { Value = ((int)type).ToString(CultureInfo.InvariantCulture) };
        private Vector3 AddPinToMap(CollectionPinData info, string mapUnlock, Vector3 pos, bool local, bool log = false)
        {
            GameObject newPin = UObj.Instantiate(pinTemplate, collectionTransform);
            UObj.DestroyImmediate(newPin.GetComponent<MapPin>());

            var pin = newPin.AddComponent<CollectionPinController>();
            pin.Initialize(info, mapUnlock);
            newPin.name = pin.Pin.ToString();

            var sr = newPin.GetComponent<SpriteRenderer>();
            sr.sprite = GetPinSprite(pin.Pin, pin.Icon);

            var transform = newPin.transform;
            if (local)
                transform.localPosition = pos;
            else
                transform.position = pos;

            if (pin.Pin == PinType.Container)
            {
                if (pin.Icon == (int)PinType.Sea)
                {
                    // Sea 容器：内容由所有岛屿点位汇总，等全部点位建完（RefreshSeaContainers）再填
                    var holder = newPin.AddComponent<PinContainer>();
                    seaContainers.Add(new SeaContainer { Pin = pin, Holder = holder });
                }
                else if (containerPins.TryGetValue(pin.Key, out var data))
                {
                    var containerPin = newPin.AddComponent<PinContainer>();
                    // 容器框只是 pin 层里的一个普通对象，由 PinContainer 拿着引用、按光标距离显隐，
                    // 不挂 CollectionPinController，也不参与 PinType 体系
                    GameObject container = UObj.Instantiate(pinTemplate, collectionTransform);
                    UObj.DestroyImmediate(container.GetComponent<MapPin>());

                    var containerSR = container.GetComponent<SpriteRenderer>();
                    containerSR.sprite = bg;
                    containerSR.drawMode = SpriteDrawMode.Sliced;
                    containerSR.sortingOrder++;

                    container.transform.localPosition = pos;
                    containerPin.SetContainer(data, container);

                    if (data.Hide)
                        UObj.Destroy(sr);
                }
                else
                    Debug.Log("Not found quest data " + pin.Key);
            }
            newPin.SetActive(true);
            if (log)
                Debug.Log($"{pin} at {transform.localPosition}");
            return transform.localPosition;
        }

        /// <summary>按当前全部点位重新汇总每个 Sea 容器的内容</summary>
        private void RefreshSeaContainers()
        {
            if (seaContainers.Count == 0)
                return;
            foreach (var entry in seaContainers)
                FillSeaContainer(entry);
        }

        private void FillSeaContainer(SeaContainer entry)
        {
            var list = BuildIslandPinList(entry.Pin);

            GameObject container = UObj.Instantiate(pinTemplate, collectionTransform);
            UObj.DestroyImmediate(container.GetComponent<MapPin>());

            var containerSR = container.GetComponent<SpriteRenderer>();
            containerSR.sprite = bg;
            containerSR.drawMode = SpriteDrawMode.Sliced;
            container.transform.localPosition = entry.Pin.transform.localPosition;

            entry.Holder.SetContainer(list, container);
        }

        /// <summary>
        /// Sea 容器的内容：所有带 zone 归属（PinIsland 非空）的岛屿点位。
        /// 容器点只放容器本身，不展开它的内容；zone 决定的是「在哪张岛图显示」，
        /// 汇总容器挂在湾镇，原样带过去会导致内容永远不可见，所以不往下传。
        /// </summary>
        private ContainerPinsList BuildIslandPinList(CollectionPinController self)
        {
            var list = new ContainerPinsList
            {
                Name = "Sea",
                Pins = new List<ContainerPinData>()
            };
            foreach (Transform trans in collectionTransform)
            {
                if (!trans.TryGetComponent<CollectionPinController>(out var pin))
                    continue;
                if (pin == self || string.IsNullOrEmpty(pin.PinIsland))
                    continue;

                var child = new ContainerPinData
                {
                    PinType = ToTypeRef(pin.Pin),
                    GetBool = pin.GetBool,
                    Extra = null,
                    MapUnlock = pin.MapUnlock,
                };
                if (pin.Icon != null)
                    child.Icon = pin.Icon.Value;

                // 岛屿容器只代表容器本身：链接到真实容器，收完了这个图标也消失
                if (pin.Pin == PinType.Container && trans.TryGetComponent<PinContainer>(out var source))
                    child.SourceContainer = source;

                list.Pins.Add(child);
            }
            return list;
        }

        public void MatchCollectable(PersistentItemData<bool> data)
        {
            string key = data.SceneName;
            string id = data.ID;
            if (ModConfig.Ins.DebugMode.Value)
                Debug.Log($"Try match key: {key} id: {id}");
            foreach (Transform trans in collectionTransform)
            {
                if (!trans.TryGetComponent<CollectionPinController>(out var pin))
                    continue;
                if (!pin.IsMatch(key, id))
                    continue;
                pin.Collected = true;
                pin.gameObject.SetActive(false);
                if (ModConfig.Ins.DebugMode.Value)
                    Debug.Log("Match success: " + pin);
            }
        }
        public void CollideContainerPin(Vector2 pos)
        {
            foreach (Transform trans in collectionTransform)
            {
                if (!trans.gameObject.activeInHierarchy)
                    continue;
                var container = trans.GetComponent<PinContainer>();
                if (!container)
                    continue;
                bool canShow = false;
                if (Vector2.Distance(trans.position, pos) < 0.3f)
                {
                    if (container.Info.Hide)
                    {
                        bool collide = false;
                        foreach (var pin in UObj.FindObjectsByType<MapPin>(FindObjectsSortMode.None))
                        {
                            if (!pin.name.Contains("Shop") && !pin.name.Contains("Flea"))
                                continue;
                            if (Vector2.Distance(pin.transform.position, pos) < 0.3f)
                            {
                                collide = true;
                                break;
                            }
                        }
                        if (!collide)
                            continue;
                    }
                    canShow = true;
                }
                if (canShow)
                    container.ShowContainer();
                else
                    container.HideContainer();
            }
        }
        public static Vector2 V3toV2(Vector3 v) => new Vector2(v.x, v.y);
        public void HideAllContainers()
        {
            foreach (Transform trans in collectionTransform)
            {
                if (trans.TryGetComponent<PinContainer>(out var pin))
                    pin.HideContainer();
            }
        }
    }
}
