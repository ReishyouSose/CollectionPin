# CollectionPin 交接（2026-12-20）

## 0. 环境与约定
- 源码：D:\ReishyouSose\SilkSongMods\CollectionPin
- 游戏插件：D:\Steam\steamapps\common\Hollow Knight Silksong\BepInEx\plugins\CollectionPin
- 构建（不部署）：dotnet build 'D:\ReishyouSose\SilkSongMods\CollectionPin\CollectionPin.csproj' -v q --nologo -p:BepInExPluginPath="C:\Users\Windows11\AppData\Local\Temp\opencode\cpbuild"
- 已部署 DLL 与资源：由后续构建更新；重启游戏加载新版本。
- 约定：只改代码和 JSON，绝不改图片；构建不得覆盖 assets\*.json（用户自己维护数据）；PinType.cs 只有用户能改；GetBool 必须保留 "GetBool": ""。
- 调试热键与日志共用 DebugMode；GodMode 需 DebugMode && GodMode；PlayerData 噪声日志要过滤。
- 存档解密：去 25 字节头 → base64 → Rijndael ECB/PKCS7，key UKu52ePUBwetZ9wNX88o54dnfKRu0T1l。

## 1. 已落地功能
- DLC 岛图：放点自动写 zone|<岛名>，不要求玩家先买岛图；IsOnIslandMap(checkUnlocked:false) 用于放置，true 用于显示。
- 显示跟随当前地图：IsOnDisplayedIsland 要求 PinIsland == manager.CurrentIsland；无 zone 的点只在 CurrentIsland 为空时显示。
- 越界/未定义 PinType 统一收敛 Unknown；JSON Type 支持数字或枚举名。
- PinType.Fish（Reelbug 存档键，Amount>0 或 IsDeposited）与 PinType.Container 端到端。
- 图标覆盖：ContainerPinData.Icon / PinTypeRef.Converter / GetPinSprite 回落链。
- 快速地图：允许打开但不画图体；指南针需装备；没买图也能开（IslandMapScope 内强制 checkUnlocked=false，EnableUnlockedAreas 仍关所有图块）。
- NewIsland 反向语义：GetBool 为真才显示，永不置 Collected，保留 MapLock 豁免。
- 蚂蚁商人两个特例已从 Initialize 的 GetBool switch 移到 AnalysisExtra 的无参 Extra key（meetAntMerchant / antMerchantAlive），行为与旧逻辑一致。
- 自动收集点、生成目录、诊断配置及独立显示模式已移除；`CollectionInfo.json`、`ContainerInfo.json` 仍为手工点位和容器数据。

## 2. Sea 汇总容器现状（本次新增，已部署）
- 触发：PinType.Container 且 Icon == (int)PinType.Sea。数据里是 HasBayTownMap 组的 Container / GetBool=Sea / Icon=Sea / X=-973.039368 / Y=0.9544468。
- 内容来源：collectionTransform 中所有 PinIsland 非空的点位（当前 20 条），子项不继承 zone，所以只在汇总框所在的湾镇图显示。
- 岛屿容器只代表容器本身：ContainerPinData.SourceContainer（[JsonIgnore]）指向真实 PinContainer，容器收空该图标一起消失。
- Map 子项按主图语义：去过才显示、买过才消失（新增 ContainerPinData.MapUnlock，[JsonIgnore]）。
- 刷新：ReadJson 末尾 RefreshSeaContainers()；玩家放点后也刷新。汇总框 Right=true 开在右侧。
- 代码位置：
  - Scripts/CollectionPinManager.cs：seaContainers / SeaContainer（约 38-45）、RefreshSeaContainers（710）、FillSeaContainer（719）、BuildIslandPinList（735）、AddPinToMap 的 Sea 分支（约 677）、ReadJson 末尾、PlacePin 末尾
  - Scripts/MonoBehaviours/PinContainer.cs：AddPinToContainer 传 SourceContainer（约 144）
  - Scripts/MonoBehaviours/ContainerPinController.cs：SourceContainer 判空、Map 语义
  - Scripts/DataStruct/ContainerPinData.cs：SourceContainer / MapUnlock
- 已知遗漏：子项未继承 Ability（ContainerPinData 无该字段；当前 20 个岛点 Ability 全为 0）；Extra 被手动丢弃。

## 3. Sea 容器后续分析（尚未实施）
- UI 嵌套不需要：容器框是独立对象、靠锚点钉 localPosition、CollideContainerPin 按 0.3 半径一次只开一个，格子不需要自己的框。
- 纯数据复用不可行：普通 Container 子项 CollectedCheck 查自身 PinContainer → 永远不消失；Map 语义在 CollectionPinController 不在 ContainerPinController；20 条要在两份 JSON 各维护一份。
- 引用模型可行且更优：SummaryPinController : PinController（或 : ContainerPinController + ShouldActive 改 virtual），持 Source 指向源钉，专属判定一张表：
  - 保留：PinsFilter、ExtraLock+ExtraCondition、Ability/Act3、Container→源容器 HasVisiblePins、Map→CollectedCheck + !pd.GetBool(source.MapUnlock)、NewIsland→CollectedCheck、非容器用 source.Collected 粘性
  - 丢弃：MapUnlock 组过滤、MapLock、IsOnDisplayedIsland/zone
  - 若走 : PinController，PinContainer 三处具体类型扫描（HasVisiblePins:58、ShowContainer:73、AddPinToContainer:144）要改成基类或 ICell；另需 SetSummaryContainer(name,right,box,sources) 入口。
  - 收益：BuildIslandPinList 30 行消失、SourceContainer/MapUnlock 两个补丁字段消失；Sea 专属代码 ~60→~20 行。
  - 代价：可见性实现变三份（顶层钉、JSON 容器格、汇总格），需把上表写成唯一注释/常量。

## 4. 数据事实
- CollectionInfo.json：35 组 / 256 点 / 20 个 zone| 岛点。
- ContainerInfo.json：22 个容器，全部值拷贝，无 Container 类型子项，无 "Sea" 条目。
- island_scenes.txt：[ISLAND] Kelp_Forest / Bay_Fort / Bay_Island_Twins / Bay_Island_Clam / Bay_Island_Test / Bay_Island_Pillars / Bay_Island_Tavern / Bay_Mansion / Bay_Island / Galleon。
- 配置：Reits.CollectionPin.cfg 所有过滤 true，MapLock/ExtraLock true，DebugMode/GodMode true。
- 拼写不一致仍存在：数据 1749 行 "noBoat"，代码 case "noBboat"（PinController.cs:225），导致两个 BayTown_Shop 容器点常显。

## 5. 未决
1. 是否实施 SummaryPinController 引用重构；若做，继承 PinController 还是 ContainerPinController。
2. noBoat / noBboat 改哪边。
3. NewIsland 数据意图：pdb|DiscoveredLocation_Blue（蓝岛）配 zone|Bay_Island_Clam（蛤蜊图），二者不一致需用户定。
4. Sea 汇总是否排除 NewIsland / Map 类点（现在全收）。

## 6. 风险清单
- 删点（HandleInput Delete）不刷新 Sea 框：现在留幽灵副本，改引用后会悬空。
- HasVisiblePins 无环保护；引用套引用需 visited/深度上限。
- CheckPinActive / RefreshVisiblePins 直接 Container.SetActive(false) 不清 IsShowing，光标不离开 0.3 半径时框打不开。
- FillSeaContainer 与 AddPinToMap 建框代码重复，可抽 CreateContainerBox。
- 放点会重建所有 Sea 框，正展开的会被收起。
