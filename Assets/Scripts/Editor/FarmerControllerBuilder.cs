using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Farm3D.Editor
{
    /// <summary>
    /// Builds the farmer AnimatorController from the imported FBX clips.
    /// Idle / Walk / Run are driven by the "Speed" parameter.
    /// </summary>
    public static class FarmerControllerBuilder
    {
        private const string FarmerPath = "Assets/Resources/Models/Farmer.fbx";
        private const string ControllerPath = "Assets/Resources/Models/FarmerController.controller";

        public static void Ensure()
        {
            EnsureClipLooping();
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null && MotionsLoop(existing))
            {
                return;
            }

            Build();
        }

        private static void EnsureClipLooping()
        {
            var importer = AssetImporter.GetAtPath(FarmerPath) as ModelImporter;
            if (importer == null)
            {
                return;
            }

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            bool changed = false;
            for (int i = 0; i < clips.Length; i++)
            {
                string clipName = clips[i].name ?? string.Empty;
                if ((clipName.EndsWith("Idle")
                     || clipName.EndsWith("Walk")
                     || clipName.EndsWith("Run"))
                    && (!clips[i].loopTime || !clips[i].loopPose))
                {
                    clips[i].loopTime = true;
                    clips[i].loopPose = true;
                    changed = true;
                }
            }

            if (!changed)
            {
                return;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            Debug.Log("Farm3D: farmer clips set to loop in the model importer.");
        }

        private static bool MotionsLoop(AnimatorController controller)
        {
            if (controller.layers.Length == 0)
            {
                return false;
            }

            AnimatorState[] states = controller.layers[0].stateMachine.states
                .Select(child => child.state)
                .ToArray();

            if (states.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < states.Length; i++)
            {
                if (!(states[i].motion is AnimationClip clip) || !clip.isLooping)
                {
                    return false;
                }
            }

            return true;
        }

        public static void Build()
        {
            AssetDatabase.ImportAsset(FarmerPath, ImportAssetOptions.ForceUpdate);

            AnimationClip idle = FindClip("Idle");
            AnimationClip walk = FindClip("Walk");
            AnimationClip run = FindClip("Run");

            if (idle == null || walk == null || run == null)
            {
                Debug.LogWarning("Farm3D: farmer clips are missing; animator controller was not built.");
                return;
            }

            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState idleState = stateMachine.AddState("Idle");
            AnimatorState walkState = stateMachine.AddState("Walk");
            AnimatorState runState = stateMachine.AddState("Run");

            idleState.motion = idle;
            walkState.motion = walk;
            runState.motion = run;
            SetLooping(idle, true);
            SetLooping(walk, true);
            SetLooping(run, true);
            stateMachine.defaultState = idleState;

            AddTransition(idleState, walkState, AnimatorConditionMode.Greater, 0.15f);
            AddTransition(walkState, idleState, AnimatorConditionMode.Less, 0.15f);
            AddTransition(walkState, runState, AnimatorConditionMode.Greater, 6.2f);
            AddTransition(runState, walkState, AnimatorConditionMode.Less, 6.2f);

            AssetDatabase.SaveAssets();
            Debug.Log("Farm3D: FarmerController built.");
        }

        private static void AddTransition(
            AnimatorState from,
            AnimatorState to,
            AnimatorConditionMode mode,
            float threshold)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.exitTime = 0f;
            transition.duration = 0.15f;
            transition.AddCondition(mode, threshold, "Speed");
        }

        // Unity 6000 exposes the clip loop flag through Motion as read-only;
        // set the backing field of the AnimationClip auto-property instead.
        private static void SetLooping(AnimationClip clip, bool looping)
        {
            var property = typeof(AnimationClip).GetProperty(
                "isLooping",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var setter = property != null ? property.GetSetMethod(true) : null;
            if (setter != null)
            {
                setter.Invoke(clip, new object[] { looping });
                return;
            }

            var field = typeof(AnimationClip).GetField(
                "<isLooping>k__BackingField",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(clip, looping);
        }

        private static AnimationClip FindClip(string suffix)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(FarmerPath);
            foreach (Object asset in assets)
            {
                if (asset is AnimationClip clip
                    && !clip.name.StartsWith("__preview__")
                    && clip.name.EndsWith("|" + suffix))
                {
                    return clip;
                }
            }

            return null;
        }
    }
}
