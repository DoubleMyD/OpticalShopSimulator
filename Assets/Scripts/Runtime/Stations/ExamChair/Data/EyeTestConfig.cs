using Blocks.Gameplay.Core;
using UnityEngine;

[CreateAssetMenu(fileName = "EyeTestConfig", menuName = "Stations/Eye Test Config")]
public class EyeTestConfig : ScriptableObject
{
    public GameEvent onSwitchToMinigameInputMap;
    public GameEvent onSwitchToPlayerInputMap;

    public float playerTeleportDuration = 1f;
    public AnimationCurve playerTeleportEasingCurve;

    public float phoropterTeleportDuration = 1f;
}