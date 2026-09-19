using System;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    public interface IQueueableStation
    {
        int EnqueueNPC(GameObject npcObj);
        void RemoveFromQueue(GameObject npcObj);
        int GetQueuePosition(GameObject npcObj);
        Vector3 ComputeQueuePositionForIndex(int targetIndex);
        Vector3 ComputeNextQueuePosition();

        event Action<GameObject> OnStationAvailableForQueuedNPC;
    }
}