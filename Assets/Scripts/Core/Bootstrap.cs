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
        private static Bootstrap owner;

        private void Awake()
        {
            if (owner != null && owner != this) return;
            owner = this;
            Game.DestroyEditorPreview();
            // A previously saved generated hierarchy has no live GameContext.
            // Disable it before building the session so even the first physics query is clean.
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (Game.Context?.Root == root.transform) continue;
                if (root.name != Game.EditorPreviewRootName &&
                    !(root.name == "GameRoot" && root.transform.Find("World/Sun") != null) &&
                    !(root.name == "World" && root.transform.Find("Sun") != null && root.transform.Find("Water") != null))
                    continue;
                root.SetActive(false);
                Destroy(root);
            }
            Game.Create();
        }

        private void OnDestroy()
        {
            if (owner != this) return;
            owner = null;
            Game.Shutdown();
        }
    }
}
