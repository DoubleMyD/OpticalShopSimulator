using System.Collections.Generic;
using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Standalone host component that manages the lifecycle of all IPlayerAddon components
    /// attached to this GameObject. Place this alongside your player controller.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)] // Ensures addons initialize before general gameplay logic
    public class PlayerAddonHost : MonoBehaviour
    {
        private readonly List<IPlayerAddon> m_Addons = new();

        private void Awake()
        {
            GetComponents(m_Addons);

            foreach (var addon in m_Addons)
            {
                addon.Initialize(gameObject);
            }
        }

        private void Start()
        {
            foreach (var addon in m_Addons)
            {
                addon.OnPlayerSpawn();
            }
        }

        private void OnDestroy()
        {
            foreach (var addon in m_Addons)
            {
                addon.OnPlayerDespawn();
            }
        }
    }
}