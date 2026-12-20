using CollectionPin.Scripts.DataStruct;
using CollectionPin.Scripts.Enums;

namespace CollectionPin.Scripts.MonoBehaviours
{
    public class ContainerPinController : PinController
    {
        public bool Act3 { get; private set; }

        /// <summary>Map 点位所属的 MapUnlock；只有汇总容器里的岛图购买点会填</summary>
        public string MapUnlock { get; private set; } = string.Empty;

        /// <summary>代表某个容器时指向那个真实容器；它空了，这个图标也一起消失</summary>
        public PinContainer? SourceContainer { get; set; }

        public void Initialize(ContainerPinData data)
        {
            Pin = CollectionPinManager.Ins.ResolvePinType(data.PinType);
            Icon = CollectionPinManager.Ins.ResolveIcon(data.Icon);
            Act3 = data.Act3;
            GetBool = data.GetBool;
            MapUnlock = data.MapUnlock;
            ExtraCondition = AnalysisExtra(data.Extra);
            AnalysisData();
        }

        public override void CheckActive(string _)
        {
            gameObject.SetActive(ShouldActive());
        }

        public bool ShouldActive()
        {
            if (Collected)
                return false;

            var config = ModConfig.Ins;
            if (config.PinsFilter.TryGetValue(Pin, out var entry) && !entry.Value)
                return false;

            var pd = PlayerData.instance;

            // 容器点同样只在游戏显示对应岛屿地图时出现
            if (!IsOnDisplayedIsland())
                return false;

            if (config.ExtraLock.Value && ExtraCondition?.Invoke(pd) == false)
                return false;

            if (Act3 && !pd.act3_wokeUp)
                return false;

            // 新岛标记和地图点位的语义一致：已发现才显示，不能被当成「已收集」
            if (Pin == PinType.NewIsland)
                return CollectedCheck(pd);

            // 岛图购买点和主地图上的 Map 点语义一致：去过才显示，买过就消失
            if (Pin == PinType.Map)
            {
                if (!CollectedCheck(pd))
                    return false;
                return string.IsNullOrEmpty(MapUnlock) || !pd.GetBool(MapUnlock);
            }

            // 容器点只代表容器本身：里面的东西收完就一起消失，不展开它的内容
            if (SourceContainer != null && !SourceContainer.HasVisiblePins())
                return false;

            if (CollectedCheck(pd))
            {
                Collected = true;
                return false;
            }
            return true;
        }
        public override string ToString()
        {
            return $"Pin:{Pin} Act3:{Act3} GetBool:{GetBool}";
        }
    }
}
