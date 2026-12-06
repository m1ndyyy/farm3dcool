using Farm3D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm3D.UI
{
    /// <summary>
    /// Startup main menu. It pauses the clock, offers a fresh game, the
    /// autosave, the manual save slots and the help page. The menu is built in
    /// code so the Main scene stays empty.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private GameObject _overlay;
        private Button _continue;
        private TextMeshProUGUI _continueLabel;
        private TextMeshProUGUI _status;
        private float _savedTimeScale = 1f;
        private bool _paused;

        public bool IsOpen => _overlay != null && _overlay.activeSelf;

        public static MainMenu Create(Transform parent)
        {
            var go = new GameObject(
                "Main Menu",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(GraphicRaycaster),
                typeof(MainMenu));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 300;

            var menu = go.GetComponent<MainMenu>();
            menu.Build();
            return menu;
        }

        private void Build()
        {
            var root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image overlay = UITheme.CreateImage(
                transform,
                "Overlay",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                UITheme.Overlay,
                false,
                false);
            _overlay = overlay.gameObject;
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;

            RectTransform window = CreatePanel(
                _overlay.transform,
                "Window",
                new Vector2(760f, 660f),
                UITheme.Paper);

            CreatePanel(
                window,
                "Accent",
                new Vector2(0f, 4f),
                UITheme.Orange,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero);

            TextMeshProUGUI title = CreateText(
                window,
                "Title",
                "FARM3D",
                58f,
                UITheme.Cream,
                TextAlignmentOptions.Center,
                new Vector2(0f, -48f),
                new Vector2(720f, 72f));
            title.characterSpacing = 6f;

            CreateText(
                window,
                "Subtitle",
                "НИЗКОПОЛИГОНАЛЬНАЯ ФЕРМА · STAGE 5",
                16f,
                UITheme.OrangeLight,
                TextAlignmentOptions.Center,
                new Vector2(0f, -118f),
                new Vector2(720f, 24f));

            CreateText(
                window,
                "Hint",
                "Тёмный интерфейс · масса и инерция · погода и сезоны",
                13f,
                UITheme.InkSoft,
                TextAlignmentOptions.Center,
                new Vector2(0f, -146f),
                new Vector2(720f, 22f));

            _continue = CreateButton(
                window,
                "Continue",
                "Продолжить",
                new Vector2(180f, -196f),
                new Vector2(400f, 56f),
                ContinueGame);
            _continueLabel = _continue.GetComponentInChildren<TextMeshProUGUI>();

            CreateButton(
                window,
                "New Game",
                "Новая игра",
                new Vector2(180f, -264f),
                new Vector2(400f, 56f),
                NewGame);

            CreateButton(
                window,
                "Load",
                "Загрузить игру",
                new Vector2(180f, -332f),
                new Vector2(400f, 56f),
                OpenLoad);

            CreateButton(
                window,
                "Help",
                "Управление",
                new Vector2(180f, -400f),
                new Vector2(400f, 56f),
                OpenHelp);

            _status = CreateText(
                window,
                "Status",
                string.Empty,
                13f,
                UITheme.InkSoft,
                TextAlignmentOptions.Center,
                new Vector2(40f, -484f),
                new Vector2(680f, 40f),
                true);

            CreateText(
                window,
                "Footer",
                "Сохранения: F5 / F9   ·   Панели: B J K M F1 F3   ·   Выход из игры — Alt+F4",
                12f,
                UITheme.InkSoft,
                TextAlignmentOptions.Center,
                new Vector2(40f, -596f),
                new Vector2(680f, 22f));

            _overlay.SetActive(false);
        }

        public void Show()
        {
            if (_overlay == null)
            {
                return;
            }

            GameContext context = Game.Context;
            if (!_paused && context != null && context.Clock != null)
            {
                _savedTimeScale = context.Clock.TimeScale;
                _paused = true;
            }

            if (context != null && context.Clock != null)
            {
                context.Clock.TimeScale = 0f;
            }

            if (context != null && context.UI != null && context.UI.Hud != null)
            {
                context.UI.Hud.gameObject.SetActive(false);
            }

            transform.SetAsLastSibling();
            RefreshState();
            _overlay.SetActive(true);
        }

        public void Hide()
        {
            if (_overlay == null || !_overlay.activeSelf)
            {
                return;
            }

            _overlay.SetActive(false);

            GameContext context = Game.Context;
            if (context != null && context.UI != null && context.UI.Hud != null)
            {
                context.UI.Hud.gameObject.SetActive(true);
                context.UI.Hud.RefreshNow();
            }

            if (_paused)
            {
                if (context != null && context.Clock != null)
                {
                    context.Clock.TimeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
                }

                _paused = false;
            }
        }

        private void RefreshState()
        {
            SaveSlotInfo auto = SaveSystem.GetInfo(SaveSystem.AutoSlot);
            if (_continue != null)
            {
                _continue.interactable = auto.Exists;
            }

            if (_continueLabel != null)
            {
                _continueLabel.text = auto.Exists ? "Продолжить" : "Новая игра";
            }

            if (_status != null)
            {
                _status.text = auto.Exists
                    ? "Автосохранение: " + auto.Summary + "\n" + auto.SavedAt
                    : "Автосохранения пока нет. Начните новую игру.";
            }
        }

        private void ContinueGame()
        {
            GameContext context = Game.Context;
            if (context != null
                && context.SaveManager != null
                && SaveSystem.GetInfo(SaveSystem.AutoSlot).Exists)
            {
                context.SaveManager.Load(SaveSystem.AutoSlot);
            }

            Hide();
        }

        private void NewGame()
        {
            Hide();
        }

        private void OpenLoad()
        {
            Hide();
            Game.Context?.UI?.Panels?.OpenSaves();
        }

        private void OpenHelp()
        {
            Hide();
            Game.Context?.UI?.Panels?.OpenHelp();
        }

        private static RectTransform CreatePanel(
            Transform parent,
            string name,
            Vector2 size,
            Color color)
        {
            Image image = UITheme.CreateImage(
                parent,
                name,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                size,
                color,
                true,
                true);
            return image.rectTransform;
        }

        private static RectTransform CreatePanel(
            Transform parent,
            string name,
            Vector2 position,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 size)
        {
            Image image = UITheme.CreateImage(
                parent,
                name,
                anchorMin,
                anchorMax,
                pivot,
                position,
                size,
                color,
                true,
                false);
            return image.rectTransform;
        }

        private static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string text,
            float size,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 position,
            Vector2 sizeDelta,
            bool wrap = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            return UITheme.ConfigureText(tmp, size, color, alignment, wrap);
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 position,
            Vector2 size,
            System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            UITheme.StyleButton(image, true);
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            TextMeshProUGUI text = CreateStretchText(
                rect,
                "Label",
                label,
                18f,
                UITheme.Cream,
                TextAlignmentOptions.Center);
            text.raycastTarget = false;
            return button;
        }

        private static TextMeshProUGUI CreateStretchText(
            Transform parent,
            string name,
            string text,
            float size,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10f, 4f);
            rect.offsetMax = new Vector2(-10f, -4f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            return UITheme.ConfigureText(tmp, size, color, alignment);
        }
    }
}
