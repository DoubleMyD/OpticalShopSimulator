using System.Collections.Generic;
using Blocks.Gameplay.Customers.Dialogue;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>
    /// Pure UI Toolkit world-space billboard component.
    /// Manages upright billboarding rotation, smooth distance-based scaling/opacity fade,
    /// deterministic anti-overlap vertical stagger for nearby/queued customers, and
    /// request-card distance gating.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class CustomerBillboardRoot : MonoBehaviour
    {
        public const float MinVisibleDistance = 0.9f;
        public const float RequestInfoMaxDistance = 3.8f;
        public const float FadeStartDistance = 5.5f;
        public const float MaxVisibleDistance = 9.0f;
        public const float ScaleNearDistance = 1.5f;
        public const float ScaleFarDistance = 5.5f;
        public const float MinDistanceScale = 0.85f;
        public const float MaxDistanceScale = 1.20f;
        public const float FarMinOpacity = 0.30f;
        public const float QueuedCompactOpacity = 0.85f;
        public const float StaggerStepMeters = 0.18f;
        public const float StaggerClusterRadiusMeters = 1.25f;
        private const float StaggerDeadzone = 0.001f;
        private const float StaggerSmoothSpeed = 8.0f;
        private const float ScaleSmoothSpeed = 10.0f;

        private static readonly List<CustomerBillboardRoot> s_activeBillboards = new List<CustomerBillboardRoot>();
        private static int s_nextRegistrationOrder;

        [Header("Billboard Settings")]
        [SerializeField] private Vector3 panelOffset = new Vector3(0f, 2.0f, 0f);

        private UIDocument m_uiDocument;
        private VisualElement m_root;
        private VisualElement m_mainContainer;
        private VisualElement m_requestInfoInstance;
        private CustomerStateMachine m_fsm;
        private PatienceBarController m_patienceController;
        private RequestInfoPanel m_requestInfoPanel;
        private CustomerDialogueView m_dialogueView;

        private Vector3 m_baseLocalPosition;
        private Vector3 m_baseLocalScale = Vector3.one;
        private bool m_baseTransformCaptured;
        private float m_currentStaggerY;
        private float m_currentScaleMultiplier = 1.0f;
        private int m_registrationOrder;

        public VisualElement RootElement => m_root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRegistry()
        {
            s_activeBillboards.Clear();
            s_nextRegistrationOrder = 0;
        }

        private void Awake()
        {
            m_registrationOrder = ++s_nextRegistrationOrder;
            CaptureBaseTransform();
            m_fsm = GetComponentInParent<CustomerStateMachine>();
            m_patienceController = GetComponent<PatienceBarController>();
            m_requestInfoPanel = GetComponent<RequestInfoPanel>();
        }

        private void OnEnable()
        {
            CaptureBaseTransform();
            if (!s_activeBillboards.Contains(this))
            {
                s_activeBillboards.Add(this);
            }
        }

        private void OnDisable()
        {
            s_activeBillboards.Remove(this);
        }

        private void CaptureBaseTransform()
        {
            if (m_baseTransformCaptured) return;
            m_baseLocalPosition = transform.localPosition;
            m_baseLocalScale = transform.localScale;
            m_baseTransformCaptured = true;
        }

        public void Initialize()
        {
            CaptureBaseTransform();
            m_uiDocument = GetComponent<UIDocument>();

            if (m_uiDocument == null)
            {
                Debug.LogError("[CustomerBillboardRoot] Missing UIDocument component on " + gameObject.name, gameObject);
                return;
            }

            if (m_fsm == null) m_fsm = GetComponentInParent<CustomerStateMachine>();
            if (m_patienceController == null) m_patienceController = GetComponent<PatienceBarController>();
            if (m_requestInfoPanel == null) m_requestInfoPanel = GetComponent<RequestInfoPanel>();

            m_root = m_uiDocument.rootVisualElement;
            BindVisualTree(m_root);
        }

        public void BindVisualTree(VisualElement root)
        {
            m_root = root;
            if (m_root == null)
            {
                m_mainContainer = null;
                m_requestInfoInstance = null;
                return;
            }

            m_mainContainer = m_root.Q<VisualElement>("billboard_main_container") ?? m_root;
            m_requestInfoInstance = m_root.Q<VisualElement>("request_info_instance");
            EnforceIgnorePickingRecursive(m_root);
        }

        private static void EnforceIgnorePickingRecursive(VisualElement element)
        {
            if (element == null) return;

            element.pickingMode = PickingMode.Ignore;
            int childCount = element.hierarchy.childCount;
            for (int i = 0; i < childCount; i++)
            {
                EnforceIgnorePickingRecursive(element.hierarchy[i]);
            }
        }

        public static float ComputeDistanceScale(float distance)
        {
            float t = Mathf.InverseLerp(ScaleNearDistance, ScaleFarDistance, distance);
            return Mathf.Lerp(MinDistanceScale, MaxDistanceScale, t);
        }

        public static float ComputeDistanceOpacity(
            float distance,
            bool isDialogueActive,
            bool isCompactQueued,
            bool isCriticalPatience)
        {
            if (isDialogueActive || distance < MinVisibleDistance || distance > MaxVisibleDistance)
            {
                return 0f;
            }

            float baseOpacity;
            if (distance <= FadeStartDistance)
            {
                baseOpacity = 1.0f;
            }
            else
            {
                float t = Mathf.InverseLerp(FadeStartDistance, MaxVisibleDistance, distance);
                baseOpacity = Mathf.Lerp(1.0f, FarMinOpacity, t);
            }

            if (isCompactQueued && !isCriticalPatience)
            {
                baseOpacity *= QueuedCompactOpacity;
            }

            return Mathf.Clamp01(baseOpacity);
        }

        public static float ComputeStaggerYOffset(int staggerSlot)
        {
            if (staggerSlot <= 0) return 0f;
            return (staggerSlot % 3) * StaggerStepMeters;
        }

        private int ComputeClusterStaggerSlot()
        {
            Vector3 myPos = transform.position;
            float radiusSq = StaggerClusterRadiusMeters * StaggerClusterRadiusMeters;
            int slot = 0;

            for (int i = 0; i < s_activeBillboards.Count; i++)
            {
                CustomerBillboardRoot other = s_activeBillboards[i];
                if (other == null || other == this || !other.isActiveAndEnabled) continue;

                Vector3 otherPos = other.transform.position;
                float dx = otherPos.x - myPos.x;
                float dz = otherPos.z - myPos.z;
                if (dx * dx + dz * dz <= radiusSq && other.m_registrationOrder < m_registrationOrder)
                {
                    slot++;
                }
            }

            return slot;
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            transform.rotation = Quaternion.LookRotation(cam.transform.forward, Vector3.up);

            float distance = Vector3.Distance(cam.transform.position, transform.position);

            // Deterministic anti-overlap vertical stagger (deadzone prevents jitter)
            float targetStaggerY = ComputeStaggerYOffset(ComputeClusterStaggerSlot());
            if (Mathf.Abs(targetStaggerY - m_currentStaggerY) < StaggerDeadzone)
            {
                m_currentStaggerY = targetStaggerY;
            }
            else
            {
                m_currentStaggerY = Mathf.MoveTowards(m_currentStaggerY, targetStaggerY, StaggerSmoothSpeed * Time.deltaTime);
            }

            transform.localPosition = new Vector3(
                m_baseLocalPosition.x,
                m_baseLocalPosition.y + m_currentStaggerY,
                m_baseLocalPosition.z);

            // Smooth distance-based scale clamp
            float targetScale = ComputeDistanceScale(distance);
            if (Mathf.Abs(targetScale - m_currentScaleMultiplier) < StaggerDeadzone)
            {
                m_currentScaleMultiplier = targetScale;
            }
            else
            {
                m_currentScaleMultiplier = Mathf.MoveTowards(m_currentScaleMultiplier, targetScale, ScaleSmoothSpeed * Time.deltaTime);
            }
            transform.localScale = m_baseLocalScale * m_currentScaleMultiplier;

            if (m_mainContainer == null) return;

            if (m_dialogueView == null)
            {
                m_dialogueView = FindAnyObjectByType<CustomerDialogueView>();
            }

            bool isDialogueActive = m_dialogueView != null && m_dialogueView.IsOpen;
            bool isCriticalPatience = m_patienceController != null && m_patienceController.IsCriticalPatience;
            CustomerLifecycleStage stage = m_fsm != null ? m_fsm.LifecycleStage : CustomerLifecycleStage.Spawned;
            bool isCompactQueued = stage == CustomerLifecycleStage.LobbyWaiting || stage == CustomerLifecycleStage.ExteriorWaiting;
            bool isAtDesk = stage == CustomerLifecycleStage.AtStation || stage == CustomerLifecycleStage.AtCheckout;

            float opacity = ComputeDistanceOpacity(distance, isDialogueActive, isCompactQueued, isCriticalPatience);
            m_mainContainer.style.opacity = opacity;
            m_mainContainer.EnableInClassList(UIConstants.InvisibleClass, opacity <= 0.001f);

            if (m_requestInfoInstance != null)
            {
                bool showRequestInfo = m_requestInfoPanel != null
                    && m_requestInfoPanel.isActiveAndEnabled
                    && m_fsm != null
                    && m_fsm.HasRequest
                    && !isDialogueActive
                    && distance >= MinVisibleDistance
                    && (distance <= RequestInfoMaxDistance || isAtDesk);

                m_requestInfoInstance.EnableInClassList(UIConstants.HiddenClass, !showRequestInfo);
            }
        }
    }
}
