using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Controls the TopHUD Settings icon button and compact Settings overlay,
    /// keeping Tab 1's layout clean during normal play while providing access to Edit Mode.
    /// </summary>
    public class SettingsPanelController : MonoBehaviour
    {
        [Header("Controllers")]
        [SerializeField] private TactileTabController tabController;
        [SerializeField] private Tab1ButtonEditController tab1EditController;

        [Header("UI References")]
        [SerializeField] private Image settingsIconImage;
        [SerializeField] private GameObject settingsOverlay;

        private Texture2D gearTexture;
        private Sprite gearSprite;

        private void Awake()
        {
            if (settingsIconImage != null)
            {
                gearSprite = ProceduralUiSprites.CreateGearIcon(64, out gearTexture);
                settingsIconImage.sprite = gearSprite;

                JuicyButton gearButton = settingsIconImage.GetComponentInParent<JuicyButton>();
                if (gearButton != null)
                {
                    gearButton.SetPlayClickAudio(false);
                }
            }

            if (settingsOverlay != null)
            {
                JuicyButton[] overlayButtons = settingsOverlay.GetComponentsInChildren<JuicyButton>(true);
                for (int i = 0; i < overlayButtons.Length; i++)
                {
                    overlayButtons[i].SetPlayClickAudio(false);
                }
                settingsOverlay.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (gearSprite != null) Destroy(gearSprite);
            if (gearTexture != null) Destroy(gearTexture);
        }

        public void OpenSettings()
        {
            if (settingsOverlay != null)
            {
                settingsOverlay.SetActive(true);
            }
        }

        public void CloseSettings()
        {
            if (settingsOverlay != null)
            {
                settingsOverlay.SetActive(false);
            }
        }

        public void OnEditLayoutClicked()
        {
            CloseSettings();

            if (tabController != null && tabController.CurrentTabIndex != 0)
            {
                tabController.SwitchToTab(0);
            }

            if (tab1EditController != null)
            {
                tab1EditController.SetEditMode(true, saveOnExit: false);
            }
        }
    }
}
