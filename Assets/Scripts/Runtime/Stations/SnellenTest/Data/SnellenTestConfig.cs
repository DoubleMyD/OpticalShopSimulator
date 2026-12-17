using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Stations.SnellenTest.Data
{
    [CreateAssetMenu(fileName = "SnellenTestConfig", menuName = "Stations/Snellen Test Config")]
    public class SnellenTestConfig : ScriptableObject
    {
        [Header("Input Maps & Transitions")]
        public GameEvent onSwitchToMinigameInputMap;
        public GameEvent onSwitchToPlayerInputMap;

        public float playerTeleportDuration = 1f;
        public AnimationCurve playerTeleportEasingCurve;
        public float phoropterTeleportDuration = 1f;

        [Header("Detent Increments (Master GDD §20.3)")]
        [Tooltip("Sphere diopter change per wheel notch (0.50 D steps per GDD §20.3)")]
        public float sphereStep = 0.50f;
        public float minSphere = -3.0f;
        public float maxSphere = 3.0f;

        [Tooltip("Cylinder diopter change per wheel notch (0.25 D steps per GDD §20.3)")]
        public float cylinderStep = 0.25f;
        public float minCylinder = -2.0f;
        public float maxCylinder = 0.0f;

        [Tooltip("Axis rotation degrees per wheel notch (10 deg steps mod 180 per GDD §20.3)")]
        public float axisStep = 10.0f;
        public float minAxis = 0.0f;
        public float maxAxis = 180.0f;

        [Header("Patience & Attentional Stakes")]
        [Tooltip("Optional per-click patience cost (0 in GDD §6/§7.1; real-time decay applies instead)")]
        public float patienceCostPerClick = 0.0f;
        [Tooltip("Percentage of customer patience deducted upon manual RMB cancellation")]
        public float cancelPatiencePercentage = 0.10f;

        [Header("Debounce & Pacing")]
        [Tooltip("Seconds after scrolling stops before customer speaks directional cue")]
        public float dialogueDebounceSeconds = 0.25f;
    }
}