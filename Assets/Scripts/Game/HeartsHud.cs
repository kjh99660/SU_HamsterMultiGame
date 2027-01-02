using UnityEngine;

namespace Assets.Scripts
{
    // 보스와 싸울 때만 왼쪽 아래에 튀어나오는 내 체력(P-247). 하트의 수는 기절할 때까지 맞는 횟수다. 보스의 체력은 보이지 않는다(P-121).
    // 많으면 아홉 개씩 줄을 나눈다. 싸움이 끝나면 3초 뒤에 사라진다. WorkHud가 그린다.
    public sealed class HeartsHud
    {
        private const float _staySeconds = 3f, _popSeconds = 0.35f, _changeSeconds = 0.4f;

        private const int _row = 9;          // 한 줄의 하트

        private Texture2D _heart;
        private int _most, _left;            // 하트의 수, 남은 하트
        private int _from;                   // 바뀌기 전에 남아 있던 하트
        private float _shownAt = -10f, _foughtAt = -10f, _changedAt = -10f;

        public void Draw(GameSim sim, SimPlayer me, float unit)
        {
            float now = Time.time;
            int most = sim.Bosses.Health(me);
            if (most > 0)
            {
                if (now - _foughtAt > _staySeconds)   // 새로 튀어나온다
                {
                    _shownAt = now;
                    _left = _from = most;
                }
                _most = most;
                _foughtAt = now;
            }
            float over = now - _foughtAt;
            if (_most == 0 || over > _staySeconds) return;

            int left = me.Out ? 0 : Mathf.Clamp(_most - me.Hits, 0, _most);
            if (left != _left)
            {
                _from = _left;
                _left = left;
                _changedAt = now;
            }
            if (_heart == null) _heart = Shape();
            float alpha = Mathf.Clamp01((_staySeconds - over) * 2f), size = 6.4f * unit, step = size * 1.08f, change = Mathf.Clamp01((now - _changedAt) / _changeSeconds);
            bool lost = _left < _from, calm = GameSettings.Calm;
            float shake = lost && !calm ? Mathf.Sin(now * 70f) * (1f - change) * 0.7f * unit : 0f;
            for (int i = 0; i < _most; i++)
            {
                float pop = Pop((now - _shownAt - i * 0.06f) / _popSeconds);   // 왼쪽부터 하나씩 튀어나온다
                if (pop <= 0f) continue;
                bool full = i < _left, changed = change < 1f && i >= Mathf.Min(_left, _from) && i < Mathf.Max(_left, _from);
                float grow = pop;
                if (changed && !lost) grow *= Pop(change);
                if (full && _left == 1 && !calm) grow *= 1f + 0.1f * Mathf.Abs(Mathf.Sin(now * 5f));   // 한 대만 더 맞으면 기절한다
                var at = new Vector2(2.5f * unit + size * 0.5f + i % _row * step + shake, Screen.height - 2.5f * unit - size * 0.5f - ((_most - 1) / _row - i / _row) * step);
                Heart(at, size * grow * 1.16f, new Color(0.1f, 0.05f, 0.07f, 0.75f * alpha));
                Heart(at, size * grow, full ? new Color(0.95f, 0.24f, 0.3f, alpha) : new Color(0.34f, 0.29f, 0.32f, 0.85f * alpha));
                if (full) Heart(at + new Vector2(-0.17f, -0.17f) * size * grow, size * grow * 0.24f, new Color(1f, 0.82f, 0.84f, 0.9f * alpha));
                if (changed && lost) Heart(at, size * (1f + change * 0.7f), new Color(1f, 0.92f, 0.9f, (1f - change) * alpha));   // 잃은 하트가 번쩍하고 흩어진다
            }
        }

        public void Dispose()
        {
            if (_heart != null) Object.Destroy(_heart);
        }

        // 0에서 조금 넘치게 커졌다가 1이 된다.
        private static float Pop(float t)
        {
            t = Mathf.Clamp01(t);
            float back = t - 1f;
            return t <= 0f ? 0f : 1f + 2.7f * back * back * back + 1.7f * back * back;
        }

        private void Heart(Vector2 at, float size, Color color) =>
            GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), _heart, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);

        private static Texture2D Shape()
        {
            const int size = 64, fine = 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    for (int k = 0; k < fine * fine; k++)   // 가장자리가 매끄럽게 여러 점을 본다
                    {
                        float px = ((x + (k % fine + 0.5f) / fine) / size * 2f - 1f) * 1.22f, py = ((y + (k / fine + 0.5f) / fine) / size * 2f - 1f) * 1.22f + 0.1f;
                        float a = px * px + py * py - 1f;
                        if (a * a * a - px * px * py * py * py <= 0f) inside++;
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * inside / (fine * fine)));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
