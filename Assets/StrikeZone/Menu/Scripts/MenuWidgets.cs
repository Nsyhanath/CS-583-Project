using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
