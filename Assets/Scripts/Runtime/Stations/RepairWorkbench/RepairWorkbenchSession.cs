using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blocks.Gameplay.Stations.RepairWorkbench
{
    /// <summary>
    /// Active minigame controller executing the real-time interaction logic for the
    /// 3 Repair Workbench micro-tasks defined in GDD Section 7 (Loose Screw, Bent Frame, Broken Arm).
    /// </summary>
    public class RepairWorkbenchSession : MonoBehaviour
    {
        public static RepairWorkbenchSession Active { get; private set; }

        #region Events

        /// <summary>Fired when a repair minigame starts, broadcasting the active task type.</summary>
        public static event Action<RepairTaskType> OnRepairStarted;

        /// <summary>Fired continuously during Loose Screw task: (currentFill 0-1, minGreen 0-1, maxGreen 0-1).</summary>
        public static event Action<float, float, float> OnScrewProgressUpdated;

        /// <summary>Fired continuously during Bent Frame task: (needlePosition [-1, 1], tolerance half-width).</summary>
        public static event Action<float, float> OnNeedlePositionUpdated;

        /// <summary>Fired when Broken Arm task initializes: (trayOptionLabels, correctOptionIndex).</summary>
        public static event Action<string[], int> OnArmOptionsInitialized;

        /// <summary>Fired when repair task concludes with outcome (success, taskType).</summary>
        public static event Action<bool, RepairTaskType> OnRepairFinished;

        /// <summary>Fired if session is aborted prematurely by player.</summary>
        public static event Action OnSessionCancelled;

        #endregion

        #region State Fields

        private RepairTaskType m_taskType;
        private RepairWorkbenchConfig m_config;
        private int m_tier = 1;
        private bool m_isActive;

        // Task 1: Loose Screw
        private float m_screwProgress;
        private float m_screwMinTarget;
        private float m_screwMaxTarget;
        private bool m_isHoldingScrew;

        // Task 2: Bent Frame
        private float m_needlePosition;
        private float m_bentFrameSpeed;
        private float m_bentFrameTolerance;
        private float m_needleTimer;

        // Task 3: Broken Arm
        private string[] m_armTrayOptions;
        private int m_correctArmIndex;
        private string m_targetArmStyle;

        #endregion

        #region Public Properties

        public RepairTaskType TaskType => m_taskType;
        public bool IsActive => m_isActive;
        public float ScrewProgress => m_screwProgress;
        public float NeedlePosition => m_needlePosition;
        public string[] ArmTrayOptions => m_armTrayOptions;
        public int CorrectArmIndex => m_correctArmIndex;

        #endregion

        /// <summary>
        /// Initializes the repair session with the chosen micro-task type, configuration, and station tier.
        /// </summary>
        /// <param name="taskType">The micro-task to execute.</param>
        /// <param name="config">ScriptableObject holding tolerances and speeds.</param>
        /// <param name="tier">Station upgrade tier (1 or 2).</param>
        public void Initialize(RepairTaskType taskType, RepairWorkbenchConfig config, int tier)
        {
            m_taskType = taskType;
            m_config = config != null ? config : ScriptableObject.CreateInstance<RepairWorkbenchConfig>();
            m_tier = Mathf.Max(1, tier);

            SetupTaskParameters();
        }

        /// <summary>
        /// Configures initial parameters, targets, and option arrays based on the active micro-task.
        /// </summary>
        private void SetupTaskParameters()
        {
            switch (m_taskType)
            {
                case RepairTaskType.LooseScrew:
                    m_screwProgress = 0f;
                    m_isHoldingScrew = false;
                    m_config.GetLooseScrewTargetZone(m_tier, out m_screwMinTarget, out m_screwMaxTarget);
                    break;

                case RepairTaskType.BentFrame:
                    m_needlePosition = 0f;
                    m_needleTimer = UnityEngine.Random.Range(0f, 10f); // Random phase offset
                    m_bentFrameSpeed = m_config.GetBentFrameOscillationSpeed(m_tier);
                    m_bentFrameTolerance = m_config.GetBentFrameTolerance(m_tier);
                    break;

                case RepairTaskType.BrokenArm:
                    SetupBrokenArmOptions();
                    break;
            }
        }

        /// <summary>
        /// Randomly selects a target replacement arm style and fills the tray with options.
        /// </summary>
        private void SetupBrokenArmOptions()
        {
            var styles = m_config.availableArmStyles;
            if (styles == null || styles.Length == 0)
            {
                styles = new string[] { "Classic Acetate", "Wire Rim", "Tortoiseshell" };
            }

            int count = Mathf.Min(m_config.brokenArmOptionCount, styles.Length);
            List<string> shuffledPool = new List<string>(styles);
            // Shuffle
            for (int i = 0; i < shuffledPool.Count; i++)
            {
                int r = UnityEngine.Random.Range(i, shuffledPool.Count);
                (shuffledPool[i], shuffledPool[r]) = (shuffledPool[r], shuffledPool[i]);
            }

            m_armTrayOptions = new string[count];
            for (int i = 0; i < count; i++)
            {
                m_armTrayOptions[i] = shuffledPool[i];
            }

            // Pick one of the tray options as the target correct arm
            m_correctArmIndex = UnityEngine.Random.Range(0, count);
            m_targetArmStyle = m_armTrayOptions[m_correctArmIndex];
        }

        /// <summary>
        /// Starts the active repair minigame session.
        /// </summary>
        public void StartSession()
        {
            if (m_isActive) return;

            Active = this;
            m_isActive = true;

            Debug.Log($"[RepairWorkbenchSession] Started repair task: {m_taskType} (Tier {m_tier})");
            OnRepairStarted?.Invoke(m_taskType);

            if (m_taskType == RepairTaskType.BrokenArm)
            {
                OnArmOptionsInitialized?.Invoke(m_armTrayOptions, m_correctArmIndex);
            }
        }

        private void Update()
        {
            if (!m_isActive) return;

            // Handle cancellation (Escape or Right Mouse Button)
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                CancelSession();
                return;
            }

            switch (m_taskType)
            {
                case RepairTaskType.LooseScrew:
                    UpdateLooseScrewTask();
                    break;

                case RepairTaskType.BentFrame:
                    UpdateBentFrameTask();
                    break;

                case RepairTaskType.BrokenArm:
                    UpdateBrokenArmTask();
                    break;
            }
        }

        #region Task 1: Loose Screw

        /// <summary>
        /// GDD Mechanism 1: Hold [E] to fill a circular progress meter. Releasing inside the green zone secures the temple.
        /// </summary>
        private void UpdateLooseScrewTask()
        {
            // Detect press start
            if (Input.GetKeyDown(KeyCode.E))
            {
                m_isHoldingScrew = true;
            }

            // Increment fill while held
            if (m_isHoldingScrew && Input.GetKey(KeyCode.E))
            {
                m_screwProgress += m_config.screwFillRate * Time.deltaTime;
                OnScrewProgressUpdated?.Invoke(m_screwProgress, m_screwMinTarget, m_screwMaxTarget);

                // Overfilled past 100% -> fail immediately (thread stripped)
                if (m_screwProgress > 1.0f)
                {
                    Debug.Log("[RepairWorkbenchSession] Loose Screw: Overfilled past 100% (Screw stripped) -> FAIL");
                    CompleteSession(false);
                    return;
                }
            }

            // Detect release
            if (m_isHoldingScrew && Input.GetKeyUp(KeyCode.E))
            {
                m_isHoldingScrew = false;
                bool success = m_screwProgress >= m_screwMinTarget && m_screwProgress <= m_screwMaxTarget;
                Debug.Log($"[RepairWorkbenchSession] Loose Screw released at {m_screwProgress:P1} (Target: {m_screwMinTarget:P1} - {m_screwMaxTarget:P1}) -> {(success ? "SUCCESS" : "FAIL")}");
                CompleteSession(success);
            }
        }

        #endregion

        #region Task 2: Bent Frame

        /// <summary>
        /// GDD Mechanism 2: An indicator needle oscillates horizontally across a dial.
        /// Press [Space] when the needle aligns with the center target zone.
        /// </summary>
        private void UpdateBentFrameTask()
        {
            m_needleTimer += Time.deltaTime;
            // Oscillates between -1.0 and +1.0 using sine wave
            m_needlePosition = Mathf.Sin(m_needleTimer * m_bentFrameSpeed * Mathf.PI * 2f);

            OnNeedlePositionUpdated?.Invoke(m_needlePosition, m_bentFrameTolerance);

            // Check alignment trigger input [Space]
            if (Input.GetKeyDown(KeyCode.Space))
            {
                bool success = Mathf.Abs(m_needlePosition) <= m_bentFrameTolerance;
                Debug.Log($"[RepairWorkbenchSession] Bent Frame alignment pressed at needle {m_needlePosition:F2} (Tolerance: ±{m_bentFrameTolerance:F2}) -> {(success ? "SUCCESS" : "FAIL")}");
                CompleteSession(success);
            }
        }

        #endregion

        #region Task 3: Broken Arm

        /// <summary>
        /// GDD Mechanism 3: Select / Drag-and-drop the correct replacement arm asset from tray onto socket.
        /// Accepts keyboard shortcuts (1, 2, 3) or direct UI/API selection calls via SelectArmOption.
        /// </summary>
        private void UpdateBrokenArmTask()
        {
            // Allow 1-9 number keys to pick corresponding tray arm option
            for (int i = 0; i < m_armTrayOptions.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                {
                    SelectArmOption(i);
                    return;
                }
            }
        }

        /// <summary>
        /// Validates player selection of a replacement arm from the tray.
        /// Can be called directly from 3D raycast click or UI button event.
        /// </summary>
        /// <param name="optionIndex">Index of the selected replacement arm in the tray.</param>
        public void SelectArmOption(int optionIndex)
        {
            if (!m_isActive) return;

            bool success = (optionIndex == m_correctArmIndex);
            string chosen = (optionIndex >= 0 && optionIndex < m_armTrayOptions.Length) ? m_armTrayOptions[optionIndex] : "Invalid";
            Debug.Log($"[RepairWorkbenchSession] Broken Arm selected '{chosen}' (Target: '{m_targetArmStyle}') -> {(success ? "SUCCESS" : "FAIL")}");
            CompleteSession(success);
        }

        #endregion

        /// <summary>
        /// Concludes the session, fires completion events, and cleans up the active session instance.
        /// </summary>
        public void CompleteSession(bool success)
        {
            if (!m_isActive) return;

            m_isActive = false;
            OnRepairFinished?.Invoke(success, m_taskType);

            if (Active == this)
                Active = null;

            Destroy(gameObject, 0.1f);
        }

        /// <summary>
        /// Cancels the session without finishing.
        /// </summary>
        public void CancelSession()
        {
            if (!m_isActive) return;

            m_isActive = false;
            Debug.Log("[RepairWorkbenchSession] Repair session cancelled by player.");
            OnSessionCancelled?.Invoke();

            if (Active == this)
                Active = null;

            Destroy(gameObject, 0.1f);
        }
    }
}
