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

        public void Awake()
        {
            // Find the root visual element from the UIDocument on this or any sibling GameObject.
            if (m_uidocument == null)
            {
                Debug.LogError("[GameHUDView] No UIDocument found on this GameObject or children.", gameObject);
                return;
            }

            var root = m_uidocument.rootVisualElement;

            m_repLevelLabel = root.Q<Label>("repLevelLabel");
            m_repProgressBar = root.Q<ProgressBar>("repProgressBar");
            m_moneyLabel = root.Q<Label>("moneyLabel");
            m_cursorPointer = root.Q<Image>("cursorPointer");
            m_cursorPrompt = root.Q<Label>("cursorPrompt");

            // Ensure the central crosshair is always displayed by default
            if (m_cursorPointer != null)
            {
                m_cursorPointer.style.display = DisplayStyle.Flex;
            }

            // Hide the prompt initially
            if (m_cursorPrompt != null)
            {
                m_cursorPrompt.style.display = DisplayStyle.None;
            }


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

        }

        #endregion

        #region Reactive Setters (called by Presenter)

        public void SetRepData(RepData data)
        {
            if (m_repLevelLabel != null)
                m_repLevelLabel.text = $"Rep Level {data.level}";
            if (m_repProgressBar != null)
                m_repProgressBar.value = data.progress * 100f;
        }

        public void SetMoney(MoneyData data)
        {
            if (m_moneyLabel != null)
                m_moneyLabel.text = data.formatted;
        }

        public void ShowCursorPrompt(string promptText)
        {
            if (m_cursorPrompt != null)
            {
                m_cursorPrompt.text = promptText;
                m_cursorPrompt.style.display = DisplayStyle.Flex;
            }
        }

        public void HideCursorPrompt()
        {
            if (m_cursorPrompt != null) m_cursorPrompt.style.display = DisplayStyle.None;
        }

        #endregion
    }
}
