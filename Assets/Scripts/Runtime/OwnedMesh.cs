using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Destroys a Mesh made in code together with the GameObject that draws
    /// it, since Unity never destroys a Mesh on its own; added by
    /// <see cref="SpriteLibrary.MakeMesh"/>.
    /// </summary>
    public sealed class OwnedMesh : MonoBehaviour
    {
        /// <summary>The Mesh to destroy with this object.</summary>
        public Mesh Mesh { get; set; }

        private void OnDestroy()
        {
            if (Mesh != null)
            {
                Destroy(Mesh);
            }
        }
    }
}
