using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Drives the plain GameClock class from Unity's Update loop.
    /// </summary>
    public sealed class GameClockRunner : MonoBehaviour
    {
        private GameClock _clock;

        public void Initialize(GameClock clock)
        {
            _clock = clock;
        }

        private void Update()
        {
            if (_clock != null)
            {
                _clock.Tick(Time.deltaTime);
            }
        }
    }
}
