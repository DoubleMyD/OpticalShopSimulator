using System.Collections.Generic;
using Blocks.Gameplay.Customers.Animations;
using UnityEngine;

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
    public class CustomerVisuals : MonoBehaviour, ICustomerVisuals
    {
        [Header("Palette Randomization")]
        [SerializeField] private Material[] paletteMaterials;

        [Header("Idle Animation Shuffle")]
        [SerializeField] private float idleShuffleInterval = 15f;
        [SerializeField] private float idleShuffleVariance = 5f;

        private Animator animator;
        private Dictionary<string, AnimationClip> clips;
        private System.Collections.IEnumerator idleShuffleCoroutine;

        public void Initialize(RuntimeAnimatorController controller)
        {
            animator = GetComponent<Animator>();
            clips = CustomerAnimations.LoadClips(controller);
        }

        #region Palette

        public void RandomizePalette()
        {
            if (paletteMaterials == null || paletteMaterials.Length == 0)
            {
                Debug.LogWarning("[CustomerVisuals] No palette materials assigned.", this);
                return;
            }

            Material chosen = paletteMaterials[Random.Range(0, paletteMaterials.Length)];
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("people_pal"))
                    r.material = chosen;
            }
        }

        #endregion

        #region Idel Animation Shuffle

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

        private static readonly string[] IdleClips =

        {
            CustomerAnimations.ClipNames.IdleV1,
            CustomerAnimations.ClipNames.IdleV2,
            CustomerAnimations.ClipNames.IdleV3,
        };

        private void PlayRandomIdle()
        {
            string name = IdleClips[Random.Range(0, IdleClips.Length)];
            if (clips.TryGetValue(name, out AnimationClip clip))
                animator.CrossFadeInFixedTime(clip.name, 0f, -1, Random.value * clip.length);
        }
        #endregion

        #region FSM Animator Helpers

        public void SetPose(StationPose pose)
        {
            if (animator == null) return;

            switch (pose)
            {
                case StationPose.Sitting:
                    animator.SetBool(CustomerAnimations.Params.IsWalking, false);
                    animator.SetBool(CustomerAnimations.Params.IsSitting, true);
                    break;

                case StationPose.Standing:
                    animator.SetBool(CustomerAnimations.Params.IsWalking, false);
                    animator.SetBool(CustomerAnimations.Params.IsSitting, false);
                    break;

                case StationPose.Walking:
                    animator.SetBool(CustomerAnimations.Params.IsWalking, true);
                    animator.SetBool(CustomerAnimations.Params.IsSitting, false);
                    break;

                default:
                    break;
            }
        }

        public void SetWalking(bool isWalking)
        {
            if (animator == null) return;

            animator.SetBool(CustomerAnimations.Params.IsWalking, isWalking);

            // If the customer starts walking, they naturally stand up
            if (isWalking)
            {
                animator.SetBool(CustomerAnimations.Params.IsSitting, false);
            }
        }

        public void SetSitting(bool isSitting)
        {
            animator.SetBool(CustomerAnimations.Params.IsSitting, isSitting);
        }

        public void PlayHappyReaction()
        {
            if (animator == null)
            {
                Debug.LogError("[CustomerVisuals] Animator is null. Did you call Initialize(controller)?", this);
                return;
            }
            animator.SetTrigger(CustomerAnimations.Params.HappyReactionTrigger);
        }

        public void PlayAngryReaction()
        {
            if (animator == null)
            {
                Debug.LogError("[CustomerVisuals] Animator is null. Did you call Initialize(controller)?", this);
                return;
            }
            animator.SetTrigger(CustomerAnimations.Params.AngryReactionTrigger);
        }

        public void SitIdle()
        {
            animator.SetBool(CustomerAnimations.Params.IsWalking, false);
            animator.SetBool(CustomerAnimations.Params.IsSitting, true);
        }

        public void StandIdle()
        {
            animator.SetBool(CustomerAnimations.Params.IsWalking, true);
            animator.SetBool(CustomerAnimations.Params.IsSitting, false);
        }

        #endregion



        /// <summary>
        /// Play a specific animation clip by its known name.
        /// Returns false if the clip isn't found in the controller.
        /// </summary>
        public bool TryPlayClip(string clipName, float normalizedTime = 0f)
        {
            if (animator == null)
            {
                Debug.LogError("[CustomerVisuals] Animator is null. Did you call Initialize(controller)?", this);
                return false;
            }
            if (!clips.TryGetValue(clipName, out AnimationClip clip))
            {
                Debug.LogWarning($"[CustomerVisuals] Clip '{clipName}' not found. LoadClips needs controller assigned.", this);
                return false;
            }

            animator.CrossFadeInFixedTime(clip.name, 0f, -1, normalizedTime);
            return true;
        }
    }
}
