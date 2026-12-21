using UnityEngine;
using UnityEngine.AI;

namespace DeadEarth.World
{
    /// <summary>Activates the pre-baked Red Bay world NavMesh without runtime baking.</summary>
    [DisallowMultipleComponent]
    public sealed class RedBayNavMeshBootstrap : MonoBehaviour
    {
        [SerializeField] NavMeshData navMeshData;
        NavMeshDataInstance instance;

        void OnEnable()
        {
            if (!navMeshData)
            {
                Debug.LogError("Red Bay world NavMesh asset is not assigned.", this);
                return;
            }
            if (!instance.valid) instance = NavMesh.AddNavMeshData(navMeshData);
        }

        void OnDisable()
        {
            if (instance.valid) instance.Remove();
        }
    }
}
