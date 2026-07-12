using UnityEngine;

    /// <summary>
    /// Abstracts applying external horizontal force to a character.
    /// </summary>
    public interface IExternalForce { void ApplyExternalForce(Vector3 force); }
