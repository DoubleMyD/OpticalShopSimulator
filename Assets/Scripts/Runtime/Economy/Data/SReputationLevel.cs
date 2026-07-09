using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SReputationLevel", menuName = "Economy/Reputation Level")]
public class SReputationLevel : ScriptableObject
{
    public int level;
    public float xpRequired;
    public List<UnlockType> unlocks;
}
