using UnityEngine;
using TagGame.Core;

namespace TagGame.World
{
    /// <summary>
    /// Renders a full-screen gradient background using a mesh with vertex colors.
    /// Positioned behind all other objects via a low sorting order.
    /// </summary>
    public class BackgroundRenderer : MonoBehaviour
    {
        private const int SortingOrder = -100;
        private const string SortingLayerName = "Default";

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;

        /// <summary>
        /// Initialize the background gradient for the given map theme and dimensions.
        /// Call once when a new map is loaded.
        /// </summary>
        public void Initialize(MapTheme theme, float worldWidth, float worldHeight)
        {
            CreateMeshComponents();
            BuildGradientMesh(theme, worldWidth, worldHeight);
        }

        /// <summary>
        /// Update the background colors without rebuilding geometry (e.g. for theme transitions).
        /// </summary>
        public void UpdateColors(MapTheme theme)
        {
            if (_meshFilter == null || _meshFilter.mesh == null) return;

            var mesh = _meshFilter.mesh;
            mesh.colors = new Color[]
            {
                theme.skyBottom, // bottom-left
                theme.skyBottom, // bottom-right
                theme.skyTop,    // top-left
                theme.skyTop     // top-right
            };
        }

        private void CreateMeshComponents()
        {
            _meshFilter = gameObject.GetComponent<MeshFilter>();
            if (_meshFilter == null) _meshFilter = gameObject.AddComponent<MeshFilter>();

            _meshRenderer = gameObject.GetComponent<MeshRenderer>();
            if (_meshRenderer == null) _meshRenderer = gameObject.AddComponent<MeshRenderer>();

            // Use a simple vertex-color shader
            var material = new Material(Shader.Find("Sprites/Default"));
            material.renderQueue = 1000;
            _meshRenderer.material = material;
            _meshRenderer.sortingOrder = SortingOrder;
            _meshRenderer.sortingLayerName = SortingLayerName;
        }

        private void BuildGradientMesh(MapTheme theme, float worldWidth, float worldHeight)
        {
            var mesh = new Mesh();
            mesh.name = "BackgroundGradient";

            // Slight padding so the background extends beyond the visible world
            float pad = 500f;
            float left = -pad;
            float right = worldWidth + pad;
            // Game Y goes down, Unity Y goes up: top of world = 0+pad, bottom = -height-pad
            float top = pad;
            float bottom = -worldHeight - pad;

            mesh.vertices = new Vector3[]
            {
                new Vector3(left, bottom, 0f),  // 0: bottom-left
                new Vector3(right, bottom, 0f), // 1: bottom-right
                new Vector3(left, top, 0f),     // 2: top-left
                new Vector3(right, top, 0f)     // 3: top-right
            };

            mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };

            mesh.colors = new Color[]
            {
                theme.skyBottom, // bottom-left
                theme.skyBottom, // bottom-right
                theme.skyTop,    // top-left
                theme.skyTop     // top-right
            };

            mesh.uv = new Vector2[]
            {
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(0, 1),
                new Vector2(1, 1)
            };

            mesh.RecalculateNormals();
            _meshFilter.mesh = mesh;
        }

        private void OnDestroy()
        {
            if (_meshFilter != null && _meshFilter.mesh != null)
            {
                Destroy(_meshFilter.mesh);
            }
            if (_meshRenderer != null && _meshRenderer.material != null)
            {
                Destroy(_meshRenderer.material);
            }
        }
    }
}
