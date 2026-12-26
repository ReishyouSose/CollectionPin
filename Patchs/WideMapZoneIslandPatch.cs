using GlobalEnums;
using HarmonyLib;
using System;
using System.Reflection;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace CollectionPin.Patchs
{
    /// <summary>
    /// 原版「人在岛上、但这张岛图没买」时，地图面板的决策链是这样断的：
    ///
    ///   GameMap.IsOnIslandMap(checkUnlocked: true)
    ///      → false（因为岛图没买）
    ///      → ZoomIn 不走「岛上就对准群岛」分支，mapZone 停在当前区域
    ///      → EnableUnlockedAreas 走普通分支，把主地图铺开、岛图块关掉
    ///      → InventoryWideMap.PositionOffset 拿不到 soloIslandPosition
    ///
    /// 这里要的效果是：位置一律按「已有该区域地图」来算，但不把地图画出来。
    /// 所以分两步，互不影响：
    ///
    ///   1. 作用域内把 IsOnIslandMap 的 checkUnlocked 关掉 —— 位置计算全按「在岛上」走；
    ///   2. 完全不动 ParentInfo.IsUnlocked —— EnableUnlockedAreas 仍然会把岛图块
    ///      SetActive(false)，地图本身不会显示。
    ///
    /// 副作用只有一个：所有地图块都变成「未解锁」，HasNoMap 会返回 true，
    /// 于是 ZoomIn 第一行就放弃定位。所以单独补一个 HasNoMap 旁路（见 HasNoMapIslandPatch）。
    ///
    /// 作用域只在「地图面板开始 / 缩放」这段同步调用里，且要求人确实在岛上。
    /// 快捷地图（Tab）走的是另一条链：TryOpenQuickMap 第一道判定就是 HasMapForScene，
    /// 所以单独由 QuickMapOpenPatch 接管，效果同样是「能打开、地图不画出来」。
    /// </summary>
    internal static class IslandMapScope
    {
        private static int depth;

        /// <summary>为 true 时 IsOnIslandMap 忽略地图解锁状态</summary>
        internal static bool IgnoreUnlock => depth > 0;

        /// <summary>快捷地图本次调用里允许「没买图」的场景名；null 表示不豁免</summary>
        internal static string? QuickMapScene;

        internal static void Enter() => depth++;

        internal static void Exit()
        {
            if (depth > 0)
                depth--;
        }
    }

    /// <summary>
    /// 地图面板开始：OnPaneStart（定位、HasNoMap、hasMapParent）和各地图块的
    /// EvaluateUnlocked 都是在 PaneStart 里同步跑完的，所以整段包起来即可。
    /// 只对挂着 InventoryMapManager 的那个面板生效。
    /// </summary>
    [HarmonyPatch(typeof(InventoryPaneBase), nameof(InventoryPaneBase.PaneStart))]
    public static class MapPaneStartScopePatch
    {
        [HarmonyPrefix]
        private static void Prefix(InventoryPaneBase __instance, out bool __state)
        {
            __state = IsMapPane(__instance);
            if (__state)
                IslandMapScope.Enter();
        }

        // PaneStart 中途抛异常也要把计数还回来；用 __state 配对，
        // 免得中途组件被销毁导致 Exit 漏掉、作用域永久打开
        [HarmonyFinalizer]
        private static void Finalizer(bool __state)
        {
            if (__state)
                IslandMapScope.Exit();
        }

        private static bool IsMapPane(InventoryPaneBase pane)
        {
            return pane != null && pane.GetComponentInChildren<InventoryMapManager>(true) != null;
        }
    }

    /// <summary>打开世界地图：从 ZoomIn 到它执行完，放宽岛内判定（WorldMap 就在里面被调用）</summary>
    [HarmonyPatch(typeof(InventoryMapManager), nameof(InventoryMapManager.ZoomIn))]
    public static class InventoryMapManagerZoomInPatch
    {
        [HarmonyPrefix]
        private static void Prefix() => IslandMapScope.Enter();

        // 原方法有提前 return，用 Finalizer 保证计数一定回落
        [HarmonyFinalizer]
        private static void Finalizer() => IslandMapScope.Exit();
    }

    /// <summary>
    /// 缩回世界地图：ZoomOutRoutine 第一帧会读 InventoryWideMap.PositionOffset，
    /// 那里也靠 IsOnIslandMap 决定要不要用 soloIslandPosition。
    /// </summary>
    [HarmonyPatch(typeof(InventoryMapManager), nameof(InventoryMapManager.ZoomOut))]
    public static class InventoryMapManagerZoomOutPatch
    {
        [HarmonyPrefix]
        private static void Prefix() => IslandMapScope.Enter();

        [HarmonyFinalizer]
        private static void Finalizer() => IslandMapScope.Exit();
    }

    /// <summary>解锁地图被撤销时的回退，同样会直接读 PositionOffset</summary>
    [HarmonyPatch(typeof(InventoryMapManager), nameof(InventoryMapManager.LockedZoomUndo))]
    public static class InventoryMapManagerLockedZoomUndoPatch
    {
        [HarmonyPrefix]
        private static void Prefix() => IslandMapScope.Enter();

        [HarmonyFinalizer]
        private static void Finalizer() => IslandMapScope.Exit();
    }

    /// <summary>
    /// 世界地图打开期间，checkUnlocked 不予考虑：人真在岛上就按在岛上处理。
    /// 注意：不能用 typeof(bool) 指定签名——第三个参数是 out bool（即 bool&amp;），
    /// Harmony 不会把 bool 自动匹配成 bool&amp;，会报 Undefined target method。
    /// 而特性参数是编译期常量，写不了 MakeByRefType()，所以这里手写 TargetMethod 解析。
    /// </summary>
    [HarmonyPatch]
    public static class IsOnIslandMapScopePatch
    {
        private static MethodBase TargetMethod()
        {
            // 三个重载里只有这一个带 3 个参数，按参数个数挑最稳，不必纠结 ref/out 的签名表示
            foreach (MethodInfo method in typeof(GameMap).GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (method.Name == nameof(GameMap.IsOnIslandMap)
                    && method.GetParameters().Length == 3)
                    return method;
            }
            return null!;
        }

        [HarmonyPrefix]
        private static void Prefix(ref bool checkUnlocked)
        {
            if (checkUnlocked && IslandMapScope.IgnoreUnlock)
                checkUnlocked = false;
        }
    }

    /// <summary>
    /// 作用域内 IsOnIslandMap 恒为真，于是所有地图块都被判成「当前不是这块图」而返回 false，
    /// HasNoMap 必然为 true —— ZoomIn 第一行就会 `controlFSM.SendEventSafe("WIDE MAP"); return;`，
    /// 世界地图虽然打开，但完全不做定位。
    ///
    /// 这里只掀掉「放弃定位」这一个判断，不碰任何解锁状态，所以地图依然不会被画出来。
    /// 深渊 / 白厅这类本来就没地图的情况保持原样。
    /// </summary>
    [HarmonyPatch(typeof(InventoryMapManager), "HasNoMap")]
    public static class HasNoMapIslandPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref bool __result)
        {
            if (!__result || !IslandMapScope.IgnoreUnlock)
                return;

            GameMap? gameMap = GameManager.instance != null ? GameManager.instance.gameMap : null;
            if (gameMap == null)
                return;

            if (gameMap.IsOnIslandMap(out _, false, out _))
                __result = false;
        }
    }

    /// <summary>
    /// The first map is sold by the mapper.  The base game refuses to open the
    /// map until PlayerData.HasAnyMap is true, which makes that first map pin
    /// unreachable.  Keep all normal movement/input restrictions, but remove
    /// only this inventory gate.
    /// </summary>
    [HarmonyPatch]
    public static class AllowMapWithoutPurchasedMapPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(HeroController), "CanQuickMap", new[] { typeof(bool) });
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var getter = AccessTools.PropertyGetter(typeof(PlayerData), nameof(PlayerData.HasAnyMap));
            var replacement = AccessTools.Method(typeof(AllowMapWithoutPurchasedMapPatch), nameof(AlwaysTrue));
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(getter))
                {
                    // Consume the PlayerData instance already loaded for the getter.
                    // Mutating the instruction also preserves branch labels and exception blocks.
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                }
                yield return instruction;
            }
        }

        private static bool AlwaysTrue(PlayerData playerData) => true;
    }

    [HarmonyPatch(typeof(InventoryMapManager), "IsAvailable")]
    public static class AllowMapInventoryWithoutPurchasedMapPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref bool __result)
        {
            __result = true;
        }
    }

    [HarmonyPatch(typeof(InventoryMapManager), "HasNoMap")]
    public static class AllowMapZoomWithoutPurchasedMapPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref bool __result, GameMap ___gameMap)
        {
            if (___gameMap != null && !___gameMap.IsLostInAbyssPreMap()
                && !CollectableItemManager.IsInHiddenMode())
                __result = false;
        }
    }

    /// <summary>
    /// 快捷地图（Tab）：原版第一道判定就是 `HasMapForScene(currentScene)`，
    /// 这张图没买时直接 `return false`，按了毫无反应 —— 主世界和岛上一样。
    ///
    /// 这里统一把这一道判定掀掉：本次调用内让 HasMapForScene 只对当前场景返回 true，
    /// 但完全不动 ParentInfo.IsUnlocked，EnableUnlockedAreas 仍然把所有地图块
    /// SetActive(false)，所以看到的是「空白的快捷地图 + 罗盘 + 自己放的图钉」。
    /// 图钉那侧不用额外处理：MapLock 本来就会把「地图没买」区域里的非 Map 点挡掉，
    /// 只剩 Map 钉（和 NewIsland）—— 正是要找地图时该看的东西。
    ///
    /// 整个调用套 IslandMapScope：岛上由此改用岛的 QuickMapPosition 定位、罗盘由
    /// IslandCompassPatch 补回来；主世界本来就不在岛上，IsOnIslandMap 一直是 false，
    /// 套着没有任何副作用。
    ///
    /// 深渊的 lost 判定和「场景不在任何地图里」（currentScene == null）保持原版。
    /// </summary>
    [HarmonyPatch(typeof(GameMap), nameof(GameMap.TryOpenQuickMap))]
    public static class QuickMapOpenPatch
    {
        [HarmonyPrefix]
        private static void Prefix(GameMap __instance, out bool __state)
        {
            __state = false;
            if (__instance == null)
                return;

            try
            {
                // IsOnIslandMap 是按 currentScene 的引用比对的，必须先把场景同步好
                __instance.UpdateCurrentScene();
                GameMapScene? scene = __instance.currentScene;
                if (scene == null)
                    return;

                // 这张图已经解锁 → 原版自己就能开，不插手
                if (__instance.HasMapForScene(scene.name, out _))
                    return;

                __state = true;
                IslandMapScope.QuickMapScene = scene.name;
                IslandMapScope.Enter();
            }
            catch (Exception)
            {
                // 地图还没准备好就按原样走，宁可打不开也不要抛
            }
        }

        [HarmonyFinalizer]
        private static void Finalizer(bool __state)
        {
            if (!__state)
                return;
            IslandMapScope.QuickMapScene = null;
            IslandMapScope.Exit();
        }
    }

    /// <summary>
    /// 只对快捷地图正在打开的那个场景放行 HasMapForScene，其它场景、其它调用方一概不受影响。
    /// 放行的是场景本身，不是地图块：EnableUnlockedAreas 仍然不看这个返回值。
    /// </summary>
    [HarmonyPatch(typeof(GameMap), nameof(GameMap.HasMapForScene))]
    public static class QuickMapHasMapForScenePatch
    {
        [HarmonyPostfix]
        private static void Postfix(string sceneName, ref bool __result)
        {
            if (__result)
                return;

            string? bypass = IslandMapScope.QuickMapScene;
            if (bypass != null && string.Equals(bypass, sceneName, StringComparison.Ordinal))
                __result = true;
        }
    }

    /// <summary>
    /// 罗盘：原版在岛上要求「这张岛图已解锁」才显示（`(!IsOnIslandMap(false) || isUnlocked)`）。
    /// 岛图没买时罗盘被关掉，我们打开世界地图 / 快捷地图时就看不到自己的位置。
    /// 这里只在 IslandMapScope 作用域内把这一步补回来，装备罗盘仍然是前提。
    /// </summary>
    [HarmonyPatch(typeof(GameMap), "PositionCompassAndCorpseNoUpdate")]
    public static class IslandCompassPatch
    {
        [HarmonyPostfix]
        private static void Postfix(GameMap __instance)
        {
            if (!IslandMapScope.IgnoreUnlock)
                return; // 只在打开世界地图的流程中介入
            if (__instance.displayingCompass || __instance.compassIcon == null)
                return; // 原版已经点亮
            if (__instance.IsLostInAbyssPreMap())
                return;

            ToolItem compass = GlobalSettings.Gameplay.CompassTool;
            if (!compass || !compass.IsEquipped)
                return; // 没装罗盘就不该显示，保持原版规则

            // 原版因为「岛图没买」把罗盘关了，这里补回来
            if (!__instance.IsOnIslandMap(out _, false, out _))
                return;

            __instance.compassIcon.SetActive(true);
            __instance.displayingCompass = true;
        }
    }

    /// <summary>
    /// 岛图没买时，岛图组和组里的 GameMapScene 都是关着的。
    /// CalculateMapScrollBounds 的岛屿分支要求 `component.gameObject.activeSelf`，
    /// 结果一个场景都进不了包围盒，bounds 退化成「零尺寸 + 原点」。
    ///
    /// 于是 KeepWithinBounds 把地图夹到原点，而罗盘依旧放在岛屿的设计坐标上，
    /// 看起来就是「罗盘定位不对」。
    ///
    /// 这里只在作用域内、人确实在岛上、并且原版没算出包围盒时，
    /// 按同一套公式把包围盒补回来（不碰任何 active 状态，地图依旧不会被画出来；
    /// 岛图已买时原版能算出来，这块直接跳过）。
    /// </summary>
    [HarmonyPatch(typeof(GameMap), "CalculateMapScrollBounds")]
    public static class IslandMapScrollBoundsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(GameMap __instance)
        {
            if (!IslandMapScope.IgnoreUnlock)
                return;
            if (__instance.ZoomedBounds.size.sqrMagnitude > 0.0001f)
                return; // 原版已经算出来了

            GameMapIsolatedSceneGroup group;
            if (!__instance.IsOnIslandMap(out group, false, out _) || group == null)
                return;
            if (!TryGetIslandBounds(__instance, group, out Bounds bounds))
                return;

            Vector3 center = __instance.mapMarkerScrollArea.center;

            __instance.MapMarkerBounds = bounds;
            __instance.NoPanBounds = bounds;

            Bounds zoomed = __instance.ApplyScrollAreaOffset(bounds);
            zoomed.center = -zoomed.center + center;
            __instance.ZoomedBounds = zoomed;

            Bounds marker = __instance.MapMarkerBounds;
            marker.center = -marker.center + center;
            __instance.MapMarkerBounds = marker;

            Bounds noPan = __instance.NoPanBounds;
            noPan.center = -noPan.center + center;
            __instance.NoPanBounds = noPan;

            // 岛屿分支原版就是「不给平移」：pan 上下限锁在 -QuickMapPosition/QuickMapScale 上
            float x = -group.QuickMapPosition.x / GameMap.QuickMapScale.x + center.x;
            float y = -group.QuickMapPosition.y / GameMap.QuickMapScale.y + center.y;
            __instance.panMinX = __instance.panMaxX = x;
            __instance.panMinY = __instance.panMaxY = y;

            UnityEngine.Debug.Log(string.Format(
                "[CollectionPin] island bounds patched group={0} center={1} size={2}",
                group.name, bounds.center.ToString("F3"), bounds.size.ToString("F3")));
        }

        private static bool TryGetIslandBounds(
            GameMap gameMap, GameMapIsolatedSceneGroup group, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            Transform target = gameMap.transform;

            foreach (Transform child in group.transform)
            {
                GameMapScene scene = child.GetComponent<GameMapScene>();
                if (scene == null || scene.excludeBounds)
                    continue;

                Bounds spriteBounds;
                if (scene.TryGetSpriteBounds(target, out spriteBounds))
                {
                    Encapsulate(ref bounds, ref any, spriteBounds);
                    continue;
                }

                // 场景没跑过缓存时改用 BoundsSprite（和罗盘用的是同一份数据）
                Sprite sprite = scene.BoundsSprite;
                if (sprite == null)
                    continue;

                Vector3 worldCenter = child.TransformPoint(sprite.bounds.center);
                Vector3 worldSize = child.TransformVector(sprite.bounds.size);
                spriteBounds = new Bounds(
                    target.InverseTransformPoint(worldCenter),
                    target.InverseTransformVector(worldSize));
                Encapsulate(ref bounds, ref any, spriteBounds);
            }

            return any;
        }

        private static void Encapsulate(ref Bounds bounds, ref bool any, Bounds add)
        {
            if (!any)
            {
                bounds = new Bounds(add.center, add.size);
                any = true;
                return;
            }
            bounds.Encapsulate(add);
        }
    }
}
