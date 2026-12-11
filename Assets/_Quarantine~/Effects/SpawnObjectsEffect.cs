using System.Collections;
using System.Collections.Generic;
using Blocks.Gameplay.Core;
using UnityEngine;

public class SpawnObjectsEffect : MonoBehaviour, IInteractionEffect
{
    [Header("Effect Settings")]
    [Tooltip("The priority of this effect in the interaction chain. Higher values are executed first.")]
    [SerializeField] private int priority = 10;
    [Tooltip("When this effect should be applied.")]
    [SerializeField] private EffectTiming timing = EffectTiming.OnSuccess;

    public int Priority => priority;
    public EffectTiming Timing => timing;

    [Header("Prefabs to Spawn")]
    [Tooltip("The prefabs to spawn when this interaction is triggered.")]
    [SerializeField] private List<GameObject> prefabsToSpawn;

    [Header("Spawn Positions")]
    [Tooltip("The transforms to spawn the prefabs at. These should be the root transforms of the prefabs.")]
    [SerializeField] private List<Transform> spawnPositions;

    private void SpawnPrefabs()
    {
        for (int i = 0; i < prefabsToSpawn.Count && i < spawnPositions.Count; i++)
        {
            if (prefabsToSpawn[i] != null && spawnPositions[i] != null)
            {
                Instantiate(prefabsToSpawn[i], spawnPositions[i].position, spawnPositions[i].rotation);
            }
        }
    }

    public IEnumerator ApplyEffect(GameObject interactor, GameObject interactable)
    {
        SpawnPrefabs();
        yield return null;
    }

    public void CancelEffect(GameObject interactor) { }
}
