using UnityEngine;

namespace Assets.Scripts
{
    // 화면 오른쪽 위의 영수증(P-249, P-265, SYS-09 93~94번): 남은 시간, 가진 해바라기씨, 올 트럭의 그림. '주황 테이프 송장' 모양이다.
    // 트럭 그림은 실은 만큼 채워진다. 근무가 끝나면 트럭 그림에서 씨앗이 나와 씨앗 수로 날아간다. 쉬는 시간에는 씨앗만 남는다.
    // 판을 읽기만 한다. WorkHud가 그린다.
    public sealed class ReceiptHud
    {
        private const int _row = 7, _most = 21, _mostFlying = 120;        // 한 줄의 트럭, 그리는 트럭의 최대, 종이 울리고 날아가는 씨앗의 최대(더 벌면 하나가 여러 개를 나른다). 시작 화면의 판은 목표가 아주 크다
        private const float _pourAt = 0.5f, _pourSeconds = 2.8f, _flySeconds = 0.6f;   // 종이 울리고 씨앗이 나오기까지, 다 나오기까지, 날아가는 초. 더해서 ClearSeconds보다 짧게 둔다
        private const float _wide = 27f, _pad = 1.6f, _seedRow = 6.2f, _timeRow = 6.4f, _truckRow = 2.9f;   // 화면 높이의 100분의 1이 단위다

        private static readonly Color _paper = new Color32(252, 246, 230, 255), _dark = new Color32(238, 226, 200, 255), _ink = new Color32(44, 40, 44, 255), _soft = new Color32(128, 114, 100, 255), _tape = new Color32(244, 130, 40, 255), _bad = new Color32(204, 58, 44, 255);

        private GUIStyle _style;
        private Texture2D _seed;
        private float _high = -1f;       // 지금 보이는 종이의 길이. 쉬는 시간이 되면 말려 올라간다

        public void Draw(GameSim sim, float unit)
        {
            var shift = sim.State.Shift;
            bool work = shift.Phase == ShiftPhase.Ready || shift.Phase == ShiftPhase.Working || shift.Phase == ShiftPhase.Clearing;
            int trucks = work ? Mathf.Clamp(shift.Goal, 0, _most) : 0, rows = (trucks + _row - 1) / _row;
            float full = _pad + _seedRow + (work ? _timeRow + rows * _truckRow + 1f : 0f);
            _high = _high < 0f ? full : Mathf.Lerp(_high, full, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f));
            if (Mathf.Abs(_high - full) < 0.05f) _high = full;
            bool open = work && _high > full - 0.5f;   // 종이가 다 펴진 뒤에 글을 쓴다

            float left = Screen.width - (_wide + 2f) * unit, top = 2.4f * unit, wide = _wide * unit;
            Paper(left, top, wide, _high * unit, unit);

            float y = top + _pad * unit;
            if (open)
            {
                bool soon = shift.TimeLeft <= 30f;
                int seconds = Mathf.CeilToInt(shift.TimeLeft);
                Text(new Rect(left, y, wide, _timeRow * unit), $"{seconds / 60}:{seconds % 60:00}", 5.4f * unit, soon ? _bad : _ink);
                y += _timeRow * unit;
                Dashes(left, y - 0.2f * unit, wide, unit);
            }

            // 씨앗. 종이 울린 뒤에는 도착한 씨앗만큼만 올라간다.
            float since = shift.Phase == ShiftPhase.Clearing ? sim.Tuning.ClearSeconds - shift.Timer : -1f;
            int landed = since < 0f ? shift.Earned : Landed(shift.Earned, since);
            int seeds = since < 0f ? sim.State.TeamSeeds : sim.State.TeamSeeds - shift.Earned + landed;
            var goal = new Vector2(left + 5.2f * unit, y + _seedRow * 0.5f * unit);
            float bump = since >= 0f && landed > 0 && landed < shift.Earned && !GameSettings.Calm ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(since * 22f)) : 1f;
            Seed(goal, 4.4f * unit * bump);
            Text(new Rect(left + 8f * unit, y, wide - 8f * unit - _pad * unit, _seedRow * unit), seeds.ToString(), 4.6f * unit, _ink, TextAnchor.MiddleLeft);
            if (since >= _pourAt && shift.Earned > 0) Text(new Rect(left, y, wide - _pad * 1.2f * unit, _seedRow * unit), "+" + shift.Earned, 3.6f * unit, _tape, TextAnchor.MiddleRight);
            y += _seedRow * unit;
            if (!open) return;

            Dashes(left, y - 0.2f * unit, wide, unit);
            y += 0.5f * unit;
            int orders = Mathf.Max(1, sim.Tuning.Orders(shift.Number));
            float step = (_wide - _pad * 2f) / _row * unit;
            for (int i = 0; i < trucks; i++)
            {
                bool came = i < shift.Loads.Count;
                Truck(Spot(i, left, y, step, unit), step * 0.84f, came ? Mathf.Clamp01(shift.Loads[i] / (float)orders) : 0f, came);
            }
            if (since >= 0f) Pour(sim, orders, trucks, since, left, y, step, unit, goal);
        }

        private static Vector2 Spot(int i, float left, float y, float step, float unit) => new Vector2(left + _pad * unit + (i % _row + 0.5f) * step, y + (i / _row + 0.5f) * _truckRow * unit);

        // ---------- 씨앗 쏟아지기 ----------

        private static float LeaveAt(int i, int count) => _pourAt + _pourSeconds * i / Mathf.Max(1, count);

        private static int Pieces(int earned) => Mathf.Min(earned, _mostFlying);

        private static int Landed(int earned, float since)
        {
            int pieces = Pieces(earned), landed = 0;
            while (landed < pieces && since >= LeaveAt(landed, pieces) + _flySeconds) landed++;
            return pieces == 0 ? 0 : earned * landed / pieces;
        }

        // 받은 씨앗이 그것을 번 트럭의 그림에서 나온다. 산 수만큼 늘어난 몫은 트럭마다 고르게 나눈다.
        private void Pour(GameSim sim, int orders, int trucks, float since, float left, float y, float step, float unit, Vector2 goal)
        {
            var shift = sim.State.Shift;
            int pieces = Pieces(shift.Earned), last = shift.Loads.Count - 1;
            if (last < 0) return;
            float total = 0f;
            for (int i = 0; i <= last; i++) total += Gives(sim, orders, i);
            int t = 0;
            float sum = Gives(sim, orders, 0);
            for (int i = 0; i < pieces; i++)
            {
                while (t < last && (i + 0.5f) / pieces * total >= sum) sum += Gives(sim, orders, ++t);
                float fly = (since - LeaveAt(i, pieces)) / _flySeconds;
                if (fly <= 0f || fly >= 1f) continue;
                var from = Spot(Mathf.Min(t, Mathf.Max(0, trucks - 1)), left, y, step, unit);
                // 옆으로 먼저 가고 나중에 솟는다. 그래서 씨앗 수를 가리지 않는다. 저마다 조금 다른 길로 간다.
                var at = new Vector2(Mathf.Lerp(from.x, goal.x, 1f - (1f - fly) * (1f - fly)), Mathf.Lerp(from.y, goal.y, fly * fly * fly));
                at += new Vector2(-(i % 3) * 0.7f, (i % 4 - 1.5f) * 0.5f) * Mathf.Sin(fly * Mathf.PI) * unit;
                Seed(at, 2.8f * unit);
            }
        }

        // 이 트럭이 번 씨앗(늘어나기 전). 빠른 퇴근, 황금 상자, 깨우기로 번 것은 마지막 트럭에서 나온다(P-267).
        private static int Gives(GameSim sim, int orders, int truck)
        {
            var shift = sim.State.Shift;
            int gives = shift.Loads[truck] * sim.Tuning.SeedsPerBox + (shift.Loads[truck] >= orders ? sim.Upgrades.TruckSeeds(1) : 0);
            return truck < shift.Loads.Count - 1 ? gives : gives + shift.EarlySeeds + shift.Golden * UpgradeTable.GoldenSeeds + shift.Woken;
        }

        // ---------- 그림 ----------

        private static void Paper(float left, float top, float wide, float high, float unit)
        {
            Fill(new Rect(left + 0.5f * unit, top + 0.6f * unit, wide, high), new Color(0f, 0f, 0f, 0.35f));
            Fill(new Rect(left, top, wide, high), _paper);
            float tooth = wide / 27f;   // 뜯어낸 아래쪽
            for (int i = 0; i < 27; i += 2) Fill(new Rect(left + i * tooth, top + high, tooth, 0.6f * unit), _paper);
            Fill(new Rect(left + wide * 0.3f, top - 1f * unit, wide * 0.4f, 2f * unit), new Color(_tape.r, _tape.g, _tape.b, 0.95f));
        }

        private static void Dashes(float left, float y, float wide, float unit)
        {
            for (float x = _pad * unit; x < wide - _pad * unit; x += 1.4f * unit) Fill(new Rect(left + x, y, 0.8f * unit, Mathf.Max(1f, 0.2f * unit)), new Color(_soft.r, _soft.g, _soft.b, 0.6f));
        }

        // 옆에서 본 트럭. 짐칸이 실은 만큼 문쪽(왼쪽)부터 찬다. 다 차면 운전석까지 주황이다. 아직 안 온 트럭은 흐리다.
        private static void Truck(Vector2 centre, float wide, float load, bool came)
        {
            float high = wide * 0.62f, x = centre.x - wide * 0.5f, y = centre.y - high * 0.5f, edge = Mathf.Max(1f, wide * 0.045f);
            var line = came ? _ink : new Color(_soft.r, _soft.g, _soft.b, 0.45f);
            var bed = new Rect(x, y, wide * 0.68f, high * 0.74f);
            var cab = new Rect(x + wide * 0.71f, y + high * 0.24f, wide * 0.29f, high * 0.5f);
            Fill(bed, line);
            Fill(cab, load >= 1f ? _tape : line);
            var inside = new Rect(bed.x + edge, bed.y + edge, bed.width - edge * 2f, bed.height - edge * 2f);
            Fill(inside, came ? _dark : _paper);
            if (load > 0f) Fill(new Rect(inside.x, inside.y, inside.width * load, inside.height), _tape);
            Fill(new Rect(cab.x + cab.width * 0.4f, cab.y + cab.height * 0.16f, cab.width * 0.44f, cab.height * 0.36f), _paper);   // 창
            float wheel = high * 0.32f;
            foreach (float at in new[] { 0.2f, 0.78f }) Fill(new Rect(x + wide * at - wheel * 0.5f, y + high - wheel, wheel, wheel), line, wheel * 0.5f);
        }

        private void Seed(Vector2 centre, float high)
        {
            if (_seed == null) _seed = Shape();
            GUI.DrawTexture(new Rect(centre.x - high * 0.5f, centre.y - high * 0.5f, high, high), _seed, ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 0f);
        }

        public void Dispose()
        {
            if (_seed != null) Object.Destroy(_seed);
        }

        // 해바라기씨: 위가 뾰족한 먹색 물방울에 크림색 줄 셋. 겹쳐도 보이게 가장자리가 밝다.
        private static Texture2D Shape()
        {
            const int size = 96, fine = 3;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int inside = 0, dark = 0;
                    for (int k = 0; k < fine * fine; k++)   // 가장자리가 매끄럽게 여러 점을 본다
                    {
                        float px = (x + (k % fine + 0.5f) / fine) / size * 2f - 1f, py = (y + (k / fine + 0.5f) / fine) / size * 2f - 1f;   // 위가 +1
                        if (Mathf.Abs(px) < Half(py)) inside++;
                        float half = Half(py * 1.1f) - 0.07f;
                        if (Mathf.Abs(px) < half && !Stripe(px / Mathf.Max(0.01f, half), py)) dark++;
                    }
                    var colour = Color.Lerp(_paper, _ink, inside == 0 ? 0f : dark / (float)inside);
                    colour.a = inside / (float)(fine * fine);
                    pixels[y * size + x] = colour;
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // 그 높이에서 씨앗 너비의 절반. 아래가 통통하다.
        private static float Half(float y)
        {
            float t = Mathf.Clamp01((y + 0.96f) / 1.92f);
            return 1.25f * Mathf.Sqrt(t) * (1f - t) * (1f + 0.25f * (1f - t));
        }

        private static bool Stripe(float across, float y) => Mathf.Abs(y + 0.1f) < 0.55f && (Mathf.Abs(across) < 0.1f || Mathf.Abs(Mathf.Abs(across) - 0.55f) < 0.09f);

        private static void Fill(Rect rect, Color color, float round = 0f) => GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, round);

        private void Text(Rect rect, string text, float size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            _style.alignment = align;
            _style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
            _style.normal.textColor = color;
            _style.Draw(rect, text, false, false, false, false);
        }
    }
}
