using UnityEngine;

namespace Assets.Scripts
{
    // 함께 나타나고 사라지는 화면 한 묶음. 나타날 때 옆에서 미끄러져 들어온다.
    public sealed class UiGroup
    {
        public readonly RectTransform Rect;

        private readonly CanvasGroup _alpha;
        private readonly Vector2 _home, _away;
        private float _shown;

        public bool On { get; private set; }

        public UiGroup(RectTransform rect, Vector2 away)
        {
            Rect = rect;
            _home = rect.anchoredPosition;
            _away = away;
            _alpha = rect.gameObject.AddComponent<CanvasGroup>();
            _alpha.alpha = 0f;
            rect.gameObject.SetActive(false);
        }

        public void Set(bool on)
        {
            On = on;
            if (on && !Rect.gameObject.activeSelf) Rect.gameObject.SetActive(true);
            _alpha.interactable = _alpha.blocksRaycasts = on;
        }

        public void Update(float dt)
        {
            if (!Rect.gameObject.activeSelf) return;
            _shown = Mathf.MoveTowards(_shown, On ? 1f : 0f, dt * (On ? 4f : 7f));
            float k = 1f - Mathf.Pow(1f - _shown, 3f);
            _alpha.alpha = _shown;
            Rect.anchoredPosition = _home + _away * (1f - k);
            if (!On && _shown <= 0f) Rect.gameObject.SetActive(false);
        }
    }
}
