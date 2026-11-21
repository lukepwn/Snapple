using System;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Pooled vertical tractor beam light column.
    /// Renders a scrolling rhythm-game "Beat Blocks" grid texture with bright side rails
    /// and a smooth bottom-to-top alpha fade. Zero heap allocations during runtime.
    /// </summary>
    public class TractorBeamColumn : MonoBehaviour
    {
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private RawImage beamGraphic;
        [SerializeField] private VerticalAlphaFadeEffect alphaFadeEffect;

        private const float ScrollSpeedTilesPerSec = 2.4f;
        private const float TileHeightPixels = 64f;

        private float lifetime = 0.42f;
        private float timer = 0f;
        private float barWidth = 56f;
        private float uvHeight = 5f;
        private float uvY = 0f;
        private Color baseColor = new Color(0.22f, 0.94f, 0.49f, 0.68f);
        private Action<TractorBeamColumn> onComplete;
        private bool isPlaying = false;

        private void Awake()
        {
            CacheComponents();
        }

        private void CacheComponents()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (beamGraphic == null) beamGraphic = GetComponent<RawImage>();
            if (alphaFadeEffect == null) alphaFadeEffect = GetComponent<VerticalAlphaFadeEffect>();
        }

        public void Initialize(
            float xPos,
            float bottomY,
            float topY,
            Texture2D gridTexture,
            Color tint,
            Action<TractorBeamColumn> completeCallback)
        {
            CacheComponents();

            onComplete = completeCallback;
            baseColor = tint;
            timer = 0f;
            uvY = 0f;
            isPlaying = true;

            float height = Mathf.Max(50f, topY - bottomY);
            float centerY = bottomY + (height * 0.5f);
            uvHeight = height / TileHeightPixels;

            rectTransform.anchoredPosition = new Vector2(xPos, centerY);
            rectTransform.sizeDelta = new Vector2(barWidth, height);

            if (beamGraphic != null)
            {
                beamGraphic.texture = gridTexture;
                beamGraphic.uvRect = new Rect(0f, uvY, 1f, uvHeight);
                beamGraphic.color = baseColor;
                beamGraphic.raycastTarget = false;
            }

            if (alphaFadeEffect != null)
            {
                alphaFadeEffect.enabled = true;
            }

            gameObject.SetActive(true);
        }

        /// <summary>
        /// Updates the beam's tint immediately when the player equips a new skin mid-flash.
        /// </summary>
        public void SetTintColor(Color tint)
        {
            baseColor.r = tint.r;
            baseColor.g = tint.g;
            baseColor.b = tint.b;
        }

        public void UpdateBeam(float dt)
        {
            if (!isPlaying) return;

            timer += dt;
            float progress = Mathf.Clamp01(timer / lifetime);

            // Scroll the beat-block grid upward (negative UV offset moves texels up)
            uvY -= ScrollSpeedTilesPerSec * dt;
            if (uvY < -10f) uvY += 10f;

            if (beamGraphic != null)
            {
                beamGraphic.uvRect = new Rect(0f, uvY, 1f, uvHeight);

                Color c = baseColor;
                c.a = Mathf.Clamp01(1f - progress) * baseColor.a;
                beamGraphic.color = c;
            }

            if (timer >= lifetime)
            {
                isPlaying = false;
                gameObject.SetActive(false);
                onComplete?.Invoke(this);
            }
        }
    }

    /// <summary>
    /// Zero-allocation UGUI mesh modifier that fades vertex alpha from 100% at the bottom
    /// to 0% at the top so scrolling RawImage textures fade out cleanly at the chamber ceiling.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class VerticalAlphaFadeEffect : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;

            int count = vh.currentVertCount;
            if (count == 0) return;

            UIVertex v = default;
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            for (int i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                if (v.position.y < minY) minY = v.position.y;
                if (v.position.y > maxY) maxY = v.position.y;
            }

            float span = maxY - minY;
            if (span <= 0.001f) return;

            for (int i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float t = Mathf.Clamp01((v.position.y - minY) / span);
                // Solid at bottom (t=0), smooth fade to 0 at top (t=1)
                float fade = 1f - t;
                v.color.a = (byte)Mathf.RoundToInt(v.color.a * fade);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
