using UnityEngine;

namespace Assets.Scripts
{
    // 큰 셔터가 말려 올라가고 내려온다. 화면 표시만 한다.
    // 아트의 셔터 묶음(Roll)을 위쪽 축을 향해 눌러 담는다. 문의 부딪히는 판정도 같이 줄어든다.
    // 셔터는 근무가 시작되면 올라가고, 끝나 치우고 나면 내려온다(P-198).
    public sealed class ShutterView : MonoBehaviour
    {
        public GameSession Session;
        public Transform Roll;
        public float Height = 5.6f;                 // 닫힌 문의 높이(m)
        public float Seconds = 2.5f;                // 다 올라가는 데 걸리는 초. AI가 정한 시작 값(P-20)

        private const float Rolled = 0.03f;         // 다 올렸을 때 남는 비율
        private float _open;

        private void Update()
        {
            if (Roll == null || Session == null) return;
            var phase = Session.Shown != null ? Session.Shown.State.Shift.Phase : ShiftPhase.Break;
            float target = phase == ShiftPhase.Working || phase == ShiftPhase.Clearing ? 1f : 0f;
            if (Mathf.Approximately(_open, target)) return;
            _open = Mathf.MoveTowards(_open, target, Time.deltaTime / Mathf.Max(0.1f, Seconds));
            float left = Mathf.Lerp(1f, Rolled, Mathf.SmoothStep(0f, 1f, _open));
            var scale = Roll.localScale;
            var position = Roll.localPosition;
            scale.y = left;
            position.y = Height * (1f - left);
            Roll.localScale = scale;
            Roll.localPosition = position;
        }
    }
}
