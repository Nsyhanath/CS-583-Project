using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>
    /// A window that opens over the game: Settings, the pause menu, High Scores, How to Play.
    /// It draws itself, so there is nothing to place in a scene.
    ///
    /// To make a new one:
    ///   MenuPanel.Open("HIGH SCORES", new Vector2(900, 700), panel =>
    ///   {
    ///       var column = panel.Column();
    ///       panel.Label(column, "Nobody has bowled yet.");
    ///       panel.Button(column, "CLOSE", panel.Close);
    ///   });
    ///
    /// To have a title screen button open it, register it under the button's name:
    ///   MenuPanel.Register("HIGH SCORES", OpenHighScores);
    ///
    /// Esc closes the window on top. While any window is open, MenuPanel.Busy is true and the game
    /// ignores its own keys.
    /// </summary>
    public sealed class MenuPanel : MonoBehaviour
    {
        const float RowHeight = 58f;

        internal static readonly Color WindowColor = new Color32(26, 18, 56, 250);
        internal static readonly Color BorderColor = new Color32(255, 200, 70, 255);
        static readonly Color RowColor = new Color32(255, 255, 255, 18);
        static readonly Color SelectedColor = new Color32(210, 62, 130, 255);
        public static readonly Color Ink = new Color32(255, 246, 230, 255);
        public static readonly Color Muted = new Color32(176, 168, 214, 255);
        public static readonly Color Gold = new Color32(255, 200, 70, 255);

        static readonly List<MenuPanel> open = new();
        static readonly Dictionary<string, Action> registry = new();
        static int lastChangeFrame = -1;
        static Sprite rounded;

        /// <summary>True while a window is open, and for the frame one opens or closes on.</summary>
        public static bool Busy => open.Count > 0 || Time.frameCount == lastChangeFrame;

        /// <summary>Makes a title screen or pause menu button open a window. Name = the button's label.</summary>
        public static void Register(string buttonName, Action opener) => registry[buttonName] = opener;

        public static bool IsRegistered(string buttonName) => registry.ContainsKey(buttonName);

        /// <summary>Opens the window registered under this name. False if there isn't one.</summary>
        public static bool TryOpen(string buttonName)
        {
            if (!registry.TryGetValue(buttonName, out var opener)) return false;
            opener();
            return true;
        }

        RectTransform body;
        GameObject selectedBefore;
        Action onClose;

        // ---------- Opening and closing ----------

        public static MenuPanel Open(string title, Vector2 size, Action<MenuPanel> build, Action onClose = null)
        {
            var go = new GameObject("Menu: " + title, typeof(RectTransform));
            var panel = go.AddComponent<MenuPanel>();
            panel.onClose = onClose;
            panel.selectedBefore = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            panel.Draw(title, size);
            open.Add(panel);
            lastChangeFrame = Time.frameCount;
            build(panel);
            panel.LinkRows();
            return panel;
        }

        public void Close()
        {
            if (!open.Remove(this)) return;
            lastChangeFrame = Time.frameCount;
            AudioManager.Play(Sfx.UiSelect);
            if (EventSystem.current != null && selectedBefore != null) EventSystem.current.SetSelectedGameObject(selectedBefore);
            onClose?.Invoke();
            Destroy(gameObject);
        }

        void OnDestroy() => open.Remove(this); // scene changed while it was open

        void Update()
        {
            if (open.Count == 0 || open[open.Count - 1] != this || Time.frameCount == lastChangeFrame) return;

            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame))
            {
                Close();
                return;
            }

            // Clicking empty space clears the highlight. Put it back so the keyboard keeps working.
            var events = EventSystem.current;
            if (events != null && (events.currentSelectedGameObject == null || !events.currentSelectedGameObject.transform.IsChildOf(transform)))
                SelectFirst();
        }

        // ---------- Drawing the window ----------

        void Draw(string title, Vector2 size)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200 + open.Count;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // The alley has no buttons of its own, so it has nothing that hands key presses to the UI.
            if (EventSystem.current == null)
            {
                var events = new GameObject("Menu Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            // Dims the game and soaks up clicks meant for what is behind.
            var dim = Box("Dim", transform, new Color(0f, 0f, 0f, 0.62f));
            Stretch(dim.rectTransform, 0f);

            var border = Box("Window", transform, BorderColor, true);
            border.rectTransform.sizeDelta = size;
            var window = Box("Inside", border.transform, WindowColor, true);
            Stretch(window.rectTransform, 4f);

            var heading = Text("Title", window.transform, title, 54f, Gold, TextAlignmentOptions.Center);
            Anchor(heading.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -62f), new Vector2(0f, 80f));
            var line = Box("Title Line", window.transform, SelectedColor);
            Anchor(line.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -112f), new Vector2(-96f, 4f));

            // A narrow window only has room for the short version.
            string keys = size.x < 900f ? "ENTER  SELECT   ·   ESC  BACK" : "ARROW KEYS  CHOOSE AND CHANGE   ·   ENTER  SELECT   ·   ESC  BACK";
            var hint = Text("Hint", window.transform, keys, 22f, Muted, TextAlignmentOptions.Center);
            Anchor(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 38f), new Vector2(0f, 36f));

            body = (RectTransform)new GameObject("Body", typeof(RectTransform)).transform;
            body.SetParent(window.transform, false);
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(48f, 72f);
            body.offsetMax = new Vector2(-48f, -134f);
            var columns = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            columns.spacing = 48f;
            columns.childForceExpandWidth = true;
            columns.childForceExpandHeight = true;
        }

        // ---------- Things to put in a window ----------

        /// <summary>A stack of rows. Call it again for a second column beside the first.</summary>
        public RectTransform Column()
        {
            var column = (RectTransform)new GameObject("Column", typeof(RectTransform)).transform;
            column.SetParent(body, false);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childForceExpandHeight = false;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            return column;
        }

        /// <summary>A small heading above a group of rows.</summary>
        public TextMeshProUGUI Header(RectTransform column, string text)
        {
            var header = Text("Header", column, text, 26f, Gold, TextAlignmentOptions.BottomLeft);
            header.characterSpacing = 6f;
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            return header;
        }

        /// <summary>A line of plain text. Rich text tags work.</summary>
        public TextMeshProUGUI Label(RectTransform column, string text, float size = 26f, float height = 38f)
        {
            var label = Text("Label", column, text, size, Ink, TextAlignmentOptions.Left);
            label.fontStyle = FontStyles.Normal;
            label.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return label;
        }

        /// <summary>A row that does something when chosen.</summary>
        public Button Button(RectTransform column, string label, Action onClick)
        {
            var row = Row(column, label, out var caption);
            caption.alignment = TextAlignmentOptions.Center;
            caption.rectTransform.offsetMax = new Vector2(-24f, 0f);
            var button = row.gameObject.AddComponent<Button>();
            Style(button, row);
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.UiSelect);
                onClick();
            });
            return button;
        }

        /// <summary>A volume-style bar from 0 to 1, in steps of a tenth. Left and right change it.</summary>
        public Slider Slider(RectTransform column, string label, float value, Action<float> onChange)
        {
            var row = Row(column, label, out _);
            var track = Box("Track", row.transform, new Color32(255, 255, 255, 40), true);
            Anchor(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-55f, 0f), new Vector2(-150f, 16f));
            var fill = Box("Fill", track.transform, Gold, true);
            Stretch(fill.rectTransform, 0f);
            var amount = Text("Amount", row.transform, "", 28f, Ink, TextAlignmentOptions.Right);
            Anchor(amount.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-74f, 0f), new Vector2(100f, 0f));

            var slider = row.gameObject.AddComponent<Slider>();
            Style(slider, row);
            slider.fillRect = fill.rectTransform;
            slider.minValue = 0f;
            slider.maxValue = 10f;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(Mathf.Round(value * 10f));
            amount.text = slider.value * 10f + "%";
            slider.onValueChanged.AddListener(steps =>
            {
                amount.text = steps * 10f + "%";
                onChange(steps / 10f);
                AudioManager.Play(Sfx.UiMove);
            });
            return slider;
        }

        /// <summary>A row that steps through a list of options. Left, right, Enter or a click change it.</summary>
        public MenuChoice Choice(RectTransform column, string label, string[] options, int selected, Action<int> onChange)
        {
            var row = Row(column, label, out _);
            var value = Text("Value", row.transform, "", 28f, Ink, TextAlignmentOptions.Right);
            Stretch(value.rectTransform, 0f);
            value.rectTransform.offsetMax = new Vector2(-24f, 0f);

            var choice = row.gameObject.AddComponent<MenuChoice>();
            Style(choice, row);
            choice.Setup(value, options, selected, onChange);
            return choice;
        }

        /// <summary>A row the player types a short name into. Letters and numbers only, shown in capitals.</summary>
        public MenuNameEntry NameEntry(RectTransform column, string label, string value, int maxLength, Action<string> onChange)
        {
            var row = Row(column, label, out _);
            var text = Text("Value", row.transform, "", 34f, Gold, TextAlignmentOptions.Right);
            Stretch(text.rectTransform, 0f);
            text.rectTransform.offsetMax = new Vector2(-24f, 0f);
            text.characterSpacing = 18f;

            var entry = row.gameObject.AddComponent<MenuNameEntry>();
            Style(entry, row);
            entry.Setup(text, value, maxLength, onChange);
            return entry;
        }

        Image Row(RectTransform column, string label, out TextMeshProUGUI caption)
        {
            var row = Box(label, column, Color.white, true);
            row.raycastTarget = true;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;
            row.gameObject.AddComponent<MenuRow>();
            caption = Text("Label", row.transform, label, 28f, Ink, TextAlignmentOptions.Left);
            Stretch(caption.rectTransform, 0f);
            caption.rectTransform.offsetMin = new Vector2(24f, 0f);
            return row;
        }

        static void Style(Selectable control, Image row)
        {
            control.targetGraphic = row;
            control.transition = Selectable.Transition.ColorTint;
            var colors = control.colors;
            colors.normalColor = RowColor;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = SelectedColor;
            colors.fadeDuration = 0.06f;
            control.colors = colors;
        }

        /// <summary>Up and down move between this window's rows only, never to buttons behind it.</summary>
        void LinkRows()
        {
            var rows = GetComponentsInChildren<Selectable>();
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = rows[(i + rows.Length - 1) % rows.Length],
                    selectOnDown = rows[(i + 1) % rows.Length],
                };
            }
            SelectFirst();
        }

        void SelectFirst()
        {
            var first = GetComponentInChildren<Selectable>();
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        // ---------- Small helpers ----------

        internal static Image Box(string name, Transform parent, Color color, bool round = false)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = !round;
            if (round)
            {
                image.sprite = Rounded();
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        internal static TextMeshProUGUI Text(string name, Transform parent, string value, float size, Color color, TextAlignmentOptions alignment)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        internal static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }

        internal static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>A white square with round corners that stretches without squashing them.</summary>
        static Sprite Rounded()
        {
            if (rounded != null) return rounded;
            const int size = 48, radius = 14;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Menu Rounded" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float edge = radius - Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(edge + 0.5f)));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            rounded = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * (radius + 2));
            return rounded;
        }
    }
}
