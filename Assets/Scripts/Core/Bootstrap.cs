using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Entry point of the game. The Main scene stores Bootstrap and the
    /// edit-time PreviewWorld helper; the live session is still built from
    /// code so the scene stays compact and stable.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Game.DestroyEditorPreview();
            Game.ConfigureRuntime();
            Game.Create();
        }

        private void OnDestroy()
        {
            Game.Shutdown();
        }
    }
}
