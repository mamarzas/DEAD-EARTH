using UnityEngine;

namespace DeadEarth.World
{
    /// <summary>Releases runtime-generated combined geometry when its owning mission scene unloads.</summary>
    [DisallowMultipleComponent]
    public sealed class MissionEnvironmentMeshLifetime : MonoBehaviour
    {
        private Mesh ownedMesh;
        private Mesh ownedCollisionMesh;

        public void Bind(Mesh mesh, Mesh collisionMesh)
        {
            ownedMesh = mesh;
            ownedCollisionMesh = collisionMesh;
        }

        private void OnDestroy()
        {
            if (ownedMesh) Destroy(ownedMesh);
            if (ownedCollisionMesh) Destroy(ownedCollisionMesh);
            ownedMesh = null;
            ownedCollisionMesh = null;
        }
    }
}
