using System.Collections.Generic;
using UnityEngine;

namespace Blocks.Gameplay.Customers.Animations
{
    public static class CustomerAnimations
    {
        public static class Params
        {
            // ─── Animator parameters ──────────────────────────────────────────────────
            public const string IsWalking = "IsWalking";
            public const string IsSitting = "IsSitting";
            public const string HappyReactionTrigger = "HappyReaction";
            public const string AngryReactionTrigger = "AngryReaction";
        }

        // ─── Animation clips (assign in inspector or via [RuntimeAnimatorController].animationClips) ──

        /// <summary>
        /// Call this with the runtime animator controller at startup to populate clip lookups.
        /// </summary>
        public static void LoadClips(RuntimeAnimatorController controller, out ClipLookup lookup)
        {
            var clips = new Dictionary<string, AnimationClip>();
            if (controller != null)
            {
                Motion[] motions = controller.animationClips;
                foreach (Motion motion in motions)
                {
                    if (motion is AnimationClip clip && !string.IsNullOrEmpty(clip.name))
                        clips[clip.name] = clip;
                }
            }
            lookup = new ClipLookup(clips);
        }

        public readonly struct ClipLookup
        {
            private readonly Dictionary<string, AnimationClip> _clips;

            internal ClipLookup(Dictionary<string, AnimationClip> clips)
            {
                _clips = clips;
            }

            public bool TryGet(string clipName, out AnimationClip clip) => _clips.TryGetValue(clipName, out clip);
        }

        // ─── Preset clip names (for reference / validation) ──────────────────────

        public static class ClipNames
        {
            // Idle variants
            public const string IdleV1 = "idle_f_1_150f";
            public const string IdleV2 = "idle_f_2_190f";
            public const string IdleV3 = "idle_selfcheck_1_300f";

            // Locomotion
            public const string Walk = "locom_f_basicWalk_30f";
            public const string Jog = "locom_f_jogging_30f";
            public const string Run = "locom_f_running_20f";

            // Reactions
            public const string Dance = "dance_afro_56f";
            public const string Exercise = "exercise_warmingUp_170f";
        }
    }

}
