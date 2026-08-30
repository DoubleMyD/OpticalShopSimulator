using System.Collections;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LensCutter.UI
{
    /// <summary>
    /// Presenter component connecting LensCutterSession domain events to LensCutterView.
    /// Handles panel visibility, gauge updates, shatter notifications, and stop input.
    /// </summary>
    public class LensCutterPresenter : MonoBehaviour
    {
        [SerializeField] private LensCutterView view;

        private Coroutine m_hideCoroutine;

        private void Awake()
        {
            if (view == null)
                view = GetComponent<LensCutterView>();
        }

        private void Start()
        {
            if (view != null)
                view.SetVisible(false);
        }

        private void OnEnable()
        {
            LensCutterSession.OnCuttingProgressUpdated += HandleProgressUpdated;
            LensCutterSession.OnDampingStateChanged += HandleDampingChanged;
            LensCutterSession.OnLensShattered += HandleLensShattered;
            LensCutterSession.OnCuttingCompleted += HandleCuttingCompleted;
            LensCutterSession.OnSessionCancelled += HandleSessionCancelled;

            if (view != null)
                view.OnStopClicked += HandleStopClicked;
        }

        private void OnDisable()
        {
            LensCutterSession.OnCuttingProgressUpdated -= HandleProgressUpdated;
            LensCutterSession.OnDampingStateChanged -= HandleDampingChanged;
            LensCutterSession.OnLensShattered -= HandleLensShattered;
            LensCutterSession.OnCuttingCompleted -= HandleCuttingCompleted;
            LensCutterSession.OnSessionCancelled -= HandleSessionCancelled;

            if (view != null)
                view.OnStopClicked -= HandleStopClicked;

            if (m_hideCoroutine != null)
            {
                StopCoroutine(m_hideCoroutine);
                m_hideCoroutine = null;
            }
        }

        private void HandleProgressUpdated(float progress01, float stress01)
        {
            if (view == null) return;

            view.SetVisible(true);
            view.HideStatusBanner();
            view.SetProgress(progress01);
            view.SetStress(stress01);
        }

        private void HandleDampingChanged(bool isDamping)
        {
            view?.SetDamping(isDamping);
        }

        private void HandleLensShattered()
        {
            if (view == null) return;

            view.ShowStatusBanner("LENS SHATTERED! (Thermal Overload)", false);
            if (m_hideCoroutine != null) StopCoroutine(m_hideCoroutine);
            m_hideCoroutine = StartCoroutine(HideAfterDelay(1.8f));
        }

        private void HandleCuttingCompleted(GlassesItemData glassesData)
        {
            if (view == null) return;

            string msg = glassesData.IsPerfectFit
                ? "CUTTING COMPLETE! (Perfect Fit 1.5x Bonus)"
                : "CUTTING COMPLETE! Glasses Assembled";

            view.ShowStatusBanner(msg, true);
            if (m_hideCoroutine != null) StopCoroutine(m_hideCoroutine);
            m_hideCoroutine = StartCoroutine(HideAfterDelay(1.5f));
        }

        private void HandleSessionCancelled()
        {
            if (view != null)
                view.SetVisible(false);
        }

        private void HandleStopClicked()
        {
            if (LensCutterSession.Active != null)
            {
                LensCutterSession.Active.CancelSession();
            }
            else if (view != null)
            {
                view.SetVisible(false);
            }
        }

        private IEnumerator HideAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (view != null)
                view.SetVisible(false);
            m_hideCoroutine = null;
        }
    }
}
