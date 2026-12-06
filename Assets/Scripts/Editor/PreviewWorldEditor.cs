using Farm3D.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Farm3D.Editor
{
    /// <summary>
    /// Restores the populated Main scene view when play mode ends, including
    /// projects configured without a scene reload on exit.
    /// </summary>
    [InitializeOnLoad]
    public static class PreviewWorldEditor
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";

        static PreviewWorldEditor()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || EditorApplication.isCompiling)
                {
                    return;
                }

                if (EditorSceneManager.GetActiveScene().path != MainScenePath)
                {
                    return;
                }

                Game.BuildEditorPreview();
            };
        }
    }
}
