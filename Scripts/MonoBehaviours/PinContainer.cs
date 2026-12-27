using CollectionPin.Scripts.DataStruct;
using System;
using UnityEngine;

namespace CollectionPin.Scripts.MonoBehaviours
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PinContainer : MonoBehaviour
    {
        public ContainerPinsList Info { get; private set; } = null!;
        public GameObject Container { get; private set; } = null!;
        private SpriteRenderer sr;
        private SpriteRenderer bg;

        public bool IsShowing
        {
            get => Container.gameObject.activeSelf;
            set => Container.gameObject.SetActive(value);
        }
        public void SetContainer(ContainerPinsList info, GameObject container)
        {
            if (Container)
                Destroy(Container);
            Container = container;
            Container.SetActive(false);
            Info = info;
            sr = GetComponent<SpriteRenderer>();
            bg = container.GetComponent<SpriteRenderer>();
            Refresh(true);
        }
        public int GetActivePinCount(bool forceActive = false)
        {
            if (!Container)
                return 0;
            int count = 0;
            foreach (Transform go in Container.transform)
            {
                if (go.TryGetComponent(out ContainerPinController pin))
                {
                    pin.CheckActive(forceActive);
                    if (pin.gameObject.activeSelf)
                        count++;
                }
            }
            return count;
        }
        public bool Refresh(bool forceActive = false)
        {
            sr.enabled = forceActive || !Info.Hide;
            int count = GetActivePinCount(forceActive);
            if (count <= 0)
                return false;
            int x = -1, y = 0;
            float spacing = 0.85f;
            float borderOffset = 0.25f;
            int amount = CalculateItemsPerRow(count);
            foreach (Transform trans in Container.transform)
            {
                if (!trans.gameObject.activeSelf)
                    continue;
                x++;
                if (x >= amount)
                {
                    x = 0;
                    y++;
                }

                // 在border内部开始布局
                var pos = trans.localPosition;
                pos.x = (x + 0.5f) * spacing + borderOffset;
                pos.y = (y + 0.5f) * spacing + borderOffset;
                pos.y *= -1;
                trans.localPosition = pos;
            }

            borderOffset *= 2f;
            var size = bg.size = new Vector2(amount * spacing + borderOffset, (y + 1) * spacing + borderOffset);
            Container.transform.localPosition = new Vector3(Info.Right ? borderOffset : (-size.x * 2 - borderOffset), size.y, 0);
            return true;
        }
        public void ChangeContainerVisible(bool show)
        {
            if (show)
            {
                if (IsShowing)
                    return;
                IsShowing = true;
            }
            else
            {
                if (!IsShowing)
                    return;
                IsShowing = false;
            }
        }
        public void OnDestroy()
        {
            if (Container != null)
            {
                Destroy(Container);
            }
        }
        public static int CalculateItemsPerRow(int totalElements, int minColumns = 1, int maxColumns = 10)
        {
            if (totalElements <= 0)
                return minColumns;

            // 计算理论最佳值
            int theoreticalColumns = (int)Math.Ceiling(Math.Sqrt(totalElements));

            // 应用约束
            int result = Math.Max(minColumns, Math.Min(maxColumns, theoreticalColumns));

            // 如果约束后单行放不下所有元素，调整到能放下
            if (result < totalElements && result * (int)Math.Ceiling((double)totalElements / result) < totalElements)
            {
                result = Math.Min(maxColumns, totalElements);
            }

            return result;
        }
    }
}
