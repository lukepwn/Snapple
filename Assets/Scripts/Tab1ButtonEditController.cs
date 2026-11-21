using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Coordinates Tab 1 Edit Mode so the player can drag both the main clicker button
    /// and the Zero-G creature chamber anywhere within Tab 1, reset to defaults, and persist positions.
    /// DONE and RESET live in TopHUD and appear only while Edit Mode is active.
    /// </summary>
    public class Tab1ButtonEditController : MonoBehaviour
    {
        private const string PrefBtnHasCustomPos = "Snapple_MainBtnHasCustomPos";
        private const string PrefBtnPosX = "Snapple_MainBtnPosX";
        private const string PrefBtnPosY = "Snapple_MainBtnPosY";

        private const string PrefChamberHasCustomPos = "Snapple_ChamberHasCustomPos";
        private const string PrefChamberPosX = "Snapple_ChamberPosX";
        private const string PrefChamberPosY = "Snapple_ChamberPosY";

        private struct SpringMoveState
        {
            public bool isAnimating;
            public Vector2 targetPosition;
            public Vector2 velocity;
        }

        [Header("Main Button References")]
        [SerializeField] private RectTransform mainButtonRoot;
        [SerializeField] private JuicyButton mainJuicyButton;
        [SerializeField] private DraggableButtonHandle dragHandle;
        [SerializeField] private GameObject editSelectionRing;

        [Header("Creature Chamber References")]
        [SerializeField] private RectTransform chamberRoot;
        [SerializeField] private DraggableButtonHandle chamberDragHandle;
        [SerializeField] private Image chamberGraphic;
        [SerializeField] private GameObject chamberSelectionRing;

        [Header("TopHUD Edit Controls")]
        [SerializeField] private GameObject settingsButtonRoot;
        [SerializeField] private JuicyButton doneButton;
        [SerializeField] private JuicyButton resetButton;

        [Header("Layout & Spring")]
        [SerializeField] private Vector2 defaultButtonPosition = new Vector2(0f, -150f);
        [SerializeField] private Vector2 defaultChamberPosition = new Vector2(0f, 260f);
        [SerializeField] private float springStiffness = 380f;
        [SerializeField] private float springDamping = 24f;

        private bool isEditing;
        private SpringMoveState buttonSpring;
        private SpringMoveState chamberSpring;

        private void Awake()
        {
            if (dragHandle != null)
            {
                dragHandle.OnDragCompleted += HandleButtonDragCompleted;
            }

            if (chamberDragHandle != null)
            {
                chamberDragHandle.OnDragCompleted += HandleChamberDragCompleted;
            }

            LoadPosition(mainButtonRoot, dragHandle, defaultButtonPosition, PrefBtnHasCustomPos, PrefBtnPosX, PrefBtnPosY);
            LoadPosition(chamberRoot, chamberDragHandle, defaultChamberPosition, PrefChamberHasCustomPos, PrefChamberPosX, PrefChamberPosY);
            SetEditMode(false, saveOnExit: false);
        }

        private void OnDestroy()
        {
            if (dragHandle != null)
            {
                dragHandle.OnDragCompleted -= HandleButtonDragCompleted;
            }

            if (chamberDragHandle != null)
            {
                chamberDragHandle.OnDragCompleted -= HandleChamberDragCompleted;
            }
        }

        private void OnDisable()
        {
            if (isEditing)
            {
                SetEditMode(false, saveOnExit: true);
            }
        }

        private void Update()
        {
            if (!buttonSpring.isAnimating && !chamberSpring.isAnimating) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            UpdateSpring(ref buttonSpring, mainButtonRoot, dt);
            UpdateSpring(ref chamberSpring, chamberRoot, dt);
        }

        public void OnDoneClicked()
        {
            SetEditMode(false, saveOnExit: true);
        }

        public void SetEditMode(bool editing, bool saveOnExit = true)
        {
            isEditing = editing;

            if (mainJuicyButton != null)
            {
                mainJuicyButton.SetEditMode(isEditing);
            }

            if (dragHandle != null)
            {
                dragHandle.SetEditMode(isEditing);
            }

            if (chamberDragHandle != null)
            {
                chamberDragHandle.SetEditMode(isEditing);
            }

            if (chamberGraphic != null)
            {
                chamberGraphic.raycastTarget = isEditing;
            }

            if (editSelectionRing != null)
            {
                editSelectionRing.SetActive(isEditing);
            }

            if (chamberSelectionRing != null)
            {
                chamberSelectionRing.SetActive(isEditing);
            }

            if (settingsButtonRoot != null)
            {
                settingsButtonRoot.SetActive(!isEditing);
            }

            if (doneButton != null)
            {
                doneButton.gameObject.SetActive(isEditing);
            }

            if (resetButton != null)
            {
                resetButton.gameObject.SetActive(isEditing);
            }

            if (!isEditing && saveOnExit)
            {
                if (mainButtonRoot != null)
                {
                    SavePosition(mainButtonRoot.anchoredPosition, PrefBtnHasCustomPos, PrefBtnPosX, PrefBtnPosY);
                }

                if (chamberRoot != null)
                {
                    SavePosition(chamberRoot.anchoredPosition, PrefChamberHasCustomPos, PrefChamberPosX, PrefChamberPosY);
                }

                PlayerPrefs.Save();
            }
        }

        public void OnResetClicked()
        {
            StartResetSpring(ref buttonSpring, mainButtonRoot, dragHandle, defaultButtonPosition, PrefBtnHasCustomPos, PrefBtnPosX, PrefBtnPosY);
            StartResetSpring(ref chamberSpring, chamberRoot, chamberDragHandle, defaultChamberPosition, PrefChamberHasCustomPos, PrefChamberPosX, PrefChamberPosY);
            PlayerPrefs.Save();
            MobileHaptics.TriggerMediumImpact();
        }

        private void HandleButtonDragCompleted(Vector2 newPosition)
        {
            buttonSpring.isAnimating = false;
            SavePosition(newPosition, PrefBtnHasCustomPos, PrefBtnPosX, PrefBtnPosY);
            PlayerPrefs.Save();
        }

        private void HandleChamberDragCompleted(Vector2 newPosition)
        {
            chamberSpring.isAnimating = false;
            SavePosition(newPosition, PrefChamberHasCustomPos, PrefChamberPosX, PrefChamberPosY);
            PlayerPrefs.Save();
        }

        private void StartResetSpring(
            ref SpringMoveState state,
            RectTransform target,
            DraggableButtonHandle handle,
            Vector2 defaultPos,
            string hasKey,
            string xKey,
            string yKey)
        {
            if (target != null)
            {
                state.targetPosition = handle != null ? handle.ClampToBounds(defaultPos) : defaultPos;
                state.velocity = Vector2.zero;
                state.isAnimating = true;
            }

            PlayerPrefs.DeleteKey(hasKey);
            PlayerPrefs.DeleteKey(xKey);
            PlayerPrefs.DeleteKey(yKey);
        }

        private void UpdateSpring(ref SpringMoveState state, RectTransform target, float dt)
        {
            if (!state.isAnimating || target == null) return;

            Vector2 current = target.anchoredPosition;
            Vector2 displacement = current - state.targetPosition;
            Vector2 force = -springStiffness * displacement - springDamping * state.velocity;
            state.velocity += force * dt;
            current += state.velocity * dt;
            target.anchoredPosition = current;

            if (displacement.sqrMagnitude < 0.25f && state.velocity.sqrMagnitude < 1f)
            {
                target.anchoredPosition = state.targetPosition;
                state.velocity = Vector2.zero;
                state.isAnimating = false;
            }
        }

        private static void LoadPosition(
            RectTransform target,
            DraggableButtonHandle handle,
            Vector2 defaultPos,
            string hasKey,
            string xKey,
            string yKey)
        {
            if (target == null) return;

            if (PlayerPrefs.GetInt(hasKey, 0) == 1)
            {
                Vector2 loaded = new Vector2(
                    PlayerPrefs.GetFloat(xKey, defaultPos.x),
                    PlayerPrefs.GetFloat(yKey, defaultPos.y));
                target.anchoredPosition = handle != null ? handle.ClampToBounds(loaded) : loaded;
            }
            else
            {
                target.anchoredPosition = defaultPos;
            }
        }

        private static void SavePosition(Vector2 position, string hasKey, string xKey, string yKey)
        {
            PlayerPrefs.SetInt(hasKey, 1);
            PlayerPrefs.SetFloat(xKey, position.x);
            PlayerPrefs.SetFloat(yKey, position.y);
        }
    }
}
