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

        [Header("Detent Increments")]
        [Tooltip("Sphere diopter change per wheel notch (e.g. 0.25 or 0.50 D)")]
        public float sphereStep = 0.50f;
        public float minSphere = -12.0f;
        public float maxSphere = 8.0f;

        [Tooltip("Cylinder diopter change per wheel notch (e.g. 0.25 D)")]
        public float cylinderStep = 0.25f;
        public float minCylinder = -4.0f;
        public float maxCylinder = 0.0f;

        [Tooltip("Axis rotation degrees per wheel notch (e.g. 5 or 10 deg)")]
        public float axisStep = 5.0f;
        public float minAxis = 0.0f;
        public float maxAxis = 180.0f;

        [Header("Patience & Attentional Stakes")]
        [Tooltip("Customer patience deducted on EVERY wheel notch click")]
        public float patienceCostPerClick = 1.0f;
        [Tooltip("Percentage of customer patience deducted upon manual RMB cancellation")]
        public float cancelPatiencePercentage = 0.10f;

        [Header("Debounce & Pacing")]
        [Tooltip("Seconds after scrolling stops before customer speaks directional cue")]
        public float dialogueDebounceSeconds = 0.25f;

        [Header("Sound Def")]
        public SoundDef soundDef_detentClick;
        public SoundDef soundDef_stepConfirm;
        public SoundDef soundDef_examComplete;
        public SoundDef soundDef_examCancel;
        public SoundDef soundDef_patientAngry;

        [Header("Tolerances by Progression Level")]
        public float rep1_2_SphereTolerance = 1.50f;
        public float rep1_2_PerfectTolerance = 0.25f;

        public float rep3_4_SphereTolerance = 0.75f;
        public float rep3_4_CylinderTolerance = 0.50f;
        public float rep3_4_AxisTolerance = 15.0f;
        public float rep3_4_PerfectTolerance = 0.25f;

        public float rep5_6_SphereTolerance = 0.50f;
        public float rep5_6_CylinderTolerance = 0.25f;
        public float rep5_6_AxisTolerance = 10.0f;
        public float rep5_6_PerfectTolerance = 0.0f; // Exact detent match

        public void GetTolerances(int repLevel, out float sphereTol, out float cylTol, out float axisTol, out float perfectTol)
        {
            if (repLevel >= 5)
            {
                sphereTol = rep5_6_SphereTolerance;
                cylTol = rep5_6_CylinderTolerance;
                axisTol = rep5_6_AxisTolerance;
                perfectTol = rep5_6_PerfectTolerance;
            }
            else if (repLevel >= 3)
            {
                sphereTol = rep3_4_SphereTolerance;
                cylTol = rep3_4_CylinderTolerance;
                axisTol = rep3_4_AxisTolerance;
                perfectTol = rep3_4_PerfectTolerance;
            }
            else
            {
                sphereTol = rep1_2_SphereTolerance;
                cylTol = 1.0f;
                axisTol = 30.0f;
                perfectTol = rep1_2_PerfectTolerance;
            }
        }
    }
}