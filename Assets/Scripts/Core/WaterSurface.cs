using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Slowly drifts the water texture so the sea around the island looks
    /// alive without any particles or shaders. Cheap and safe in batchmode:
    /// without frames the water simply stays at its initial phase.
    /// </summary>
    public sealed class WaterSurface : MonoBehaviour
    {
        private const float DriftU = 0.012f;
        private const float DriftV = 0.008f;

        private Material _material;
        private Vector2 _baseScale;
        private Vector2 _offset;

        private void Start()
        {
            var renderer = GetComponent<Renderer>();
            if (renderer == null || renderer.material == null)
            {
                enabled = false;
                return;
            }

            _material = renderer.material;
            _baseScale = _material.mainTextureScale;
            _offset = _material.mainTextureOffset;
        }

        private void Update()
        {
            if (_material == null)
            {
                return;
            }

            _offset.x += DriftU * Time.deltaTime;
            _offset.y += DriftV * Time.deltaTime;

            if (_offset.x > 1f)
            {
                _offset.x -= 1f;
            }

            if (_offset.y > 1f)
            {
                _offset.y -= 1f;
            }

            _material.mainTextureOffset = _offset;
            _material.mainTextureScale = _baseScale;
        }
    }
}
