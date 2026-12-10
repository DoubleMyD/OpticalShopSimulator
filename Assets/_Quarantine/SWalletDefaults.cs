using UnityEngine;

[CreateAssetMenu(fileName = "SWalletDefaults", menuName = "Economy/Wallet Defaults")]
public class SWalletDefaults : ScriptableObject
{
    public float initialWalletAmount = 100f;
    public float bankruptcyThreshold = 0f;
}
