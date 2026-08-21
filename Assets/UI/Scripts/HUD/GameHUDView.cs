using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// MVP View: binds uXML elements to reactive properties. Presenter calls public setters to update visuals.
    /// Attach to the same GameObject as a UIDocument that references GameHUD.uxml.
    /// </summary>
    public class GameHUDView : MonoBehaviour
    {
        #region Elements

        [SerializeField] private UIDocument m_uidocument;
        private Label m_repLevelLabel;
        private ProgressBar m_repProgressBar;
        private Label m_moneyLabel;
        private Image m_cursorPointer;
        private Label m_cursorPrompt;

        #endregion

        #region Unity Lifecycle


        private void OnEnable()
        {
            if (m_uidocument == null)
            {
                Debug.LogError("[GameHUDView] No UIDocument found on this GameObject or children.", gameObject);
                return;
            }

            var root = m_uidocument.rootVisualElement;

            m_repLevelLabel ??= root.Q<Label>("repLevelLabel");
            m_repProgressBar ??= root.Q<ProgressBar>("repProgressBar");
            m_moneyLabel ??= root.Q<Label>("moneyLabel");
            m_cursorPointer ??= root.Q<Image>("cursorPointer");
            m_cursorPrompt ??= root.Q<Label>("cursorPrompt");

            if (m_repLevelLabel == null)
                Debug.LogError("[GameHUDView] m_repLevelLabel not found. Ensure uXML is correctly linked.", gameObject);
            if (m_repProgressBar == null)
                Debug.LogError("[GameHUDView] m_repProgressBar not found. Ensure uXML is correctly linked.", gameObject);
            if (m_moneyLabel == null)
                Debug.LogError("[GameHUDView] m_moneyLabel not found. Ensure uXML is correctly linked.", gameObject);
            if (m_cursorPointer == null)
                Debug.LogError("[GameHUDView] m_cursorPointer not found. Ensure uXML is correctly linked.", gameObject);
            if (m_cursorPrompt == null)
                Debug.LogError("[GameHUDView] m_cursorPrompt not found. Ensure uXML is correctly linked.", gameObject);


            // Ensure the central crosshair is always displayed by default
            m_cursorPointer.RemoveFromClassList(UIConstants.InvisibleClass);
            // Hide the prompt initially
            m_cursorPrompt.AddToClassList(UIConstants.InvisibleClass);
        }

        #endregion

        #region Reactive Setters (called by Presenter)

        public void SetRepData(RepData data)
        {
            if (m_repLevelLabel != null)
                m_repLevelLabel.text = $"Rep Level {data.level}";

            if (m_repProgressBar != null)
            {
                float newValue = data.progress * 100f;
                if (float.IsNaN(newValue) || float.IsInfinity(newValue))
                    Debug.LogError($"[GameHUDView] SetRepData - VALUE IS INVALID: {newValue}! Progress was {data.progress}");

                m_repProgressBar.value = newValue;
            }
        }

        public void SetMoney(MoneyData data)
        {
            m_moneyLabel.text = data.formatted;
        }

        public void ShowCursorPrompt(string promptText)
        {
            m_cursorPrompt.text = promptText;
            m_cursorPrompt.RemoveFromClassList(UIConstants.InvisibleClass);
        }

        public void HideCursorPrompt()
        {
            m_cursorPrompt.AddToClassList(UIConstants.InvisibleClass);
        }

        public void HideCursorPointer()
        {
            if (m_cursorPointer != null)
                m_cursorPointer.AddToClassList(UIConstants.InvisibleClass);
        }

        public void ShowCursorPointer()
        {
            if (m_cursorPointer != null)
                m_cursorPointer.RemoveFromClassList(UIConstants.InvisibleClass);
        }

        #endregion
    }
}
