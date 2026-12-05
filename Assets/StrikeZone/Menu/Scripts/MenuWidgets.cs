using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>On every row of a MenuPanel: pointing at a row highlights it, and moving the highlight ticks.</summary>
    public class MenuRow : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        float born;

        void Awake() => born = Time.unscaledTime;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            // Not for the row that is highlighted automatically when the window opens.
            if (Time.unscaledTime - born > 0.1f) AudioManager.Play(Sfx.UiMove);
        }
    }

    /// <summary>A MenuPanel row the player types a short name into, arcade style.</summary>
    public class MenuNameEntry : Selectable, ISubmitHandler
    {
        TextMeshProUGUI valueText;
        Action<string> onChange;
        int maxLength;
        bool listening, untouched = true;

        public string Value { get; private set; }

        public void Setup(TextMeshProUGUI text, string value, int length, Action<string> changed)
        {
            valueText = text;
            maxLength = length;
            onChange = changed;
            Value = value;
            Show();
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            Listen(true);
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            base.OnDeselect(eventData);
            Listen(false);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Listen(false);
        }

        void Listen(bool on)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || on == listening) return;
            listening = on;
            if (on) keyboard.onTextInput += Type;
            else keyboard.onTextInput -= Type;
        }

        /// <summary>Adds one character. The first key pressed replaces the name that was already there.</summary>
        public void Type(char character)
        {
            if (!char.IsLetterOrDigit(character) || character > 'z') return;
            if (untouched) Value = "";
            untouched = false;
            if (Value.Length >= maxLength) return;
            Value += char.ToUpperInvariant(character);
            Changed();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (!listening || keyboard == null || !keyboard.backspaceKey.wasPressedThisFrame || Value.Length == 0) return;
            untouched = false;
            Value = Value.Substring(0, Value.Length - 1);
            Changed();
        }

        void Changed()
        {
            Show();
            AudioManager.Play(Sfx.UiMove);
            onChange?.Invoke(Value);
        }

        void Show() => valueText.text = Value.PadRight(maxLength, '_');

        public override void OnMove(AxisEventData eventData)
        {
            // W, A, S and D also steer menus. Here they are letters, so they must not move the highlight.
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed || keyboard.dKey.isPressed)) return;
            base.OnMove(eventData);
        }

        /// <summary>Enter moves on to the next row, which is the save button.</summary>
        public void OnSubmit(BaseEventData eventData)
        {
            var next = FindSelectableOnDown();
            if (next != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(next.gameObject);
        }
    }

    /// <summary>A MenuPanel row that steps through a list of options, such as OFF / ON.</summary>
    public class MenuChoice : Selectable, ISubmitHandler, IPointerClickHandler
    {
        TextMeshProUGUI valueText;
        string[] options;
        Action<int> onChange;

        public int Index { get; private set; }

        public void Setup(TextMeshProUGUI text, string[] choices, int selected, Action<int> changed)
        {
            valueText = text;
            options = choices;
            onChange = changed;
            Index = Mathf.Clamp(selected, 0, choices.Length - 1);
            Show();
        }

        /// <summary>Moves on by this many options, wrapping round at the ends.</summary>
        public void Step(int by)
        {
            Index = (Index + by + options.Length) % options.Length;
            Show();
            AudioManager.Play(Sfx.UiMove);
            onChange?.Invoke(Index);
        }

        void Show() => valueText.text = "<color=#B0A8D6><</color>  " + options[Index] + "  <color=#B0A8D6>></color>";

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) Step(-1);
            else if (eventData.moveDir == MoveDirection.Right) Step(1);
            else base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData) => Step(1);

        public void OnPointerClick(PointerEventData eventData) => Step(1);
    }
}
