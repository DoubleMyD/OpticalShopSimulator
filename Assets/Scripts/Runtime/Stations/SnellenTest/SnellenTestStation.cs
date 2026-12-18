using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.Animations;
using Blocks.Gameplay.Customers.UI;
using Blocks.Gameplay.Stations.SnellenTest;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.DayCycleLoop;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;
using DomainPrescription = OpticalShop.Domain.Customers.Prescription;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Exam Chair + Phoropter station. Implements IInteractable via StationComponent base class.
    /// Delegates target Rx generation, 3-phase progression, mod-180° axis math, upgrades, and
    /// Perfect/Sloppy Fit evaluation to instance-scoped SnellenExamSession.
    /// Awards $0 and 0 XP at the chair per WF-003 and GDD §§3 &amp; 7.1, attaching ExamResult to the
    /// customer's order/ticket for downstream Lens Cutter and Checkout processing.
    /// </summary>
    public class SnellenTestStation : InteractableStationComponent
    {
        #region Fields & Properties

        [Header("Session Configuration")]
        [SerializeField] private GameObject snellenTestSessionPrefab;
        [SerializeField] private SnellenTestConfig snellenTestConfig;
        [SerializeField] private Transform playerMinigamePosition;
        [SerializeField] private Transform phoropterTargetPosition;

        [Header("Chair Setup")]
        [SerializeField] private Transform phoropterTransform;
        [SerializeField] private Transform chairTransform;
        [SerializeField] private Transform approachPoint;
        [SerializeField] private Transform sitPoint;
        [SerializeField] private SnellenChartBlur snellenChartBlur;

        [Header("Ticket Spawn")]
        [SerializeField] private Transform ticketSpawnAnchor;
        [SerializeField] private GameObject defaultTicketPrefab;

        [Header("Phases")]
        [SerializeField] private bool morningOnly = false; // phase gating direction controlled by OnCanInteract

        [Header("Testing")]
        [SerializeField] private bool testSeatCustomer = false; // default true for station testing — set false in production when customer AI is wired

        private bool isCustomerSeated;
        private SnellenTestData currentExamData;
        private SnellenTestSession _activeSession;
        private IAudioPort _audioPortOverride;

        /// <summary>
        /// Event raised when a Snellen Eye Test begins. Payload contains phoropter + prescription data.
        /// Minigame UI subscribes to this event.
        /// </summary>
        public System.Action<SnellenTestData> OnEyeTestStarted;

        /// <summary>
        /// Event raised when the eye test completes. No payload.
        /// </summary>
        public System.Action OnEyeTestCompleted;

        /// <summary>
        /// Event raised with a PrescriptionTicket after session completion for downstream Lens Cutter / Checkout.
        /// </summary>
        public System.Action<PrescriptionTicket> OnTicketGenerated;

        /// <summary>
        /// Event raised when an eye exam completes with a result. Payload contains outcome type, prescription value, and fit quality.
        /// </summary>
        public System.Action<ExamResultData> OnExamResult;

        public System.Action<bool> OnExamFinished;

        /// <summary>
        /// Called when the exam finishes.
        /// </summary>
        public void CompleteExam(bool success)
        {
            OnExamFinished?.Invoke(success);
        }

        public bool IsCustomerSeated => isCustomerSeated;
        public SnellenTestSession ActiveSession => _activeSession;
        public SnellenExamSession ActiveDomainSession => _activeSession != null ? _activeSession.DomainSession : null;
        public bool HasActiveSession => _activeSession != null && _activeSession.IsActive;
        public DomainPrescription LastCompletedPrescription { get; private set; }
        public PrescriptionTicket? LastCompletedTicket { get; private set; }
        public PrescriptionTicketItem LastSpawnedTicketItem { get; private set; }

        public void SetAudioPort(IAudioPort audioPort)
        {
            _audioPortOverride = audioPort;
        }

        /// <summary>Returns the current exam data for editor inspection.</summary>
        public SnellenTestData GetCurrentExamData() => currentExamData;

        public struct ExamResultData
        {
            public ExamResultType Type;
            public float MyopiaValue;
            public bool PerfectFit;
            public bool SloppyFit;
            public SnellenExamQuality Quality;
            public DomainPrescription DomainPrescription;
        }

        public enum ExamResultType
        {
            Perfect,
            Success,
            Fail,
            SloppyFit
        }

        #endregion

        public override void ReleaseStation()
        {
            base.ReleaseStation();
            isCustomerSeated = false;
            currentExamData = null;
            UnbindSessionEvents();
            _activeSession = null;
        }

        #region Dynamic Prompt & Focus Logic

        public override string InteractionPromptText
        {
            get
            {
                if (testSeatCustomer || isCustomerSeated)
                {
                    return promptText; // e.g., "Start Eye Exam [E]"
                }

                return "Waiting for Customer";
            }
        }

        protected override bool OnCanBeFocused(GameObject interactor)
        {
            DayPhase phase = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle()?.CurrentPhase
                ?? FindAnyObjectByType<DayCycleStateCache>()?.CurrentPhase
                ?? DayPhase.Morning;

            if (morningOnly && phase != DayPhase.Morning)
                return false;

            if (!morningOnly && phase == DayPhase.Morning)
                return false;

            return isCustomerSeated;
        }

        protected override bool OnCanInteract(GameObject interactor)
        {
            return testSeatCustomer || isCustomerSeated;
        }

        protected override void OnInteract(GameObject interactor)
        {
            if (HasActiveSession)
            {
                Debug.LogWarning("[ExamChairStation] Session already active!");
                return;
            }

            var fsm = CurrentCustomerStateMachine;
            var customerPatience = fsm?.Patience;
            if (fsm != null)
            {
                fsm.GetComponentInChildren<PatienceBarController>()?.ShowPatienceBar();
                customerPatience?.ResumeDecay();
            }

            var gcr = GameCompositionRoot.Instance;
            var dayCycle = gcr?.DayCycleRepository?.GetDayCycle();
            var repEngine = gcr?.ReputationRepository?.GetReputationEngine();
            int repLevel = dayCycle != null && dayCycle.CurrentPhase == DayPhase.Open
                ? dayCycle.SnapshottedOpenRepLevel
                : (repEngine?.CurrentLevel ?? 1);

            var progression = gcr?.ShopProgressionRepository?.GetProgression();
            bool hasAutoPhoropter = progression?.HasUpgrade(ShopUpgradeCatalog.AutoPhoropterId) ?? false;
            bool hasDigitalRefractor = progression?.HasUpgrade(ShopUpgradeCatalog.DigitalRefractorId) ?? false;
            IRandomProvider rng = gcr?.RandomProvider ?? new DefaultRandomProvider();

            var domainCustomer = (fsm != null && gcr?.CustomerRepository != null)
                ? gcr.CustomerRepository.GetCustomerById(fsm.CustomerId)
                : null;
            bool forceSphereOnly = domainCustomer?.OrderRequest?.ForceSphereOnlyExam ?? false;

            DomainPrescription targetPrescription = ResolveTargetPrescription(
                fsm,
                domainCustomer,
                repLevel,
                forceSphereOnly,
                rng);

            var domainSession = new SnellenExamSession(
                targetPrescription,
                repLevel,
                hasAutoPhoropter,
                hasDigitalRefractor,
                rng,
                forceSphereOnly);

            EyeMeasurement targetOD = new EyeMeasurement(
                domainSession.TargetPrescription.SphereOD,
                domainSession.TargetPrescription.CylinderOD,
                domainSession.TargetPrescription.AxisOD);
            EyeMeasurement targetOS = new EyeMeasurement(
                domainSession.TargetPrescription.SphereOS,
                domainSession.TargetPrescription.CylinderOS,
                domainSession.TargetPrescription.AxisOS);

            currentExamData = new SnellenTestData(
                phoropterTransform,
                chairTransform,
                targetOD,
                targetOS,
                domainSession.IsAstigmatismRequired)
            {
                DomainTargetPrescription = domainSession.TargetPrescription
            };

            if (snellenTestSessionPrefab == null)
            {
                Debug.LogError("[ExamChairStation] snellenTestSessionPrefab is not assigned in the Inspector!", this);
                return;
            }

            var go = Instantiate(snellenTestSessionPrefab);
            var session = go.GetComponent<SnellenTestSession>();
            if (session == null)
            {
                Debug.LogError("[ExamChairStation] Assigned snellenTestSessionPrefab does not contain SnellenTestSession!", this);
                Destroy(go);
                return;
            }

            _activeSession = session;
            var chartBlur = snellenChartBlur != null
                ? snellenChartBlur
                : GetComponent<SnellenChartBlur>()
                  ?? GetComponentInChildren<SnellenChartBlur>(true)
                  ?? GetComponentInParent<SnellenChartBlur>()
                  ?? FindAnyObjectByType<SnellenChartBlur>();
            var phoropterDial = phoropterTransform != null ? phoropterTransform.GetComponent<PhoropterDial>() : null;

            session.Initialize(
                currentExamData,
                snellenTestConfig,
                domainSession,
                playerMinigamePosition,
                phoropterTargetPosition,
                customerPatience,
                chartBlur,
                phoropterDial,
                ResolveAudioPort());

            BindSessionEvents(session);

            session.StartMiniGame();

            FireMinigameStarted();
            OnEyeTestStarted?.Invoke(currentExamData);
        }

        protected override void OnInteractionFailed(GameObject interactor)
        {
            Debug.Log("[ExamChairStation] Cannot start exam: No customer is seated in the chair!");
        }

        #endregion

        #region EyeTest Session Callbacks

        private void BindSessionEvents(SnellenTestSession session)
        {
            if (session == null)
                return;

            session.OnTicketGenerated += HandleTicketGenerated;
            session.OnSessionCancelled += HandleSessionCancelled;
            session.OnSessionAborted += HandleSessionAborted;
        }

        private void UnbindSessionEvents()
        {
            if (_activeSession == null)
                return;

            _activeSession.OnTicketGenerated -= HandleTicketGenerated;
            _activeSession.OnSessionCancelled -= HandleSessionCancelled;
            _activeSession.OnSessionAborted -= HandleSessionAborted;
        }

        private void HandleTicketGenerated(PrescriptionTicket ticket)
        {
            DomainPrescription measuredDomainRx = _activeSession?.FinalizedPrescription
                ?? new DomainPrescription(
                    ticket.MeasuredOD.Sphere,
                    ticket.MeasuredOS.Sphere,
                    ticket.MeasuredOD.Cylinder,
                    ticket.MeasuredOS.Cylinder,
                    Mathf.RoundToInt(ticket.MeasuredOD.Axis),
                    Mathf.RoundToInt(ticket.MeasuredOS.Axis),
                    isMeasured: true,
                    isPerfectFit: ticket.PerfectFit,
                    isSloppyFit: ticket.SloppyFit);

            UnbindSessionEvents();
            _activeSession = null;

            LastCompletedPrescription = measuredDomainRx;
            LastCompletedTicket = ticket;

            // Attach ExamResult (PerfectFit / SloppyFit + measured Rx) to customer's order/request for Lens Cutter & Checkout.
            // WF-003: $0 cash and 0 XP awarded at the exam chair.
            var fsmTicket = CurrentCustomerStateMachine;
            if (fsmTicket != null)
            {
                if (fsmTicket.HasRequest)
                {
                    var req = fsmTicket.Request;
                    req.MeasuredOD = ticket.MeasuredOD;
                    req.MeasuredOS = ticket.MeasuredOS;
                    req.ExamCompleted = true;
                    req.IsPerfectFit = ticket.PerfectFit;
                    req.IsSloppyFit = ticket.SloppyFit;
                    req.ExamQuality = ticket.Quality;
                    fsmTicket.SetRequest(req);
                }

                var customerRepo = GameCompositionRoot.Instance?.CustomerRepository;
                var domainCustomer = customerRepo?.GetCustomerById(fsmTicket.CustomerId);
                if (domainCustomer != null)
                {
                    domainCustomer.CompleteEyeExam(measuredDomainRx);
                }
            }

            SpawnPrescriptionTicketItem(ticket);

            OnTicketGenerated?.Invoke(ticket);
            OnExamResult?.Invoke(new ExamResultData
            {
                Type = ticket.PerfectFit ? ExamResultType.Perfect : ExamResultType.SloppyFit,
                MyopiaValue = ticket.MyopiaValue,
                PerfectFit = ticket.PerfectFit,
                SloppyFit = ticket.SloppyFit,
                Quality = ticket.Quality,
                DomainPrescription = measuredDomainRx
            });

            CompleteExam(true);
            CompleteInteraction(true);
            ReleaseStation();
        }

        private void SpawnPrescriptionTicketItem(PrescriptionTicket ticket)
        {
            Transform spawnPoint = ticketSpawnAnchor != null ? ticketSpawnAnchor : (approachPoint != null ? approachPoint : transform);
            GameObject ticketObj;
            if (defaultTicketPrefab != null)
            {
                ticketObj = Instantiate(defaultTicketPrefab, spawnPoint.position, spawnPoint.rotation);
            }
            else
            {
                ticketObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ticketObj.transform.localScale = new Vector3(0.15f, 0.01f, 0.2f);
                ticketObj.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            }

            var ticketItem = ticketObj.GetComponent<PrescriptionTicketItem>();
            if (ticketItem == null)
            {
                ticketItem = ticketObj.AddComponent<PrescriptionTicketItem>();
            }
            ticketItem.Initialize(ticket);
            LastSpawnedTicketItem = ticketItem;
            Debug.Log($"[ExamChairStation] Spawned PrescriptionTicketItem (OD:{ticket.MeasuredOD.Sphere:F2}D, OS:{ticket.MeasuredOS.Sphere:F2}D, Quality={ticket.Quality}).");
        }

        private void HandleSessionCancelled()
        {
            UnbindSessionEvents();
            _activeSession = null;
            CompleteExam(false);
            CompleteInteraction(false);

            // Customer remains seated; real-time seated patience decay (1.0 u/s) continues per GDD §6.
            Debug.Log("[ExamChairStation] Exam cancelled. Customer remains seated.");
        }

        private void HandleSessionAborted()
        {
            UnbindSessionEvents();
            _activeSession = null;
            CompleteExam(false);
            CompleteInteraction(false);
            // NOTE: do NOT call ReleaseStation here — ExitAngryState needs IsOccupiedBy to return true
            // so it can properly clear station state. Session destruction + event unbind handled above.

            Debug.LogWarning("[ExamChairStation] Customer ran out of patience during the eye exam and stormed out!");
        }

        /// <summary>
        /// Called by the Snellen Eye Test minigame when it completes. Restores player input.
        /// </summary>
        public void CompleteEyeTest(bool success)
        {
            var fps = FindAnyObjectByType<CPlayerController>();
            if (fps != null) fps.SetInputEnabled(true);

            // Show patience bar after test completes
            var patienceBar = m_currentCustomer?.GetComponent<PatienceBarController>();
            patienceBar?.ShowPatienceBar();

            m_currentCustomer = null;
            OnEyeTestCompleted?.Invoke();
        }

        /// <summary>
        /// Called by customer AI when a customer sits in the chair.
        /// </summary>
        public void SetCustomerSeated(bool seated)
        {
            isCustomerSeated = seated;
        }

        #endregion

        #region Customer API Implementation

        public override Transform GetApproachPoint() => approachPoint != null ? approachPoint : transform;
        public override StationPose WaitPose => StationPose.Standing;
        public override Transform GetWaitMinigamePoint() => sitPoint != null ? sitPoint : transform;
        public override StationPose WaitMinigamePose => StationPose.Sitting;

        public override void NotifyCustomerArrived(GameObject customer)
        {
            base.NotifyCustomerArrived(customer);
            SetCustomerSeated(true);
        }

        /// <summary>
        /// Handles incoming customer requests. Accepts optical FrameSale requests.
        /// </summary>
        public override void HandleCustomerRequest(CustomerRequest request)
        {
            if (request.Type != RequestType.FrameSale) return;
        }

        #endregion

        /// <summary>
        /// Resets station state (called at start of each Open Phase).
        /// </summary>
        public void ResetState()
        {
            if (_activeSession != null)
            {
                UnbindSessionEvents();
                if (_activeSession.IsActive)
                    _activeSession.Cancel();
                _activeSession = null;
            }

            isCustomerSeated = false;
            currentExamData = null;
            LastCompletedPrescription = null;
            LastCompletedTicket = null;
            LastSpawnedTicketItem = null;
            ReleaseStation();
        }

        private IAudioPort ResolveAudioPort()
        {
            return _audioPortOverride ?? GameCompositionRoot.Instance?.AudioPort;
        }

        private static DomainPrescription ResolveTargetPrescription(
            CustomerStateMachine fsm,
            OpticalShop.Domain.Customers.Customer domainCustomer,
            int repLevel,
            bool forceSphereOnly,
            IRandomProvider rng)
        {
            bool astigmatismEnabled = repLevel >= 3 && !forceSphereOnly;
            float maxMag = repLevel <= 2 ? 2.00f : 3.00f;

            if (domainCustomer?.Prescription != null &&
                (Mathf.Abs(domainCustomer.Prescription.SphereOD) > 0.001f || Mathf.Abs(domainCustomer.Prescription.SphereOS) > 0.001f))
            {
                return NormalizeTargetPrescription(
                    domainCustomer.Prescription.SphereOD,
                    domainCustomer.Prescription.SphereOS,
                    domainCustomer.Prescription.CylinderOD,
                    domainCustomer.Prescription.CylinderOS,
                    domainCustomer.Prescription.AxisOD,
                    domainCustomer.Prescription.AxisOS,
                    maxMag,
                    astigmatismEnabled);
            }

            if (fsm != null && fsm.HasRequest &&
                (Mathf.Abs(fsm.Request.TargetOD.Sphere) > 0.001f || Mathf.Abs(fsm.Request.TargetOS.Sphere) > 0.001f))
            {
                return NormalizeTargetPrescription(
                    fsm.Request.TargetOD.Sphere,
                    fsm.Request.TargetOS.Sphere,
                    fsm.Request.TargetOD.Cylinder,
                    fsm.Request.TargetOS.Cylinder,
                    Mathf.RoundToInt(fsm.Request.TargetOD.Axis),
                    Mathf.RoundToInt(fsm.Request.TargetOS.Axis),
                    maxMag,
                    astigmatismEnabled);
            }

            return SnellenExamSession.GenerateTargetPrescription(repLevel, rng, forceSphereOnly);
        }

        private static DomainPrescription NormalizeTargetPrescription(
            float rawSphereOD,
            float rawSphereOS,
            float rawCylOD,
            float rawCylOS,
            int rawAxisOD,
            int rawAxisOS,
            float maxMag,
            bool astigmatismEnabled)
        {
            float sphereOD = NormalizeSphere(rawSphereOD, maxMag);
            float sphereOS = NormalizeSphere(rawSphereOS, maxMag);

            float cylOD = astigmatismEnabled ? NormalizeCylinder(rawCylOD) : 0f;
            float cylOS = astigmatismEnabled ? NormalizeCylinder(rawCylOS) : 0f;

            int axisOD = astigmatismEnabled && Mathf.Abs(cylOD) > 0.001f ? NormalizeAxisStep10(rawAxisOD) : 0;
            int axisOS = astigmatismEnabled && Mathf.Abs(cylOS) > 0.001f ? NormalizeAxisStep10(rawAxisOS) : 0;

            return new DomainPrescription(sphereOD, sphereOS, cylOD, cylOS, axisOD, axisOS, isMeasured: false, isPerfectFit: false);
        }

        private static float NormalizeSphere(float value, float maxMag)
        {
            float clamped = Mathf.Clamp(value, -maxMag, maxMag);
            float quantized = Mathf.Round(clamped * 2f) / 2f;
            if (Mathf.Abs(quantized) < 0.001f)
                quantized = -SnellenExamSession.SPHERE_STEP_DIOPTERS;
            return quantized;
        }

        private static float NormalizeCylinder(float value)
        {
            if (Mathf.Abs(value) < 0.25f)
                return 0f;

            float clamped = Mathf.Clamp(value, -2.00f, -0.50f);
            return Mathf.Round(clamped * 4f) / 4f;
        }

        private static int NormalizeAxisStep10(int degrees)
        {
            int rounded = Mathf.RoundToInt(degrees / 10f) * 10;
            int mod = SnellenExamSession.NormalizeAxisMod180(rounded);
            return mod == 0 ? 180 : mod;
        }
    }
}
