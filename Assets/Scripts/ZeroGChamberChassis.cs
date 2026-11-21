using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Skins the Zero-G sanctuary card at startup: rounded 9-sliced body (also the Mask that rounds
    /// every child, including the footer bar), glowing ring border, dot-matrix backdrop and a
    /// gradient durability fill. Sprites are baked once in Awake.
    /// </summary>
    public class ZeroGChamberChassis : MonoBehaviour
    {
        [SerializeField] private Image cardImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private Image gridImage;
        [SerializeField] private Image fillImage;
        [SerializeField] private float cornerRadius = 22f;

        private Texture2D bodyTex;
        private Texture2D ringTex;
        private Texture2D dotTex;
        private Texture2D gradientTex;
        private Sprite bodySprite;
        private Sprite ringSprite;
        private Sprite dotSprite;
        private Sprite gradientSprite;

        private void Awake()
        {
            bodySprite = ProceduralUiSprites.CreateRoundedRect(64, cornerRadius, 0f, out bodyTex);

            if (cardImage != null)
            {
                cardImage.sprite = bodySprite;
                cardImage.type = Image.Type.Sliced;
            }

            if (borderImage != null)
            {
                ringSprite = ProceduralUiSprites.CreateRoundedRect(64, cornerRadius, 2.5f, out ringTex);
                borderImage.sprite = ringSprite;
                borderImage.type = Image.Type.Sliced;
            }

            if (gridImage != null)
            {
                dotSprite = ProceduralUiSprites.CreateDotTile(20, 1.4f, out dotTex);
                gridImage.sprite = dotSprite;
                gridImage.type = Image.Type.Tiled;
            }

            if (fillImage != null)
            {
                gradientSprite = ProceduralUiSprites.CreateHorizontalGradient(
                    new Color(0.80f, 1.00f, 0.88f, 1f),
                    new Color(0.82f, 0.96f, 1.00f, 1f),
                    out gradientTex);
                fillImage.sprite = gradientSprite;
                fillImage.type = Image.Type.Simple;
            }
        }

        private void OnDestroy()
        {
            DestroyAsset(bodySprite);
            DestroyAsset(ringSprite);
            DestroyAsset(dotSprite);
            DestroyAsset(gradientSprite);
            DestroyAsset(bodyTex);
            DestroyAsset(ringTex);
            DestroyAsset(dotTex);
            DestroyAsset(gradientTex);
        }

        private static void DestroyAsset(Object asset)
        {
            if (asset != null) Destroy(asset);
        }
    }
}

