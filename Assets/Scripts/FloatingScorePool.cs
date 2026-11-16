using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace Snapple.Juice
{
    /// <summary>
    /// Object pool for floating score text elements with zero runtime heap allocation.
    /// Fully null-safe during scene transitions and Play Mode state changes.
    /// </summary>
    public class FloatingScorePool : MonoBehaviour
    {
        public static FloatingScorePool Instance { get; private set; }

        [SerializeField] private FloatingScoreItem prefab;
        [SerializeField] private RectTransform poolContainer;
        [SerializeField] private int defaultCapacity = 20;
        [SerializeField] private int maxCapacity = 60;

        private ObjectPool<FloatingScoreItem> pool;
        private Color normalScoreColor = new Color(1f, 0.85f, 0.25f, 1f);
        private Color critScoreColor = new Color(0.25f, 0.85f, 0.75f, 1f);

        public void SetThemeColors(Color normal, Color crit)
        {
            normalScoreColor = normal;
            critScoreColor = crit;
        }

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

            pool = new ObjectPool<FloatingScoreItem>(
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

        private FloatingScoreItem CreateItem()
        {
            FloatingScoreItem item;
            if (prefab != null)
            {
                item = Instantiate(prefab, poolContainer);
            }
            else
            {
                // Fallback: Dynamically generate clean TMP Floating Score object
                GameObject go = new GameObject("FloatingScore_Runtime", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(FloatingScoreItem));
                go.transform.SetParent(poolContainer, false);

                TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontSize = 44;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = new Color(1f, 0.88f, 0.2f, 1f); // Crisp golden yellow
                tmp.raycastTarget = false;

                item = go.GetComponent<FloatingScoreItem>();
            }

            item.Initialize(ReleaseItem);
            return item;
        }

        private void ReleaseItem(FloatingScoreItem item)
        {
            if (item != null && pool != null)
            {
                pool.Release(item);
            }
        }

        public void Spawn(Vector2 screenPosition, int amount = 1, bool isCrit = false)
        {
            if (pool == null) return;
            FloatingScoreItem item = pool.Get();
            if (item != null)
            {
                item.Spawn(screenPosition, amount, isCrit ? critScoreColor : normalScoreColor);
            }
        }
    }
}
