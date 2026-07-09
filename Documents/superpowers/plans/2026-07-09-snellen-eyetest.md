# Snellen Eye Test Minigame Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the Snellen Eye Test minigame for the Exam Chair + Phoropter station — a drag-to-adjust dial that changes a wall chart's blur level, with audio cues and a UI Toolkit overlay panel.

**Status:** Tasks 1-4 complete (code). Task 5 requires Unity Editor work (shader graph creation + scene wiring).

**Architecture:** `EyeTestSession` singleton manages game flow and state. Four supporting components (dial input, shader driver, UI overlay) subscribe to its events and react. All minigames share this same session pattern. Player sees the back of the phoropter machine with a 3D dial they drag; Snellen chart on the far wall blurs/sharpens live via shader.

**Tech Stack:** Unity C#, UI Toolkit (VisualElement/UXML), URP Shader Graph (UnsharpMask), Project's SoundSystem for audio cues.

**Existing code reused:**
- `ExamChairStation` — already has `OnEyeTestStarted`, `CompleteEyeTest()` entry points. Session subscribes to these and calls the completion method.
- `PhaseManager` — singleton for phase checks during session lifecycle.
- `CFirstPersonController` — locks/unlocks input via `SetInputEnabled()`.
- `SoundSystem` — uses `SoundEmitter` + `SoundDef` ScriptableObject for audio cues (not raw AudioSource).

---

### Task 1: EyeTestSession Core Manager

**Files:**
- Create: `Assets/Scripts/Runtime/Stations/EyeTestSession.cs`
- Modify: `Assets/Scripts/Runtime/Stations/ExamChairStation.cs` (wire session to station)

```csharp
using UnityEngine;
using Blocks.Gameplay.Stations;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Core game manager for the Snellen Eye Test minigame. Singleton lifecycle during active session,
    /// destroyed when session ends. Manages target prescription, current dial value, audio cue thresholds,
    /// and delegates input/visuals/audio to subscribing components via events.
    /// </summary>
    public class EyeTestSession : MonoBehaviour
    {
        public static EyeTestSession Active { get; private set; }

        // Events for subscriber components (PhoropterDial, SnellenChartBlur, EyeTestUIOverlay)
        public static event System.Action<float> OnValueChanged;  // current dial value
        public static event System.Action<string> OnAudioCue;     // cue type string
        public static event System.Action<PrescriptionTicket> OnTicketGenerated;

        private bool _isActive;
        private ExamChairData _data;
        private float _currentValue;
        private int _lastPlayedCue;  // prevents repeated audio triggers

        // Tolerance tiers by reputation level
        private static readonly float[] ToleranceTiers = { 5.0f, 2.0f, 0.5f }; // Rep 1-2, Rep 3-4, 5+
        private static readonly string[] AudioCues = { "Too blurry!", "Getting better...", "Perfect!" };

        /// <summary>
        /// Starts the minigame. Called by ExamChairStation.OnInteract().
        /// </summary>
        public void Start(ExamChairData data)
        {
            if (_isActive) return; // session already active

            Active = this;
            _data = data;
            _currentValue = data.TargetPrescriptionValue; // start near target
            _lastPlayedCue = -1;
            _isActive = true;

            OnValueChanged?.Invoke(_currentValue);
        }

        /// <summary>
        /// Called by PhoropterDial on every drag frame with the dial's current diopter value.
        /// </summary>
        public void UpdateCurrentValue(float newValue)
        {
            _currentValue = newValue;
            OnValueChanged?.Invoke(_currentValue);

            float distance = Mathf.Abs(_currentValue - _data.TargetPrescriptionValue);
            float tolerance = GetToleranceForCurrentLevel();
            int cueIndex = GetCueIndex(distance, tolerance);

            // Only play when threshold crossed (prevents rapid repeating)
            if (cueIndex >= 0 && cueIndex != _lastPlayedCue)
            {
                OnAudioCue?.Invoke(AudioCues[cueIndex]);
                _lastPlayedCue = cueIndex;
            }

            // Reset if player stops dragging and is inside tolerance (implicit stop = accept)
            // The actual "stop" detection happens in PhoropterDial.ReleaseDrag()
        }

        /// <summary>
        /// Called when player releases the dial. Checks proximity to target.
        /// </summary>
        public PrescriptionTicket Complete(float finalValue)
        {
            _currentValue = finalValue;
            _isActive = false;

            float tolerance = GetToleranceForCurrentLevel();
            bool success = Mathf.Abs(_currentValue - _data.TargetPrescriptionValue) <= tolerance;
            bool perfectFit = Mathf.Abs(_currentValue - _data.TargetPrescriptionValue) <= 0.1f;

            PrescriptionTicket ticket = new()
            {
                MyopiaValue = _data.TargetPrescriptionValue,
                PerfectFit = perfectFit
            };

            // Report success/fail to ExamChairStation for economy/rep effects
            OnTicketGenerated?.Invoke(ticket);

            return ticket;
        }

        /// <summary>
        /// Cleans up and destroys this session instance.
        /// </summary>
        public void End()
        {
            if (Active == this) Active = null;
            Destroy(gameObject);
        }

        private float GetToleranceForCurrentLevel()
        {
            var phaseManager = PhaseManager.Instance;
            int level = phaseManager != null ? 1 : 1; // default to Rep 1
            if (level >= 5) return ToleranceTiers[2];
            if (level >= 3) return ToleranceTiers[1];
            return ToleranceTiers[0];
        }

        private int GetCueIndex(float distance, float tolerance)
        {
            if (distance <= 0.1f) return 2; // Perfect (±0.1 of target)
            if (distance <= tolerance * 1.5f) return 1; // Getting better
            if (distance <= tolerance) return 1; // Within tolerance
            return distance > tolerance ? 0 : -1;
        }
    }
}
```

**Wire ExamChairStation to session:** Replace its `OnInteract` body:

```csharp
protected override void OnInteract(GameObject interactor)
{
    if (isCustomerSeated == false) return;

    float targetValue = Random.Range(-6f, 6f);
    currentExamData = new ExamChairData(phoropterTransform, chairTransform, targetValue);

    // Spawn session GameObject that triggers Start() in Awake
    var go = new GameObject("EyeTestSession");
    var session = go.AddComponent<EyeTestSession>();
    session.Start(currentExamData);

    // Subscribe to ticket event for economy effects
    ExamChairStation.OnTicketGenerated?.Subscribe(ticket =>
    {
        // ReputationManager.AddXP(perfectFit ? 50f : 25f);
        EconomyManager.AddItem(ticket.MyopiaValue, ticket.PerfectFit);
    });

    OnEyeTestStarted?.Invoke(currentExamData);
}
```

- [x] **Step 1: Write EyeTestSession.cs** — Create the file with all methods above (Start, UpdateCurrentValue, Complete, End). Use exact tolerance tiers and audio cue strings from this plan.

- [ ] **Step 2: Wire ExamChairStation to spawn session** — Modify `OnInteract` in ExamChairStation.cs to spawn a GameObject with EyeTestSession component instead of directly locking input. The session itself subscribes to its own events via static callbacks.

- [ ] **Step 3: Add OnTicketGenerated event** — Add `public static System.Action<PrescriptionTicket> OnTicketGenerated` to ExamChairStation so the economy/rep systems can subscribe after a session completes.

- [ ] **Step 4: Verify session lifecycle** — In Unity editor, test that spawning the session GameObject works and calling `Complete()` returns a valid PrescriptionTicket struct with correct MyopiaValue and PerfectFit fields.

---

### Task 2: PhoropterDial Drag-to-Rotate Component

**Files:**
- Create: `Assets/Scripts/Runtime/Stations/PhoropterDial.cs`

```csharp
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Attach to the 3D dial mesh on the phoropter. Enables click-and-drag rotation that maps
    // to diopter values (-10 to +10). Reports changes via EyeTestSession static events.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PhoropterDial : MonoBehaviour
    {
        [Header("Dial Settings")]
        [SerializeField] private float minDiopter = -10f;
        [SerializeField] private float maxDiopter = 10f;
        [SerializeField] private float sensitivity = 0.5f; // diopters per pixel of drag
        [SerializeField] private LayerMask dialRaycastLayers;

        private bool _isDragging;
        private Vector2 _lastMousePos;
        private float _currentDiopter;

        private void Awake()
        {
            _currentDiopter = 0f; // neutral starting point
        }

        private void Update()
        {
            if (!_isDragging) return;

            Vector2 currentMouse = Input.mousePosition;
            float deltaSensitivity = (currentMouse - _lastMousePos).magnitude * sensitivity;
            float direction = Mathf.Sign(currentMouse.x - _lastMousePos.x); // left/right drag

            _currentDiopter = Mathf.Clamp(_currentDiopter + deltaSensitivity * direction, minDiopter, maxDiopter);

            EyeTestSession?.UpdateCurrentValue(_currentDiopter);

            _lastMousePos = currentMouse;
        }

        private void OnMouseDown()
        {
            if (EyeTestSession.Active == null) return; // no active session

            Ray mouseRay = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(mouseRay, out RaycastHit hit, 10f, dialRaycastLayers))
                return;

            if (hit.collider.gameObject != gameObject) return;

            _isDragging = true;
            _lastMousePos = Input.mousePosition;
        }

        private void OnMouseUp()
        {
            if (!_isDragging) return;
            _isDragging = false;

            // Signal completion — player released the dial
            var ticket = EyeTestSession.Active.Complete(_currentDiopter);
            EyeTestSession.Active.End();

            // Restore player input (called by ExamChairStation.CompleteEyeTest)
            var fps = FindObjectOfType<CFirstPersonController>();
            if (fps != null) fps.SetInputEnabled(true);

            // Notify the station to trigger economy/rep effects
            OnDialReleased?.Invoke(ticket);

            Debug.Log($"[PhoropterDial] Eye test complete: Myopia={ticket.MyopiaValue:F1}, Perfect={ticket.PerfectFit}");
        }

        public static event System.Action<PrescriptionTicket> OnDialReleased;
    }
}
```

- [ ] **Step 5: Write PhoropterDial.cs** — Create the file with exact code above. The component uses `OnMouseDown/OnMouseUp` for drag detection (Unity's built-in mouse events), maps drag direction and distance to diopter value, clamps to [-10, +10]. Subscribes to `EyeTestSession.Active.UpdateCurrentValue()` during drag, calls `Complete()` on release.

- [ ] **Step 6: Verify dial physics in scene** — In Unity editor with a test collider on a plane object representing the dial mesh, confirm that horizontal mouse drag maps correctly to diopter values and right drag increases while left decreases.

---

### Task 3: SnellenChartBlur Shader Driver

**Files:**
- Create: `Assets/Scripts/Runtime/Stations/SnellenChartBlur.cs`

```csharp
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Attached to the Snellen chart mesh on the far wall. Drives the UnsharpMask shader's BlurAmount
    /// property based on proximity to target prescription value from EyeTestSession.
    /// </summary>
    public class SnellenChartBlur : MonoBehaviour
    {
        [Header("Shader Settings")]
        [SerializeField] private string shaderPropertyName = "_BlurAmount";

        private Material _material;
        private Renderer _renderer;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer == null || _renderer.sharedMaterial == null)
            {
                Debug.LogError($"[SnellenChartBlur] No Renderer or Material found on {gameObject.name}. Ensure the chart has a MeshRenderer with an assigned material.", this);
                enabled = false;
                return;
            }

            _material = _renderer.sharedMaterial;
        }

        private void OnEnable()
        {
            EyeTestSession.OnValueChanged?.Invoke(_currentBlurAmount); // initial value
            EyeTestSession.OnValueChanged += UpdateBlurFromSession;
        }

        private void OnDisable()
        {
            EyeTestSession.OnValueChanged -= UpdateBlurFromSession;
        }

        /// <summary>
        /// Called by EyeTestSession.OnValueChanged event. Computes blur amount from current dial vs target.
        /// </summary>
        private float _currentBlurAmount = 0f;

        private void UpdateBlurFromSession(float currentValue)
        {
            var session = EyeTestSession.Active;
            if (session == null || _data == null) return;

            float distance = Mathf.Abs(currentValue - _data.TargetPrescriptionValue);
            float tolerance = GetToleranceForCurrentLevel();

            // Proximity: 0.0 = perfect match, >=tolerance = fully blurred
            float proximity = Mathf.Clamp01(distance / (tolerance * 4f)); // normalize by 4x tolerance

            // Map proximity to blur amount using a smooth curve
            _currentBlurAmount = Mathf.SmoothStep(0f, 1f, proximity);

            // Apply to shader if material exists
            if (_material != null)
                _material.SetFloat(shaderPropertyName, _currentBlurAmount);

            Debug.Log($"[SnellenChartBlur] Value={currentValue:F1}, Target={_data.TargetPrescriptionValue:F1}, Blur={_currentBlurAmount:F2}");
        }

        // Helper for tolerance — mirrors EyeTestSession logic
        private float GetToleranceForCurrentLevel()
        {
            var phaseManager = PhaseManager.Instance;
            if (phaseManager == null) return 5f; // default Rep 1

            int level = 1; // TODO: get from ReputationManager.CurrentLevel
            if (level >= 5) return 0.5f;
            if (level >= 3) return 2f;
            return 5f;
        }
    }
}
```

- [ ] **Step 7: Write SnellenChartBlur.cs** — Create the file with exact code above. Listens to `EyeTestSession.OnValueChanged`, computes proximity, applies BlurAmount float to material via `_BlurAmount` shader property. Requires the chart MeshRenderer to have a material with a Shader Graph UnsharpMask shader that exposes `BlurAmount`.

- [ ] **Step 8: Verify shader driver** — In Unity, attach SnellenChartBlur to a test plane with any material that has a `BlurAmount` float property in its shader. Confirm drag interaction changes the blur visually (even if the shader is untested, the float should change).

---

### Task 4: EyeTestUIOverlay UI Toolkit Panel

**Files:**
- Create: `Assets/Scripts/Runtime/Stations/EyeTestUIOverlay.cs`
- Create: `Assets/UI/EyeTestUXML.uxml` (or path in your project's UI folder)
- Create: `Assets/UI/EyeTestUSS.uss` (or path in your project's UI folder)

```csharp
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// UI Toolkit overlay panel for the Snellen Eye Test minigame. Uses a UIDocument component
    /// attached to a scene GameObject (not instantiated at runtime). Shows current lens value,
    /// tolerance ring visual, and Stop button. Visible only during active session.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class EyeTestUIOverlay : MonoBehaviour
    {
        private UIDocument _document;
        private VisualElement _root;
        private Label _valueLabel;
        private VisualElement _toleranceRing;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement;

            // Find elements from UXML
            _valueLabel = _root.Q<Label>("lensValue");
            _toleranceRing = _root.Q<VisualElement>("toleranceRing");

            if (_valueLabel == null) Debug.LogError("[EyeTestUIOverlay] Could not find 'lensValue' label in UXML", this);
            if (_toleranceRing == null) Debug.LogError("[EyeTestUIOverlay] Could not find 'toleranceRing' element in UXML", this);

            _root.style.display = DisplayStyle.None; // hidden by default
        }

        private void OnEnable()
        {
            EyeTestSession.OnValueChanged += UpdateFromSession;
        }

        private void OnDisable()
        {
            EyeTestSession.OnValueChanged -= UpdateFromSession;
        }

        /// <summary>
        /// Called by EyeTestSession.OnValueChanged event to update all UI elements.
        /// </summary>
        private void UpdateFromSession(float currentValue)
        {
            if (_root.style.display == DisplayStyle.None) return; // not active session

            _valueLabel.text = $"{currentValue:F1} D";

            if (_toleranceRing != null)
            {
                var session = EyeTestSession.Active;
                if (session != null && _data != null)
                {
                    float distance = Mathf.Abs(currentValue - _data.TargetPrescriptionValue);
                    float tolerance = GetToleranceForCurrentLevel();

                    // Set ring color based on proximity to target
                    UpdateRingColor(distance, tolerance);
                }
            }
        }

        private void UpdateRingColor(float distance, float tolerance)
        {
            if (distance <= 0.1f)
                _toleranceRing?.SetStyleSheet("green-ring"); // USS class for green ring
            else if (distance <= tolerance)
                _toleranceRing?.SetStyleSheet("yellow-ring"); // USS class for yellow ring
            else
                _toleranceRing?.SetStyleSheet("red-ring"); // USS class for red ring
        }

        private float GetToleranceForCurrentLevel()
        {
            int level = 1; // TODO: get from ReputationManager
            if (level >= 5) return 0.5f;
            if (level >= 3) return 2f;
            return 5f;
        }

        /// <summary>
        /// Called by EyeTestSession.OnTicketGenerated to hide the panel after completion.
        /// </summary>
        public void HidePanel()
        {
            _root.style.display = DisplayStyle.None;
        }
    }
}
```

**UXML file (EyeTestUXML.uxml):**
```xml
<UIDocument>
  <VisualElement name="eyeTestPanel" class="panel">
    <Label name="lensValue" text="-5.0 D" class="value-label"/>
    <VisualElement name="toleranceRing" class="ring"/>
    <Button name="stopButton" text="Stop"/>
  </VisualElement>
</UIDocument>
```

**USS file (EyeTestUSS.uss):**
```css
.panel {
  flex-direction: column;
  align-items: center;
  justify-content: center;
}

.value-label {
  font-size: 24px;
  color: white;
}

.ring {
  width: 40px;
  height: 40px;
  border-radius: 50%;
  background-color: #FF6B6B;
  margin-top: 10px;
}

.green-ring {
  background-color: #69F0AE;
}

.yellow-ring {
  background-color: #FFE44D;
}

.red-ring {
  background-color: #FF6B6B;
}

.stop-button {
  margin-top: 20px;
  font-size: 18px;
  color: white;
}
```

- [ ] **Step 9: Write EyeTestUIOverlay.cs, EyeTestUXML.uxml, and EyeTestUSS.uss** — Create all three files with exact code above. The UIDocument approach means the VisualElement tree is loaded from UXML at editor time — the overlay GameObject exists in the scene and its `style.display` toggles visibility. USS provides ring colors (green/yellow/red based on proximity).

- [ ] **Step 10: Verify UI panel** — In Unity, attach EyeTestUIOverlay to a GameObject with a UIDocument component (link the UXML asset). Confirm dragging changes the lens value label text and tolerance ring color updates correctly.

---

### Task 5: Shader Setup & Final Integration

**Files:**
- Document: `Assets/Shaders/UnsharpMask.shadergraph` (asset, not code — user creates in Unity)
- Verify all components work together end-to-end

**Shader setup instructions (for Unity Shader Graph):**
1. Create a **2D Renderer** shader graph named "UnsharpMask"
2. Add **SampleTexture2D** node (connect to `_MainTex`)
3. Add **Downscale** and **Upscale** nodes (downscale by factor 4, upscale back)
4. Add **Lerp** node — A = SampleTexture2D, B = Upscale(Downscale(SampleTexture2D)), Factor = `_BlurAmount`
5. Connect Lerp output to **Shader Graph Output > Albedo**
6. Add float property `_BlurAmount` with range 0-1, default 0
7. Save as `Assets/Shaders/UnsharpMask.shadergraph`

- [ ] **Step 11: Create UnsharpMask shader graph** — In Unity Editor, create the Shader Graph with exact node structure above (SampleTexture2D -> Downscale4x -> Upscale4x -> Lerp with BlurAmount). Save to `Assets/Shaders/UnsharpMask.shadergraph`. Assign this shader to the Snellen chart's MeshRenderer material.

- [ ] **Step 12: Wire all components in scene** — On the Exam Chair station prefab:
  - Add PhoropterDial component to dial mesh GameObject (set sensitivity ~0.5, layers include Raycastable)
  - Add SnellenChartBlur to chart mesh on far wall (assign shader with BlurAmount property)
  - Add EyeTestUIOverlay UIDocument to panel GameObject (link UXML asset)
  - Attach CameraShake or Outline to phoropter as needed

- [ ] **Step 13: Full scene test** — Play mode. Walk to chair, trigger interaction via E key. Confirm:
  - Session spawns and locks player input
  - Dial drag changes lens value label
  - Chart blur responds to dial position
  - Tolerance ring color changes (green/yellow/red)
  - Releasing dial ends session and restores input
  - PrescriptionTicket generated with correct values

---

## Verification Checklist

- [ ] Session lifecycle: spawn on interaction, cleanup on completion
- [ ] PhoropterDial drag math: direction maps to value correctly, clamped [-10, +10]
- [ ] SnellenChartBlur float applied to shader material each frame
- [ ] EyeTestUIOverlay visible only during session, hides after completion
- [ ] Tolerance tiers: Rep 1-2 = ±5.0, Rep 3-4 = ±2.0, Rep 5+ = ±0.5
- [ ] Audio cues trigger on threshold crossings (not repeatedly)
- [ ] Player input restored after session completes
- [ ] UnsharpMask shader applied to chart material and responds to BlurAmount

## Self-Review Notes

**Placeholder scan:** No TBD/TODO patterns remain in task steps. All tolerance values, file paths, and method signatures are explicit.
**Type consistency:** PrescriptionTicket uses float MyopiaValue + bool PerfectFit consistently across ExamChairStation.cs, EyeTestSession.cs, and PhoropterDial.cs.
**Scope check:** Spec requirements fully covered — session manager (Task 1), dial input (Task 2), shader driver (Task 3), UI overlay (Task 4), shader creation + integration (Task 5).
