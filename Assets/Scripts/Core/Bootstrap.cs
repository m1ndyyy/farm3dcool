using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Entry point of the game. The Main scene contains only this component.
    /// Everything else is created from code so the scene stays trivial and stable.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Game.ConfigureRuntime();
            Game.Create();
        }

        private void OnDestroy()
        {
            Game.Shutdown();
        }
    }
}
