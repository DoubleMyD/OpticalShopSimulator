using UnityEngine;
using Blocks.Gameplay.Customers.Animations;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Replaces the CityPeople.cs asset script.
    /// Handles two concerns:
    ///   1. Palette/clothing material randomization at spawn.
    ///   2. Animation playback — idle shuffle and reaction triggers.
    /// All animator parameters and clip names live in CustomerAnimations.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CustomerVisuals : MonoBehaviour
    {
        [Header("Palette Randomization")]
        [SerializeField] private Material[] paletteMaterials;

        [Header("Idle Animation Shuffle")]
        [SerializeField] private float idleShuffleInterval = 15f;
        [SerializeField] private float idleShuffleVariance = 5f;

        private Animator animator;
        private CustomerAnimations.ClipLookup clips;
        private System.Collections.IEnumerator idleShuffleCoroutine;

        public void Initialize(RuntimeAnimatorController controller)
        {
            animator = GetComponent<Animator>();
            CustomerAnimations.LoadClips(controller, out clips);
        }

        // ─── Palette ───────────────────────────────────────────────────────────────

        public void RandomizePalette()
        {
            if (paletteMaterials == null || paletteMaterials.Length == 0)
            {
                Debug.LogWarning("[CustomerVisuals] No palette materials assigned.", this);
                return;
            }

            Material chosen = paletteMaterials[Random.Range(0, paletteMaterials.Length)];
            var renderers = GetComponentsInChildren<Renderer>();

            foreach (var r in renderers)
            {
                if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("people_pal"))
                    r.material = chosen;
            }
        }

        // ─── Idle Animation Shuffle ───────────────────────────────────────────────

        public void StartIdleShuffle()
        {
            StopIdleShuffle();
            PlayRandomIdle();
            idleShuffleCoroutine = IdleShuffleRoutine();
            StartCoroutine(idleShuffleCoroutine);
        }

        public void StopIdleShuffle()
        {
            if (idleShuffleCoroutine != null)
            {
                StopCoroutine(idleShuffleCoroutine);
                idleShuffleCoroutine = null;
            }
        }

        private System.Collections.IEnumerator IdleShuffleRoutine()
        {
            while (true)
            {
                float wait = idleShuffleInterval + Random.Range(0f, idleShuffleVariance);
                yield return new WaitForSeconds(wait);
                PlayRandomIdle();
            }
        }

        private void PlayRandomIdle()
        {
            string[] idleClips = new[]
            {
                CustomerAnimations.ClipNames.IdleV1,
                CustomerAnimations.ClipNames.IdleV2,
                CustomerAnimations.ClipNames.IdleV3,
            };

            string name = idleClips[Random.Range(0, idleClips.Length)];
            if (clips.TryGet(name, out AnimationClip clip))
                animator.CrossFadeInFixedTime(clip.name, 0f, -1, Random.value * clip.length);
        }

        // ─── FSM Animator Helpers ──────────────────────────────────────────────────

        public void SetWalking(bool isWalking)
        {
            animator.SetBool(CustomerAnimations.ParamIsWalking, isWalking);
        }

        public void PlayHappyReaction()
        {
            animator.SetTrigger(CustomerAnimations.ParamHappyReaction);
        }

        public void PlayAngryReaction()
        {
            animator.SetTrigger(CustomerAnimations.ParamAngryReaction);
        }

        /// <summary>
        /// Play a specific animation clip by its known name.
        /// Returns false if the clip isn't found in the controller.
        /// </summary>
        public bool TryPlayClip(string clipName, float normalizedTime = 0f)
        {
            if (!clips.TryGet(clipName, out AnimationClip clip))
                return false;

            animator.CrossFadeInFixedTime(clip.name, 0f, -1, normalizedTime);
            return true;
        }
    }
}
