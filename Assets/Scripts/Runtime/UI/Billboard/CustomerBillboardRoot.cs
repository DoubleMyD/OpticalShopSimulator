using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>
    /// Root component for a WorldSpace UIDocument billboard attached to a customer.
    /// Creates Canvas+UIDocument at runtime, manages camera-facing rotation,
    /// provides slot access for future UI components.
    /// </summary>
    public class CustomerBillboardRoot : MonoBehaviour
    {
        [Header("Canvas Settings")]
        [SerializeField] private float referenceResolution = 120f;
        [SerializeField] private float scaleFactor = 1f;
        [SerializeField] private float billboardScale = 0.3f;
        [SerializeField] private Vector3 panelOffset = new Vector3(0f, 0.15f, 0f);

        private Canvas m_canvas;
        private UIDocument m_uidocument;
        private VisualElement m_root;
        private GameObject m_billboardGO;

        public Canvas Canvas => m_canvas;
        public UIDocument UIDocument => m_uidocument;
        public VisualElement RootVisualElement => m_root;

        public void SetUXMLSource(TextAsset source) { } // Reserved for future use

        public void Initialize()
        {
            // Create billboard visual (scale plane)
            m_billboardGO = new GameObject("BillboardPlane");
            m_canvas = m_billboardGO.AddComponent<Canvas>();
            m_canvas.renderMode = RenderMode.WorldSpace;
            m_canvas.worldCamera = Camera.main;
            m_canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.None;

            // UIDocument: build root tree manually via code (no external UXML parsing)
            var uidocGO = new GameObject("UIDocument");
            uidocGO.transform.SetParent(m_billboardGO.transform, false);
            m_uidocument = uidocGO.AddComponent<UIDocument>();

            m_canvas.enabled = true;

            // Build root tree manually — no uiSourceFile (API not public in this Unity version)
            m_root = CreateBillboardTree();

            // Assign to UIDocument: rootVisualElement is readonly, use reflection
            SetUIDocumentRoot(m_uidocument, m_root);

            // Load USS stylesheets from Resources at runtime
            var variables = Resources.Load<StyleSheet>("Stylesheets/_bb_variables");
            var progressBar = Resources.Load<StyleSheet>("Stylesheets/b_bb_progress");
            if (variables != null) m_root.styleSheets.Add(variables);
            if (progressBar != null) m_root.styleSheets.Add(progressBar);

            // Billboard transform
            var billboardTransform = m_billboardGO.transform;
            billboardTransform.SetParent(transform, false);
            billboardTransform.localPosition += panelOffset * 2.5f;
            billboardTransform.localEulerAngles = Vector3.zero;
            billboardTransform.localScale = Vector3.one * billboardScale;
        }

        private static void SetUIDocumentRoot(UIDocument doc, VisualElement root)
        {
            // rootVisualElement is readonly in this Unity version; set backing field via reflection
            var field = typeof(UIDocument).GetField("m_RootElements", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
                field.SetValue(doc, root);
        }

        private VisualElement CreateBillboardTree()
        {
            var panel = new VisualElement();
            panel.name = "bbRoot";
            panel.AddToClassList("bb-progress-bar");

            var label = new Label("Patience: 100%") { name = "bbLabel" };
            label.style.fontSize = 10f;
            panel.Add(label);

            var track = new VisualElement() { name = "bbTrack" };
            track.AddToClassList("bb-progress-bar-track");
            panel.Add(track);

            var fill = new VisualElement() { name = "bbFill" };
            fill.AddToClassList("bb-progress-bar-fill");
            fill.AddToClassList("bb-progress-bar-fill--success");
            fill.style.width = new Length(100f, LengthUnit.Percent);
            track.Add(fill);

            return panel;
        }

        private void LateUpdate()
        {
            if (Camera.main != null && m_billboardGO != null)
            {
                Quaternion targetRot = Quaternion.LookRotation(-Camera.main.transform.forward);
                m_billboardGO.transform.rotation = targetRot;
            }
        }

        public VisualElement GetSlot(string name)
        {
            return m_root.Q<VisualElement>(name);
        }
    }
}
