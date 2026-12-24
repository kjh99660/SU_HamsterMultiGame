using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Scripts
{
    // 단추에 마우스를 올리거나 키보드로 고르면 옆으로 밀려 나오고 살짝 커진다. 누르면 눌린다.
    public sealed class UiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public RectTransform Body;
        public float Slide, Grow = 0.03f;
        public Action<bool> Changed;      // 올라왔는지
        public Action Entered;

        private Vector2 _home;
        private float _on, _down;
        private bool _over, _selected, _pressed;

        private void Awake()
        {
            if (Body == null) Body = (RectTransform)transform;
        }

        private void Start() => _home = Body.anchoredPosition;

        private bool Lit => _over || _selected;

        public void OnPointerEnter(PointerEventData e) => Set(true, _selected);
        public void OnPointerExit(PointerEventData e)
        {
            _pressed = false;
            Set(false, _selected);
        }
        public void OnPointerDown(PointerEventData e) => _pressed = true;
        public void OnPointerUp(PointerEventData e) => _pressed = false;
        public void OnSelect(BaseEventData e) => Set(_over, !(e is PointerEventData));
        public void OnDeselect(BaseEventData e) => Set(_over, false);

        private void Set(bool over, bool selected)
        {
            bool was = Lit;
            _over = over;
            _selected = selected;
            if (Lit == was) return;
            Changed?.Invoke(Lit);
            if (Lit) Entered?.Invoke();
        }

        private void OnDisable()
        {
            _pressed = false;
            Set(false, false);
            _on = 0f;
        }

        private void Update()
        {
            _on = Mathf.MoveTowards(_on, Lit ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            _down = Mathf.MoveTowards(_down, _pressed ? 1f : 0f, Time.unscaledDeltaTime * 14f);
            float k = Mathf.SmoothStep(0f, 1f, _on);
            if (Slide != 0f) Body.anchoredPosition = _home + Vector2.right * (Slide * k);
            Body.localScale = Vector3.one * (1f + Grow * k - 0.04f * _down);
        }
    }
}
