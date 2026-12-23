using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    public class PatienceBarView
    {
        private const float HighThreshold = 66f;
        private const float MediumThreshold = 33f;

        private const string ServiceOpticalClass = "bb-service--optical";
        private const string ServiceRepairClass = "bb-service--repair";
        private const string ServiceCheckoutClass = "bb-service--checkout";

        private const string MoodCalmClass = "bb-mood--calm";
        private const string MoodHurriedClass = "bb-mood--hurried";
        private const string MoodCriticalClass = "bb-mood--critical";

        private readonly VisualElement m_bbRoot;
        private readonly ProgressBar m_progressBar;
        private readonly VisualElement m_progressFillElement;
        private readonly VisualElement m_serviceBadge;
        private readonly Label m_serviceGlyph;
        private readonly VisualElement m_moodBadge;
        private readonly Label m_moodGlyph;

        public bool IsCriticalPatience { get; private set; }

        public PatienceBarView(VisualElement root)
        {
            m_bbRoot = root?.Q<VisualElement>("bbRoot");
            m_progressBar = root?.Q<ProgressBar>("patiencebar");
            if (m_progressBar != null)
            {
                m_progressBar.title = string.Empty;
                m_progressFillElement = m_progressBar.Q(className: ProgressBar.progressUssClassName);
            }

            m_serviceBadge = root?.Q<VisualElement>("billboard_service_badge");
            m_serviceGlyph = root?.Q<Label>("billboard_service_glyph");
            m_moodBadge = root?.Q<VisualElement>("billboard_mood_badge");
            m_moodGlyph = root?.Q<Label>("billboard_mood_glyph");
        }

        public void UpdateVisuals(float current, float max)
        {
            if (m_progressBar == null || max <= 0f) return;

            float progress = Mathf.Clamp01(current / max);
            float percentage = progress * 100f;

            m_progressBar.value = percentage;
            m_progressBar.title = string.Empty;

            bool isCalm = percentage > HighThreshold;
            bool isHurried = !isCalm && percentage >= MediumThreshold;
            IsCriticalPatience = percentage < MediumThreshold;

            if (m_progressFillElement != null)
            {
                m_progressFillElement.RemoveFromClassList(UIConstants.BbSuccess);
                m_progressFillElement.RemoveFromClassList(UIConstants.BbWarning);
                m_progressFillElement.RemoveFromClassList(UIConstants.BbDanger);

                if (isCalm)
                {
                    m_progressFillElement.AddToClassList(UIConstants.BbSuccess);
                }
                else if (isHurried)
                {
                    m_progressFillElement.AddToClassList(UIConstants.BbWarning);
                }
                else
                {
                    m_progressFillElement.AddToClassList(UIConstants.BbDanger);
                }
            }

            if (m_moodBadge != null)
            {
                m_moodBadge.EnableInClassList(MoodCalmClass, isCalm);
                m_moodBadge.EnableInClassList(MoodHurriedClass, isHurried);
                m_moodBadge.EnableInClassList(MoodCriticalClass, IsCriticalPatience);
            }

            if (m_moodGlyph != null)
            {
                m_moodGlyph.text = isCalm
                    ? UiStringKeys.BillboardMoodGlyphCalm
                    : isHurried
                        ? UiStringKeys.BillboardMoodGlyphHurried
                        : UiStringKeys.BillboardMoodGlyphCritical;
            }
        }

        public void UpdateServiceBadge(RequestType requestType, bool isAtCheckout)
        {
            bool isCheckout = isAtCheckout;
            bool isRepair = !isCheckout && requestType == RequestType.RepairJob;
            bool isOptical = !isCheckout && !isRepair;

            if (m_serviceBadge != null)
            {
                m_serviceBadge.EnableInClassList(ServiceOpticalClass, isOptical);
                m_serviceBadge.EnableInClassList(ServiceRepairClass, isRepair);
                m_serviceBadge.EnableInClassList(ServiceCheckoutClass, isCheckout);
            }

            if (m_serviceGlyph != null)
            {
                m_serviceGlyph.text = isCheckout
                    ? UiStringKeys.BillboardServiceTagCheckout
                    : isRepair
                        ? UiStringKeys.BillboardServiceTagRepair
                        : UiStringKeys.BillboardServiceTagOptical;
            }
        }

        public void HidePatienceBar()
        {
            VisualElement target = m_bbRoot ?? (VisualElement)m_progressBar;
            target?.AddToClassList(UIConstants.HiddenClass);
        }

        public void ShowPatienceBar()
        {
            VisualElement target = m_bbRoot ?? (VisualElement)m_progressBar;
            target?.RemoveFromClassList(UIConstants.HiddenClass);
            target?.RemoveFromClassList(UIConstants.InvisibleClass);
        }
    }
}
