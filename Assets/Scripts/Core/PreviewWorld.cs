using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Keeps the Main scene visually populated while the editor is open. The
    /// preview is the normal code-built world, marked DontSave; pressing Play
    /// removes it and Bootstrap builds the live session from scratch.
    /// </summary>
    [ExecuteAlways]
    public sealed class PreviewWorld : MonoBehaviour
    {
#if UNITY_EDITOR
        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                Game.DestroyEditorPreview();
                return;
            }

            if (!Application.isBatchMode && !UnityEditor.BuildPipeline.isBuildingPlayer
                && !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Game.BuildEditorPreview();
            }
        }

        private void OnDisable()
        {
            if (!Application.isPlaying)
            {
                Game.DestroyEditorPreview();
            }
        }
#endif
    }
}
