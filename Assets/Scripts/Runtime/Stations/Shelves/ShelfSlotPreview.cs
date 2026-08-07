using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.UI.BoxInterface;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Shelves
{
    [RequireComponent(typeof(MeshRenderer))]
    public class ShelfSlotPreview : MonoBehaviour
    {
        [SerializeField] private bool hideMeshOnStart = false;
        private MeshRenderer meshRenderer;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
        }

        private void Start()
        {
            if (hideMeshOnStart)
            {
                meshRenderer.enabled = false;
            }
        }

    }
}
