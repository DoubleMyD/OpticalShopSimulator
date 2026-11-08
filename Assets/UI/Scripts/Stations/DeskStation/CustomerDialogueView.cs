using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// View component responsible for rendering customer dialogue and player choice buttons
    /// via UI Toolkit.
    /// </summary>
    public class CustomerDialogueView : MonoBehaviour
    {
        [Header("Anchor & Template")]
        [SerializeField] private Transform displayAnchor;
        [SerializeField] private GameObject dialoguePanelPrefab;

        public event Action<DialogueChoice> OnChoiceSelected;

        private GameObject m_panelObject;
        private UIDocument m_uiDocument;
        private VisualElement m_root;

        private Label m_speakerLabel;
        private Label m_keywordPill;
        private Label m_speechLabel;
        private VisualElement m_choicesContainer;

        private readonly List<Button> m_activeButtons = new();
        private List<DialogueChoice> m_currentChoices = new();

        public bool IsOpen => m_root != null && !m_root.ClassListContains(UIConstants.InvisibleClass);

        private void Awake()
        {
            if (displayAnchor == null) displayAnchor = transform;
        }

        public void Initialize()
        {
            if (m_panelObject == null && dialoguePanelPrefab != null)
            {
                m_panelObject = Instantiate(dialoguePanelPrefab, displayAnchor.position, displayAnchor.rotation, displayAnchor);
                if (m_panelObject.TryGetComponent(out m_uiDocument))
                {
                    m_root = m_uiDocument.rootVisualElement;
                    BindElements();
                }
            }
        }

        private void BindElements()
        {
            if (m_root == null) return;

            m_speakerLabel = m_root.Q<Label>("speaker_name_label");
            m_keywordPill = m_root.Q<Label>("keyword_pill");
            m_speechLabel = m_root.Q<Label>("dialogue_speech_label");
            m_choicesContainer = m_root.Q<VisualElement>("choices_container");
        }

        public void RenderDialogue(CustomerDialogueData data)
        {
            if (data == null)
            {
                Hide();
                return;
            }

            Initialize();
            Show();

            if (m_speakerLabel != null) m_speakerLabel.text = data.SpeakerName;
            if (m_keywordPill != null)
            {
                m_keywordPill.text = data.HighlightedKeyword.ToUpperInvariant();
                m_keywordPill.style.display = string.IsNullOrEmpty(data.HighlightedKeyword) ? DisplayStyle.None : DisplayStyle.Flex;
            }

            if (m_speechLabel != null)
            {
                // UI Toolkit Label supports rich text tags like <color> and <b>
                m_speechLabel.text = data.FormattedDialogueText;
            }

            RenderChoices(data.Choices);
        }

        private void RenderChoices(List<DialogueChoice> choices)
        {
            m_currentChoices = choices;
            if (m_choicesContainer == null) return;

            m_choicesContainer.Clear();
            m_activeButtons.Clear();

            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                var btn = new Button();
                btn.text = choice.Text;
                btn.AddToClassList("dialogue-choice-button");
                btn.SetEnabled(choice.IsEnabled);

                if (!string.IsNullOrEmpty(choice.DisabledTooltip) && !choice.IsEnabled)
                {
                    btn.tooltip = choice.DisabledTooltip;
                }

                int index = i;
                btn.clicked += () => OnChoiceSelected?.Invoke(choice);

                m_choicesContainer.Add(btn);
                m_activeButtons.Add(btn);
            }
        }

        public void SelectChoiceByIndex(int index)
        {
            if (index >= 0 && index < m_currentChoices.Count && m_currentChoices[index].IsEnabled)
            {
                OnChoiceSelected?.Invoke(m_currentChoices[index]);
            }
        }

        public void Show()
        {
            if (m_root != null)
            {
                m_root.RemoveFromClassList(UIConstants.InvisibleClass);
                m_root.style.display = DisplayStyle.Flex;
            }
        }

        public void Hide()
        {
            if (m_root != null)
            {
                m_root.AddToClassList(UIConstants.InvisibleClass);
                m_root.style.display = DisplayStyle.None;
            }
        }
    }
}

