using System.Collections.Generic;
using Farm3D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm3D.UI
{
    /// <summary>
    /// Title screen shown on launch: a generated farm sunset behind a logo
    /// block and a column of menu buttons. The scene stays empty, every
    /// element is built in code.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private const float CardWidth = 430f;
        private const float ButtonWidth = 374f;
        private const float ButtonHeight = 58f;
        private const float ButtonStep = 64f;

        private GameObject _overlay;
        private CanvasGroup _group;
        private Image _backdrop;
        private static Sprite _photoBackdrop;

        private Button _continue;
        private TextMeshProUGUI _continueLabel;
        private Button _newGame;
        private TextMeshProUGUI _status;
        private TextMeshProUGUI _statusCaption;
        private TextMeshProUGUI _version;

        private readonly List<Button> _buttons = new List<Button>(5);
        private float _savedTimeScale = 1f;
        private bool _paused;
        private float _fade = 1f;
        private bool _fading;
        private bool _interfaceHidden;

        public bool IsOpen => _overlay != null && _overlay.activeSelf;
        public bool InterfaceHidden => _interfaceHidden;
        public float CanvasAlpha => _group != null ? _group.alpha : 1f;

        /// <summary>True when the generated artwork is attached.</summary>
        public bool BackdropReady => _backdrop != null && _backdrop.sprite != null;

        /// <summary>Number of clickable menu entries, for the smoke test.</summary>
        public int ButtonCount => _buttons.Count;

        public static MainMenu Create(Transform parent)
        {
            var go = new GameObject(
                "Main Menu",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(GraphicRaycaster),
                typeof(CanvasGroup),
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

            _group = GetComponent<CanvasGroup>();

            Image overlay = UITheme.CreateImage(
                transform,
                "Backdrop",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.05f, 0.07f, 0.06f, 1f),
                false,
                false);
            overlay.raycastTarget = true;

            _backdrop = UITheme.CreateImage(
                overlay.transform,
                "Photo",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                Color.white,
                false,
                false);
            Sprite photo = LoadPhotoBackdrop();
            _backdrop.sprite = photo != null ? photo : MenuBackdrop.Get();
            _backdrop.preserveAspect = false;
            _backdrop.raycastTarget = false;
            _backdrop.rectTransform.offsetMin = Vector2.zero;
            _backdrop.rectTransform.offsetMax = Vector2.zero;
            if (photo != null)
            {
                // Cover the whole screen without stretching the screenshot:
                // EnvelopeParent crops the excess instead of squashing pixels.
                var fitter = _backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = photo.rect.width / photo.rect.height;
            }

            _overlay = overlay.gameObject;

            BuildBrand();
            BuildCard();

            _overlay.SetActive(false);
        }

        /// <summary>
        /// Uses the player-provided farm screenshot as the title backdrop.
        /// Falls back to the procedural sunset when the PNG is not imported.
        /// </summary>
        private static Sprite LoadPhotoBackdrop()
        {
            if (_photoBackdrop != null)
            {
                return _photoBackdrop;
            }

            Texture2D texture = Resources.Load<Texture2D>("UI/main_menu_photo");
            if (texture == null)
            {
                return null;
            }

            _photoBackdrop = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            _photoBackdrop.name = "Main Menu Photo";
            return _photoBackdrop;
        }

        private void BuildBrand()
        {
            var brand = new GameObject("Brand", typeof(RectTransform));
            var rect = brand.GetComponent<RectTransform>();
            rect.SetParent(_overlay.transform, false);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(96f, 62f);
            rect.sizeDelta = new Vector2(760f, 330f);

            TextMeshProUGUI shadow = CreateText(
                brand.transform,
                "Title Shadow",
                "FARM3D",
                104f,
                new Color(0.04f, 0.06f, 0.05f, 0.55f),
                TextAlignmentOptions.TopLeft,
                new Vector2(6f, -10f),
                new Vector2(760f, 118f));
            shadow.characterSpacing = 10f;

            TextMeshProUGUI title = CreateText(
                brand.transform,
                "Title",
                "FARM3D",
                104f,
                UITheme.Cream,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(760f, 118f));
            title.characterSpacing = 10f;

            UITheme.CreateImage(
                brand.transform,
                "Rule",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(2f, -128f),
                new Vector2(150f, 5f),
                UITheme.Orange,
                true,
                false);

            TextMeshProUGUI subtitle = CreateText(
                brand.transform,
                "Subtitle",
                "НИЗКОПОЛИГОНАЛЬНАЯ ФЕРМА",
                19f,
                UITheme.OrangeLight,
                TextAlignmentOptions.TopLeft,
                new Vector2(2f, -150f),
                new Vector2(760f, 26f));
            subtitle.characterSpacing = 5f;

            CreateText(
                brand.transform,
                "Tagline",
                "Поля, техника, погода и сезоны.\nОдин фермер, один грузовик и много гектаров.",
                15f,
                new Color(0.88f, 0.92f, 0.88f, 0.92f),
                TextAlignmentOptions.TopLeft,
                new Vector2(2f, -186f),
                new Vector2(560f, 60f),
                true);

            CreateBadge(
                brand.transform,
                "STAGE 9 · ПОЛИРОВКА",
                new Vector2(2f, -258f));
        }

        private void CreateBadge(Transform parent, string label, Vector2 position)
        {
            Image badge = UITheme.CreateImage(
                parent,
                "Badge",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                position,
                new Vector2(286f, 30f),
                new Color32(16, 24, 19, 190),
                true,
                false);

            UITheme.CreateImage(
                badge.transform,
                "Dot",
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(12f, 0f),
                new Vector2(7f, 7f),
                UITheme.OrangeLight,
                false,
                false);

            CreateStretchText(
                badge.transform,
                "Label",
                label,
                11.5f,
                UITheme.Cream,
                TextAlignmentOptions.Center,
                24f);
        }

        private void BuildCard()
        {
            Image card = UITheme.CreateImage(
                _overlay.transform,
                "Menu Card",
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(-72f, 0f),
                new Vector2(CardWidth, 500f),
                new Color32(20, 27, 22, 236),
                true,
                true);

            UITheme.CreateImage(
                card.transform,
                "Accent",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 3f),
                UITheme.Orange,
                true,
                false);

            TextMeshProUGUI caption = CreateText(
                card.transform,
                "Caption",
                "ГЛАВНОЕ МЕНЮ",
                12.5f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(28f, -22f),
                new Vector2(300f, 18f));
            caption.characterSpacing = 4f;

            float y = -58f;

            _continue = CreateMenuButton(
                card.transform,
                "Continue",
                "Продолжить",
                FarmIcon.Play,
                true,
                new Vector2(28f, y),
                ContinueGame);
            _continueLabel = _continue.GetComponentInChildren<TextMeshProUGUI>();
            y -= ButtonStep;

            _newGame = CreateMenuButton(
                card.transform,
                "New Game",
                "Новая игра",
                FarmIcon.Wheat,
                false,
                new Vector2(28f, y),
                NewGame);
            y -= ButtonStep;

            CreateMenuButton(
                card.transform,
                "Load",
                "Загрузить игру",
                FarmIcon.Save,
                false,
                new Vector2(28f, y),
                OpenLoad);
            y -= ButtonStep;

            CreateMenuButton(
                card.transform,
                "Help",
                "Управление",
                FarmIcon.Help,
                false,
                new Vector2(28f, y),
                OpenHelp);
            y -= ButtonStep;

            CreateMenuButton(
                card.transform,
                "Exit",
                "Выход",
                FarmIcon.Exit,
                false,
                new Vector2(28f, y),
                QuitGame);

            // Clear of the last button, which is 58 px tall.
            y -= 74f;

            UITheme.CreateImage(
                card.transform,
                "Divider",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(28f, y + 20f),
                new Vector2(ButtonWidth, 1.5f),
                new Color(1f, 1f, 1f, 0.09f),
                false,
                false);

            _statusCaption = CreateText(
                card.transform,
                "Status Caption",
                "АВТОСОХРАНЕНИЕ",
                10.5f,
                UITheme.OrangeLight,
                TextAlignmentOptions.TopLeft,
                new Vector2(28f, y + 2f),
                new Vector2(300f, 14f));
            _statusCaption.characterSpacing = 3f;

            _status = CreateText(
                card.transform,
                "Status",
                string.Empty,
                12f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(28f, y - 18f),
                new Vector2(ButtonWidth, 44f),
                true);

            _version = CreateText(
                card.transform,
                "Version",
                "v1.0 · Unity 6000.6",
                10.5f,
                new Color(1f, 1f, 1f, 0.34f),
                TextAlignmentOptions.BottomRight,
                new Vector2(28f, 12f),
                new Vector2(ButtonWidth, 16f));
            _version.rectTransform.anchorMin = new Vector2(0f, 0f);
            _version.rectTransform.anchorMax = new Vector2(0f, 0f);
            _version.rectTransform.pivot = new Vector2(0f, 0f);
            _version.rectTransform.anchoredPosition = new Vector2(28f, 14f);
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

            // Fade-in runs from Update, which never ticks in edit mode or
            // batchmode, so snapshots and editor previews show it at once.
            _fade = Application.isPlaying ? 0f : 1f;
            _fading = Application.isPlaying;
            ApplyFade();
        }

        public void Hide()
        {
            if (_overlay == null || !_overlay.activeSelf)
            {
                return;
            }

            _overlay.SetActive(false);
            _fading = false;
            _fade = 1f;
            ApplyFade();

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

        private void Update()
        {
            if (!_fading || _group == null)
            {
                return;
            }

            _fade = Mathf.MoveTowards(_fade, 1f, Time.unscaledDeltaTime * 4f);
            ApplyFade();

            if (_fade >= 1f)
            {
                _fading = false;
            }
        }

        /// <summary>
        /// F4 visibility for the main menu. Fade-in still advances normally in
        /// the background while hidden, so restoring returns the current fade.
        /// </summary>
        public void SetInterfaceHidden(bool hidden)
        {
            _interfaceHidden = hidden;
            ApplyFade();
        }

        private void ApplyFade()
        {
            if (_group == null)
            {
                return;
            }

            _group.alpha = _interfaceHidden ? 0f : _fade;
            _group.blocksRaycasts = !_interfaceHidden && _fade > 0.4f;
            _group.interactable = !_interfaceHidden && _fade > 0.4f;
        }

        private void RefreshState()
        {
            int newestSlot = SaveSystem.FindNewestSlot();
            SaveSlotInfo newest = newestSlot >= 0 ? SaveSystem.GetInfo(newestSlot) : null;
            bool hasSave = newest != null && newest.Exists;

            if (_continue != null)
            {
                _continue.gameObject.SetActive(hasSave);
            }

            if (_continueLabel != null)
            {
                _continueLabel.text = "Продолжить";
            }

            SetPrimary(_newGame, !hasSave);

            if (_statusCaption != null)
            {
                _statusCaption.text = hasSave
                    ? (newestSlot == SaveSystem.AutoSlot
                        ? "АВТОСОХРАНЕНИЕ"
                        : "СЛОТ " + newestSlot + " · ПОСЛЕДНИЙ")
                    : "НОВАЯ ФЕРМА";
                _statusCaption.color = hasSave ? UITheme.OrangeLight : UITheme.GreenLight;
            }

            if (_status != null)
            {
                _status.text = hasSave
                    ? newest.Summary + "\n" + newest.SavedAt
                    : "Сохранений пока нет. Начните новую игру —\nпрогресс сохраняется автоматически.";
            }
        }

        private static void SetPrimary(Button button, bool primary)
        {
            if (button == null)
            {
                return;
            }

            Image image = button.targetGraphic as Image;
            if (image != null)
            {
                image.color = primary ? UITheme.Green : UITheme.PaperDeep;
            }
        }

        private void ContinueGame()
        {
            GameContext context = Game.Context;
            int newestSlot = SaveSystem.FindNewestSlot();
            if (context != null
                && context.SaveManager != null
                && newestSlot >= 0)
            {
                context.SaveManager.Load(newestSlot);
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

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private Button CreateMenuButton(
            Transform parent,
            string name,
            string label,
            FarmIcon icon,
            bool primary,
            Vector2 position,
            System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);

            var image = go.GetComponent<Image>();
            UITheme.StyleButton(image, primary);
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.14f, 1.14f, 1.14f, 1f);
            colors.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            Image iconImage = UITheme.CreateImage(
                rect,
                "Icon",
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(16f, 0f),
                new Vector2(28f, 28f),
                Color.white,
                false,
                false);
            iconImage.sprite = FarmIcons.Get(icon);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            TextMeshProUGUI text = CreateText(
                rect,
                "Label",
                label,
                17f,
                UITheme.Cream,
                TextAlignmentOptions.Left,
                new Vector2(56f, 0f),
                new Vector2(ButtonWidth - 76f, ButtonHeight));
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(1f, 1f);
            text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            text.rectTransform.offsetMin = new Vector2(56f, 0f);
            text.rectTransform.offsetMax = new Vector2(-18f, 0f);
            text.raycastTarget = false;

            _buttons.Add(button);
            return button;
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

        private static TextMeshProUGUI CreateStretchText(
            Transform parent,
            string name,
            string text,
            float size,
            Color color,
            TextAlignmentOptions alignment,
            float horizontalPadding)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontalPadding, 3f);
            rect.offsetMax = new Vector2(-10f, -3f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            return UITheme.ConfigureText(tmp, size, color, alignment);
        }
    }
}
