using UnityEngine;

/// <summary>
/// Abstracts instantaneous position teleportation.
/// </summary>
public interface ITeleport
{
    void SetPosition(Vector3 position);
    void SetRotation(Quaternion rotation);
}

