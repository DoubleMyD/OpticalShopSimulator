using UnityEngine;

namespace Blocks.Gameplay.Stations.Shelves
{
    public class ShelfSlotPreview : MonoBehaviour
    {
        [SerializeField] private bool hideMeshOnStart = false;
        [SerializeField] private MeshRenderer meshRenderer;

        [Header("Testing")]
        [Tooltip("If assigned, the ShelfInteractable will spawn this prefab on start to make testing easier.")]
        public GameObject testItemPrefab;

        private void Start()
        {
            if (hideMeshOnStart)
            {
                meshRenderer.enabled = false;
            }
        }

    }
}
