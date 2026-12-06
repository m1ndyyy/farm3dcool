using Farm3D.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Farm3D.UI
{
    /// <summary>
    /// Owns the single Canvas and EventSystem of the game.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        public HUD Hud { get; private set; }
        public GamePanels Panels { get; private set; }
        public MainMenu Menu { get; private set; }

        /// <summary>True while a full-screen panel or the main menu blocks gameplay input.</summary>
        public static bool IsModalOpen
        {
            get
            {
                GameContext context = Game.Context;
                return context != null
                       && context.UI != null
                       && ((context.UI.Panels != null && context.UI.Panels.IsOpen)
                           || (context.UI.Menu != null && context.UI.Menu.IsOpen));
            }
        }

        public static UIManager Create(Transform parent)
        {
            var go = new GameObject(
                "UI",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(UIManager));
            go.transform.SetParent(parent, false);

            var ui = go.GetComponent<UIManager>();
            ui.Build();
            return ui;
        }

        private void Build()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (EventSystem.current == null)
            {
                var eventGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                eventGo.transform.SetParent(transform, false);
            }

            Hud = HUD.Create(transform);
            Panels = GamePanels.Create(transform);
            Menu = MainMenu.Create(transform);
            SetLayerRecursive(gameObject, 5);
        }

        private static void SetLayerRecursive(GameObject target, int layer)
        {
            if (target == null)
            {
                return;
            }

            target.layer = layer;
            for (int i = 0; i < target.transform.childCount; i++)
            {
                SetLayerRecursive(target.transform.GetChild(i).gameObject, layer);
            }
        }
    }
}
