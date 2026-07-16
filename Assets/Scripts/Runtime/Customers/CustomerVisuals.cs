using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Replaces the CityPeople.cs asset script.
    /// Handles two concerns from that script natively:
    ///   1. Palette/clothing material randomization at spawn.
    ///   2. Idle animation randomization while the customer is waiting.
    ///
    /// The FSM states call this component instead of interacting with
    /// the Animator or CityPeople script directly.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CustomerVisuals : MonoBehaviour
    {
        [Header("Palette Randomization")]
        [Tooltip("Assign all the 'people_pal_...' materials from the CityPeople asset here.")]
        [SerializeField] private Material[] paletteMaterials;

        [Header("Idle Animation Shuffle")]
        [Tooltip("How often (in seconds) the idle animation changes while waiting.")]
        [SerializeField] private float idleShuffleInterval = 15f;
        [SerializeField] private float idleShuffleVariance = 5f;

        private Animator animator;
        private AnimationClip[] availableClips;
        private System.Collections.IEnumerator idleShuffleCoroutine;

        private void Awake()
        {
            animator = GetComponent<Animator>();

            if (animator.runtimeAnimatorController != null)
            {
                availableClips = animator.runtimeAnimatorController.animationClips;
            }
        }

        // ─── Palette ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Picks a random palette material from the assigned list and applies it
        /// to all child renderers. Called by CustomerManager on spawn.
        /// </summary>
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
                // Only replace materials that follow the palette naming convention
                if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("people_pal"))
                {
                    r.material = chosen;
                }
            }
        }

        // ─── Idle Animation Shuffle ─────────────────────────────────────────────────

        /// <summary>
        /// Starts randomly cycling idle animations. Called by WaitState.Enter().
        /// </summary>
        public void StartIdleShuffle()
        {
            StopIdleShuffle(); // ensure no duplicate coroutines
            PlayRandomClip();
            idleShuffleCoroutine = IdleShuffleRoutine();
            StartCoroutine(idleShuffleCoroutine);
        }

        /// <summary>
        /// Stops idle animation shuffling. Called by WaitState.Exit().
        /// </summary>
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
                PlayRandomClip();
            }
        }

        private void PlayRandomClip()
        {
            if (availableClips == null || availableClips.Length == 0) return;
            var clip = availableClips[Random.Range(0, availableClips.Length)];
            animator.CrossFadeInFixedTime(clip.name, 0.5f, -1, Random.value * clip.length);
        }

        // ─── FSM Animator Helpers ─────────────────────────────────────────────────

        public void SetWalking(bool isWalking) 
        {
            animator.SetBool("IsWalking", isWalking);
        }

        public void PlayHappyReaction() 
        {
            animator.SetTrigger("HappyReaction");
        }

        public void PlayAngryReaction() 
        {
            animator.SetTrigger("AngryReaction");
        }
    }
}
