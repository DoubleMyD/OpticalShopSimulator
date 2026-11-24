using System;
using OpticalShop.Domain.Stations;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Base MonoBehaviour bridge connecting physical Unity scene interactables (colliders, raycasts)
    /// to pure C# IStationSession domain engines.
    /// Manages player interaction lifecycle, camera focus, and outcome handling.
    /// </summary>
    public abstract class StationBridgeBase<TSession> : MonoBehaviour where TSession : class, IStationSession
    {
        public TSession ActiveSession { get; protected set; }
        public bool IsSessionActive => ActiveSession != null && ActiveSession.IsActive;

        [Header("Camera & Station Anchors")]
        [SerializeField] protected Transform _playerInteractionAnchor;
        [SerializeField] protected Transform _stationCameraTarget;

        public event Action<MinigameOutcome> OnSessionCompleted;

        public virtual void StartSession(TSession session)
        {
            ActiveSession = session ?? throw new ArgumentNullException(nameof(session));
            OnSessionStarted();
        }

        protected virtual void OnSessionStarted() { }

        public virtual void CancelSession()
        {
            if (ActiveSession != null && ActiveSession.IsActive)
            {
                ActiveSession.TerminateSession();
                OnSessionEnded();
            }
        }

        protected virtual void CompleteSession(MinigameOutcome outcome)
        {
            OnSessionCompleted?.Invoke(outcome);
            OnSessionEnded();
        }

        protected virtual void OnSessionEnded()
        {
            ActiveSession = null;
        }
    }
}
