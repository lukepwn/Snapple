using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Object pool for floating rarity badge chips with zero runtime heap allocation.
    /// Manages non-blocking streams of reward notifications for the spammable perk dispenser.
    /// </summary>
    public class FloatingBadgePool : MonoBehaviour
    {
        public static FloatingBadgePool Instance { get; private set; }

        [SerializeField] private FloatingBadgeItem prefab;
        [SerializeField] private RectTransform poolContainer;
        [SerializeField] private int defaultCapacity = 25;
        [SerializeField] private int maxCapacity = 80;

        private ObjectPool<FloatingBadgeItem> pool;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (poolContainer == null)
            {
                poolContainer = GetComponent<RectTransform>();
            }

            pool = new ObjectPool<FloatingBadgeItem>(
                createFunc: CreateItem,
                actionOnGet: item =>
                {
                    if (item != null) item.gameObject.SetActive(true);
                },
                actionOnRelease: item =>
                {
                    if (item != null) item.gameObject.SetActive(false);
                },
                actionOnDestroy: item =>
                {
                    if (item != null && item.gameObject != null)
                    {
                        Destroy(item.gameObject);
                    }
                },
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize: maxCapacity
            );
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (pool != null)
            {
                pool.Clear();
                pool = null;
            }
        }

        private FloatingBadgeItem CreateItem()
        {
            FloatingBadgeItem item;
            if (prefab != null)
            {
                item = Instantiate(prefab, poolContainer);
            }
            else
            {
                // Fallback: Dynamically generate clean TMP Floating Badge object
                GameObject go = new GameObject("FloatingBadge_Runtime", typeof(RectTransform), typeof(Image), typeof(FloatingBadgeItem));
                go.transform.SetParent(poolContainer, false);

                RectTransform rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(260, 52);

                Image bg = go.GetComponent<Image>();
                bg.raycastTarget = false;

                GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelObj.transform.SetParent(go.transform, false);

                RectTransform labelRt = labelObj.GetComponent<RectTransform>();
                labelRt.anchorMin = Vector2.zero;
                labelRt.anchorMax = Vector2.one;
                labelRt.sizeDelta = Vector2.zero;

                TextMeshProUGUI tmp = labelObj.GetComponent<TextMeshProUGUI>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontSize = 24;
                tmp.fontStyle = FontStyles.Bold;
                tmp.raycastTarget = false;

                item = go.GetComponent<FloatingBadgeItem>();
            }

            item.Initialize(ReleaseItem);
            return item;
        }

        private void ReleaseItem(FloatingBadgeItem item)
        {
            if (item != null && pool != null)
            {
                pool.Release(item);
            }
        }

        public void Spawn(Vector2 screenPosition, string text, Color bgColor, Color textColor)
        {
            if (pool == null) return;
            FloatingBadgeItem item = pool.Get();
            if (item != null)
            {
                item.Spawn(screenPosition, text, bgColor, textColor);
            }
        }
    }
}
