using UnityEditor;
using UnityEngine;

namespace Farm3D.Editor
{
    /// <summary>
    /// Import settings for the Stage 3 low-poly FBX models.
    /// Models live in Resources so the runtime can load them by name.
    /// </summary>
    public sealed class ModelImportPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/"))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;

            bool animated = assetPath.EndsWith("Farmer.fbx");
            importer.importAnimation = animated;
            if (animated)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
                importer.resampleCurves = true;

                // The farmer must walk/run continuously. Loop flags set in memory
                // by the controller builder are lost on reimport, so they are
                // persisted in the importer clip settings instead.
                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                if (clips.Length > 0)
                {
                    bool changed = false;
                    for (int i = 0; i < clips.Length; i++)
                    {
                        string clipName = clips[i].name ?? string.Empty;
                        if ((clipName.EndsWith("Idle")
                             || clipName.EndsWith("Walk")
                             || clipName.EndsWith("Run"))
                            && !clips[i].loopTime)
                        {
                            clips[i].loopTime = true;
                            clips[i].loopPose = true;
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        importer.clipAnimations = clips;
                    }
                }
            }
        }
    }
}
