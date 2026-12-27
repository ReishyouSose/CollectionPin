using CollectionPin.Scripts.DataStruct;
using UnityEngine;

namespace CollectionPin.Scripts.MonoBehaviours
{
    public class ContainerPinController : PinController
    {
        public bool Act3 { get; private set; }
        private SpriteRenderer sr;

        public void Initialize(ContainerPinData data)
        {
            Pin = CollectionPinManager.Ins.ResolvePinType(data.PinType);
            Icon = CollectionPinManager.Ins.ResolveIcon(data.Icon);
            Act3 = data.Act3;
            GetBool = data.GetBool;
            ExtraCondition = AnalysisExtra(data.Extra);
            AnalysisData();
            sr = GetComponent<SpriteRenderer>();
        }
        public void CheckActive(bool forceActive)
        {
            bool show = ShouldActive(forceActive);
            gameObject.SetActive(show);
            if (show)
                sr.sprite = CollectionPinManager.Ins.GetPinSprite(Pin, Icon);
        }

        public bool ShouldActive(bool forceActive)
        {
            var config = ModConfig.Ins;
            var pd = PlayerData.instance;
            if (forceActive || CollectionPinManager.Ins.PreviewAllPins)
                return true;

            if (config.PinsFilter.TryGetValue(Pin, out var entry) && !entry.Value)
                return false;

            if (config.ExtraLock.Value && ExtraCondition?.Invoke(pd) == false)
                return false;

            if (Act3 && !pd.act3_wokeUp)
                return false;

            if (Collected || CollectedCheck(pd))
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
