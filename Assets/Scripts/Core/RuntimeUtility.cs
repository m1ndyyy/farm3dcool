using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Small helpers shared by runtime factories and editor smoke tests.
    /// </summary>
    public static class RuntimeUtility
    {
        public static void Destroy(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
