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
        private const int MaxChoiceSlots = 3;
        private const string RepairPillClass = "dialogue-keyword-pill--repair";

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

        private readonly Button[] m_choiceButtons = new Button[MaxChoiceSlots];
        private readonly Action[] m_choiceHandlers = new Action[MaxChoiceSlots];
        private List<DialogueChoice> m_currentChoices = new();
        private bool m_choiceCallbacksBound;

        public bool IsOpen => m_root != null && !m_root.ClassListContains(UIConstants.InvisibleClass);

        private void Awake()
        {
            if (displayAnchor == null) displayAnchor = transform;
            InitializeChoiceHandlers();
        }

        private void OnDestroy()
        {
            UnbindChoiceCallbacks();
        }

        private void InitializeChoiceHandlers()
        {
            for (int i = 0; i < MaxChoiceSlots; i++)
            {
                if (m_choiceHandlers[i] != null) continue;
                int capturedIndex = i;
                m_choiceHandlers[i] = () => SelectChoiceByIndex(capturedIndex);
            }
        }

        public void Initialize()
        {
            InitializeChoiceHandlers();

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

            UnbindChoiceCallbacks();

            m_speakerLabel = m_root.Q<Label>("speaker_name_label");
            m_keywordPill = m_root.Q<Label>("keyword_pill");
            m_speechLabel = m_root.Q<Label>("dialogue_speech_label");
            m_choicesContainer = m_root.Q<VisualElement>("choices_container");

            for (int i = 0; i < MaxChoiceSlots; i++)
            {
                m_choiceButtons[i] = m_root.Q<Button>($"dialogue_choice_btn_{i}");
            }

            BindChoiceCallbacks();
        }

        private void BindChoiceCallbacks()
        {
            if (m_choiceCallbacksBound) return;

            for (int i = 0; i < MaxChoiceSlots; i++)
            {
                if (m_choiceButtons[i] != null && m_choiceHandlers[i] != null)
                    m_choiceButtons[i].clicked += m_choiceHandlers[i];
            }

            m_choiceCallbacksBound = true;
        }

        private void UnbindChoiceCallbacks()
        {
            if (!m_choiceCallbacksBound) return;

            for (int i = 0; i < MaxChoiceSlots; i++)
            {
                if (m_choiceButtons[i] != null && m_choiceHandlers[i] != null)
                    m_choiceButtons[i].clicked -= m_choiceHandlers[i];
            }

            m_choiceCallbacksBound = false;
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
                bool hasKeyword = !string.IsNullOrEmpty(data.HighlightedKeyword);
                m_keywordPill.text = hasKeyword ? data.HighlightedKeyword.ToUpperInvariant() : string.Empty;
                m_keywordPill.EnableInClassList(UIConstants.HiddenClass, !hasKeyword);
                m_keywordPill.EnableInClassList(RepairPillClass, data.RequestType == RequestType.RepairJob);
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
            m_currentChoices = choices ?? new List<DialogueChoice>();
            if (m_choicesContainer == null) return;

            for (int i = 0; i < MaxChoiceSlots; i++)
            {
                var btn = m_choiceButtons[i];
                if (btn == null) continue;

                if (i < m_currentChoices.Count)
                {
                    var choice = m_currentChoices[i];
                    btn.text = choice.Text;
                    btn.SetEnabled(choice.IsEnabled);
                    btn.tooltip = (!string.IsNullOrEmpty(choice.DisabledTooltip) && !choice.IsEnabled)
                        ? choice.DisabledTooltip
                        : string.Empty;
                    btn.RemoveFromClassList(UIConstants.HiddenClass);
                }
                else
                {
                    btn.text = string.Empty;
                    btn.tooltip = string.Empty;
                    btn.SetEnabled(false);
                    btn.AddToClassList(UIConstants.HiddenClass);
                }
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
                m_root.RemoveFromClassList(UIConstants.HiddenClass);
            }
        }

        public void Hide()
        {
            if (m_root != null)
            {
                m_root.AddToClassList(UIConstants.InvisibleClass);
                m_root.AddToClassList(UIConstants.HiddenClass);
            }
        }
    }
}

