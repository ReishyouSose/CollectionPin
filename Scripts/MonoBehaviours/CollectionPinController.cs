using CollectionPin.Scripts.DataStruct;
using CollectionPin.Scripts.Enums;
using System;
using UnityEngine;

namespace CollectionPin.Scripts.MonoBehaviours
{
    public class CollectionPinController : PinController
    {
        public AbilityType Ability { get; private set; }
        public string MapUnlock { get; private set; } = string.Empty;
        public int DataIndex { get; private set; }
        private SpriteRenderer sr;
        public void Initialize(CollectionPinData data, string mapUnlock)
        {
            Pin = CollectionPinManager.Ins.ResolvePinType(data.PinType);
            Icon = CollectionPinManager.Ins.ResolveIcon(data.Icon);
            Ability = (AbilityType)data.Ability;
            GetBool = data.GetBool;
            MapUnlock = mapUnlock;
            SetZone(data.Zone);
            DataIndex = data.Index;
            ExtraCondition = AnalysisExtra(data.Extra);
            AnalysisData();
            sr = GetComponent<SpriteRenderer>();
        }

        public bool IsMatch(string key, string id) => key == Key && id == ID;

        public void CheckActive(string map)
        {
            bool show = ShouldShow(map);
            gameObject.SetActive(show);
            if (show)
            {
                sr.sprite = CollectionPinManager.Ins.GetPinSprite(Pin, Icon);
            }
        }

        public bool ShouldShow(string map)
        {
            var config = ModConfig.Ins;

            // Zone ownership is applied before preview. Preview only changes
            // collected/hidden visibility and must not cross island boundaries.
            if (!IsOnDisplayedIsland())
                return false;

            if (CollectionPinManager.Ins.PreviewAllPins)
                return true;

            if (config.PinsFilter.TryGetValue(Pin, out var entry) && !entry.Value)
                return false;

            PlayerData pd = PlayerData.instance;

            // 只显示当前这张地图对应的组
            if (!string.IsNullOrEmpty(map) && MapUnlock != map)
                return false;

            // DebugMode 强制显示只针对「没填 GetBool」的裸点，本地点位硬条件已经在上面拦过
            if (config.DebugMode.Value && string.IsNullOrEmpty(GetBool))
                return true;

            if (config.ExtraLock.Value && ExtraCondition?.Invoke(pd) == false)
                return false;

            bool hasMapKey = !MapUnlock.StartsWith(CollectionPinManager.ZoneKeyPrefix, StringComparison.Ordinal);
            bool isMapUnlock = hasMapKey && pd.GetBool(MapUnlock);
            if (Pin == PinType.Map)
            {
                if (!pd.GetBool(ID))
                    return false;
                if (isMapUnlock)
                {
                    Collected = true;
                    return false;
                }
                return true;
            }
            else if (Pin != PinType.NewIsland && config.MapLock.Value && hasMapKey && !isMapUnlock)
                return false;

            switch (Ability)
            {
                case AbilityType.NotAct3:
                    if (pd.act3_wokeUp)
                        return false;
                    break;
                case AbilityType.Act3:
                    if (!pd.act3_wokeUp)
                        return false;
                    break;
                case AbilityType.None:
                    break;
                default:
                    if (config.AbilityLock.Value && !pd.GetBool(Ability.ToString()))
                        return false;
                    break;
            }

            bool isContainerPin = Pin == PinType.Container;
            if (isContainerPin && !string.IsNullOrEmpty(ID) && !pd.GetBool(ID))
                return false;

            if (Collected || CollectedCheck(pd))
            {
                if (!isContainerPin)
                    Collected = true;
                return false;
            }
            return true;
        }
        public override string ToString()
        {
            return $"Pin:{Pin} Ability:{Ability} MapUnlock:{MapUnlock} GetBool:{GetBool} Key: {Key} ID: {ID}";
        }
    }
}
