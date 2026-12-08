using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Makes a world-space label face the main camera while staying upright.
    /// </summary>
    public sealed class Billboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            Vector3 euler = camera.transform.eulerAngles;
            transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
        }
    }
}
