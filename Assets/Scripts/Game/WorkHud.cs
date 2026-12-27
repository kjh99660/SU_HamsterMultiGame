using UnityEngine;

namespace Assets.Scripts
{
    // 근무 중 화면(임시, IMGUI): 남은 시간, 주문 목록, 조준점, 이름, 누를 키. 이것 말고 다른 글은 띄우지 않는다(P-102, P-131, SYS-09 §10).
    // 게임 화면은 저해상도지만 이 글자는 화면 해상도로 그린다(P-201). 정식 UI를 만들면 지운다.
    public sealed class WorkHud : MonoBehaviour
    {
        public GameSession Session;

        private GUIStyle _style;
        private string _got;        // 방금 사물함에서 꺼낸 것의 이름
        private float _gotUntil;
        private Texture2D _edge;    // 가장자리로 갈수록 짙은 그림
        private float _movedAt = -10f;

        private void OnGUI()
        {
            var sim = Session != null ? Session.Sim : null;
            if (sim == null || Session.Mode != SessionMode.Playing || Session.Player == null || Session.Player.CameraPivot == null || Session.MenuOpen) return;
            if (Event.current.type != EventType.Repaint) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            if (Session.Player.Riding) return;   // 버스 안의 글은 DayRecordView가 맡는다
            float unit = Screen.height / 100f;
            DrawDaze(sim);
            var shift = sim.State.Shift;
            if (shift.Phase == ShiftPhase.Working || shift.Phase == ShiftPhase.Ready)
            {
                DrawTime(shift, unit);
                DrawOrders(sim, unit);
            }
            var me = Session.Local;
            if (me != null)
            {
                if (me.Coffee > 0f) DrawWind(Mathf.Clamp01(me.Coffee), unit);
                if (me.Pocket >= 0) DrawPocket(sim.Thing(me.Pocket), unit);
            }
            DrawGot(unit);
            if (Session.Player.CursorLocked && !Session.Player.Typing) DrawAim(sim, unit);
        }

        // 보스와 싸울 때 화면이 흐려지는 것: 연기 속, 곧 기절할 때, 기절했을 때, 지고 입구에서 깨어날 때(SYS-12 26번, 36번, §8)
        private void DrawDaze(GameSim sim)
        {
            var all = new Rect(0f, 0f, Screen.width, Screen.height);
            if (BossView.Smother > 0f) Fill(all, new Color(0.74f, 0.74f, 0.77f, 0.42f * BossView.Smother));
            foreach (var e in Session.FrameEvents) if (e.Type == SimEventType.PlayerMoved && e.PlayerId == Session.LocalPlayerId) _movedAt = Time.time;
            var me = Session.Local;
            if (me == null) return;
            if (_edge == null) _edge = Edge();
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
            if (me.Out)
            {
                Fill(all, new Color(0.04f, 0.03f, 0.08f, 0.3f));
                GUI.DrawTexture(all, _edge, ScaleMode.StretchToFill, true, 0f, new Color(0.03f, 0.02f, 0.07f, 1f), 0f, 0f);
                DrawStars(all);
            }
            else if (sim.State.Boss.Fighting && me.Hits >= sim.Bosses.Limit - 1) GUI.DrawTexture(all, _edge, ScaleMode.StretchToFill, true, 0f, new Color(0.35f, 0.03f, 0.05f, 0.65f + beat * 0.25f), 0f, 0f);
            float dark = 1f - (Time.time - _movedAt - 0.5f) / 1.2f;
            if (Time.time - _movedAt < 1.7f) Fill(all, new Color(0f, 0f, 0f, Mathf.Clamp01(dark)));
        }

        // 눈앞에 별이 돈다.
        private static void DrawStars(Rect all)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = Time.time * 2.6f + i * Mathf.PI / 3f, size = all.height * (0.022f + 0.012f * Mathf.Cos(a));
                var at = new Vector2(all.width * 0.5f + Mathf.Sin(a) * all.height * 0.34f, all.height * 0.3f + Mathf.Cos(a) * all.height * 0.07f);
                Fill(new Rect(at.x - size * 0.5f, at.y - size * 0.12f, size, size * 0.24f), new Color(1f, 0.87f, 0.35f));
                Fill(new Rect(at.x - size * 0.12f, at.y - size * 0.5f, size * 0.24f, size), new Color(1f, 0.87f, 0.35f));
            }
        }

        private static Texture2D Edge()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.25f, Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(k * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (_edge != null) Destroy(_edge);
        }

        // 30초가 남으면 크고 붉게(SYS-09 2번)
        private void DrawTime(SimShift shift, float unit)
        {
            int seconds = Mathf.CeilToInt(shift.TimeLeft);
            bool soon = seconds <= 30;
            Text(new Rect(Screen.width * 0.5f - 20f * unit, 1.5f * unit, 40f * unit, 7f * unit), $"{seconds / 60}:{seconds % 60:00}", unit * (soon ? 6.5f : 4f), soon ? new Color(1f, 0.28f, 0.2f) : Color.white);
        }

        // 트럭마다 한 줄. 트럭이 들어오면 필요한 물건이 모두 뜬다(P-227). 칸: 물건(찾아야 함), 흐린 물건(상자가 됨), 체크(실림). 송장이 나온 칸은 오른쪽 위에 흰 종이가 붙는다. SYS-09 12번
        private void DrawOrders(GameSim sim, float unit)
        {
            float cell = 5.6f * unit, gap = 0.6f * unit, x0 = 2f * unit, y = 2f * unit;
            int count = sim.Tuning.Orders(sim.State.Shift.Number);
            for (int lane = 0; lane < WorkMap.Lanes; lane++, y += cell + gap)
            {
                var truck = sim.Trucks.At(lane);
                if (truck == null || truck.Stage == TruckStage.Left) continue;
                Fill(new Rect(x0, y, 4f * unit, cell), new Color(0.98f, 0.8f, 0.25f, 0.95f));
                Text(new Rect(x0, y, 4f * unit, cell), (lane + 1).ToString(), 4f * unit, new Color(0.14f, 0.15f, 0.17f), false);
                float x = x0 + 4f * unit + gap;
                int drawn = 0;
                foreach (var order in sim.State.Orders)
                {
                    if (order.Truck != truck.Serial || drawn >= count) continue;
                    var rect = new Rect(x + drawn++ * (cell + gap), y, cell, cell);
                    float alpha = OrderSystem.NeedsGoods(order) ? 1f : 0.38f;
                    var tint = (Color)GoodsModel.Tint(order.Kind);
                    Fill(rect, new Color(0f, 0f, 0f, 0.45f));
                    Fill(new Rect(rect.x + 0.4f * unit, rect.y + 0.4f * unit, cell - 0.8f * unit, cell - 0.8f * unit), new Color(tint.r, tint.g, tint.b, alpha));
                    bool light = tint.grayscale > 0.6f;
                    if (order.Stage == OrderStage.Loaded) Text(rect, "✓", 4.4f * unit, new Color(0.45f, 1f, 0.5f));
                    else Text(rect, Short(order.Kind), 1.9f * unit, light ? new Color(0.1f, 0.1f, 0.12f, Mathf.Max(0.6f, alpha)) : new Color(1f, 1f, 1f, Mathf.Max(0.6f, alpha)), false);
                    if (order.Stage == OrderStage.Requested || order.Stage == OrderStage.Loaded) continue;
                    Fill(new Rect(rect.xMax - 1.7f * unit, rect.y - 0.3f * unit, 2f * unit, 1.5f * unit), new Color(0.1f, 0.1f, 0.12f, 0.8f));
                    Fill(new Rect(rect.xMax - 1.55f * unit, rect.y - 0.15f * unit, 1.7f * unit, 1.2f * unit), new Color(1f, 0.99f, 0.94f));
                }
                for (; drawn < count; drawn++) Fill(new Rect(x + drawn * (cell + gap), y, cell, cell), new Color(0f, 0f, 0f, 0.35f));
            }
        }

        // 커피: 화면 가장자리에 바람 줄무늬(SYS-10 §8)
        private static void DrawWind(float strength, float unit)
        {
            for (int i = 0; i < 14; i++)
            {
                float run = Mathf.Repeat(Time.time * (1.6f + i % 5 * 0.35f) + i * 0.37f, 1f), length = (8f + i % 4 * 3f) * unit;
                float y = Mathf.Repeat(i * 0.618f + 0.1f, 1f) * Screen.height, x = Mathf.Lerp(16f * unit, -length, run);
                var tint = new Color(1f, 1f, 1f, 0.3f * strength * Mathf.Sin(run * Mathf.PI));
                if (i % 2 == 0) Fill(new Rect(x, y, length, 0.35f * unit), tint);
                else Fill(new Rect(Screen.width - x - length, y, length, 0.35f * unit), tint);
            }
        }

        // 사물함에서 꺼낸 것의 이름과, 다른 센터 상자를 빼려 했을 때의 안내를 2초 동안 보인다. 운동화는 바로 신어서 손에 안 보인다(SYS-11).
        private void DrawGot(float unit)
        {
            foreach (var e in Session.FrameEvents)
            {
                if (e.Type == SimEventType.HomeTime)
                {
                    _got = "퇴근 시간!";
                    _gotUntil = Time.time + 3f;
                }
                if ((e.Type != SimEventType.LootTaken && e.Type != SimEventType.FreightReturned) || e.PlayerId != Session.LocalPlayerId) continue;
                _got = e.Type == SimEventType.FreightReturned ? "다른 센터 상자는 트럭에서 못 빼요" : LootModel.Name((LootKind)Mathf.RoundToInt(e.Amount));
                _gotUntil = Time.time + 2f;
            }
            float left = _gotUntil - Time.time;
            if (left <= 0f || _got == null) return;
            Text(new Rect(Screen.width * 0.5f - 30f * unit, Screen.height * 0.5f - 17f * unit - (2f - left) * unit, 60f * unit, 6f * unit), _got, 4f * unit, new Color(1f, 0.93f, 0.6f, Mathf.Clamp01(left * 2f)));
        }

        // 조끼 주머니에 든 것. 캔은 모두 같은 그림이고(SYS-10 10번), 사물함에서 나온 것은 이름을 적는다.
        private void DrawPocket(SimThing thing, float unit)
        {
            float size = 9f * unit;
            var rect = new Rect(Screen.width - size - 2.5f * unit, Screen.height - size - 2.5f * unit, size, size);
            Fill(rect, new Color(0f, 0f, 0f, 0.45f));
            if (thing != null && thing.Type == ThingType.Loot)
            {
                Text(new Rect(rect.x, rect.y + 1f * unit, size, 5f * unit), LootModel.Name(thing.Loot).Replace(' ', '\n'), 1.7f * unit, Color.white);
                Text(new Rect(rect.x, rect.yMax - 2.6f * unit, size, 2.4f * unit), "Q", 2f * unit, new Color(1f, 0.9f, 0.55f));
                return;
            }
            var can = new Rect(rect.x + 3f * unit, rect.y + 1.4f * unit, 3f * unit, 5f * unit);
            Fill(can, new Color(0.8f, 0.83f, 0.86f));
            Fill(new Rect(can.x, can.y + 0.9f * unit, can.width, 3.2f * unit), new Color(0.84f, 0.25f, 0.31f));
            Text(new Rect(rect.x, rect.yMax - 2.6f * unit, size, 2.4f * unit), "Q", 2f * unit, new Color(1f, 0.9f, 0.55f));
        }

        // 던지려고 모은 힘. 다 모이면 붉게 깜빡인다(P-207).
        private void DrawCharge(float charge, float cx, float cy, float unit)
        {
            if (charge < 0f) return;
            float wide = 22f * unit, high = 1.6f * unit, x = cx - wide * 0.5f, y = cy + 11f * unit;
            Fill(new Rect(x - 0.3f * unit, y - 0.3f * unit, wide + 0.6f * unit, high + 0.6f * unit), new Color(0f, 0f, 0f, 0.55f));
            var color = charge < 0.5f ? Color.Lerp(new Color(0.5f, 0.95f, 0.45f), new Color(1f, 0.85f, 0.25f), charge * 2f) : Color.Lerp(new Color(1f, 0.85f, 0.25f), new Color(1f, 0.3f, 0.2f), charge * 2f - 1f);
            if (charge >= 1f) color = Color.Lerp(color, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 18f));
            Fill(new Rect(x, y, wide * charge, high), color);
        }

        private static string Short(GoodsKind kind) => kind == GoodsKind.Sawdust ? "톱밥" : GoodsModel.Name(kind);

        private void DrawAim(GameSim sim, float unit)
        {
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f, dot = Mathf.Max(3f, 0.6f * unit);
            Fill(new Rect(cx - dot * 0.5f - 1f, cy - dot * 0.5f - 1f, dot + 2f, dot + 2f), new Color(0f, 0f, 0f, 0.5f));
            Fill(new Rect(cx - dot * 0.5f, cy - dot * 0.5f, dot, dot), Color.white);

            DrawCharge(Session.ThrowCharge, cx, cy, unit);
            var me = Session.Local;
            if (me == null || SlapSystem.Helpless(me) || me.Drinking > 0f) return;
            var eye = Session.Player.CameraPivot.position;
            var look = Session.Player.CameraPivot.forward;
            var held = sim.Hands.Held(me);
            var hit = sim.Aim.Find(eye, look, held, sim.Tuning.Reach);
            var named = held ?? sim.Aim.Named(eye, look, sim.Tuning.NameReach);
            if (hit.Kind == AimKind.Label || hit.Kind == AimKind.Loot) named = sim.Thing(hit.Thing);
            if (named != null && named.Type != ThingType.Can) Text(new Rect(cx - 30f * unit, cy + 3f * unit, 60f * unit, 4f * unit), NameOf(sim, named), 2.5f * unit, Color.white);
            string key = KeyOf(sim, hit, held, me);
            bool ready = held == null || held.Type == ThingType.Crowbar;
            if (ready && (hit.Kind == AimKind.None || hit.Kind == AimKind.Cigar) && sim.Rail.InReach(me.Position, me.YawDeg, held == null ? sim.Tuning.SlapReach : sim.Tuning.CrowbarReach)) key = "마우스 왼쪽  때려서 고치기";
            if (key != null) Text(new Rect(cx - 30f * unit, cy + 7f * unit, 60f * unit, 3.4f * unit), key, 2.1f * unit, new Color(1f, 0.9f, 0.55f));
            if (me.CardHold > 0f || me.PryHold > 0f)
            {
                float wide = 14f * unit, done = Mathf.Clamp01(me.PryHold > 0f ? me.PryHold / sim.Tuning.PrySeconds : me.CardHold / sim.Tuning.CardSeconds);
                Fill(new Rect(cx - wide * 0.5f, cy + 11f * unit, wide, unit), new Color(0f, 0f, 0f, 0.5f));
                Fill(new Rect(cx - wide * 0.5f, cy + 11f * unit, wide * done, unit), new Color(1f, 0.85f, 0.3f));
            }
        }

        private static string NameOf(GameSim sim, SimThing thing)
        {
            if (thing.Type == ThingType.Crowbar) return "빠루";
            if (thing.Type == ThingType.Loot) return LootModel.Name(thing.Loot);
            if (thing.Type == ThingType.Sack) return "해바라기씨 자루";
            if (thing.Foreign) return "다른 센터 상자";
            string name = GoodsModel.Name(thing.Kind);
            int number = thing.Type != ThingType.Goods && thing.Order >= 0 ? sim.Orders.TruckNumber(thing.Order) : 0;
            return number > 0 ? $"{name}  ·  {number}번" : name;
        }

        private static string KeyOf(GameSim sim, AimHit hit, SimThing held, SimPlayer me)
        {
            switch (hit.Kind)
            {
                case AimKind.Thing: return "E  집기";
                case AimKind.Printer: return "E  송장 떼기";
                case AimKind.Terminal: return "E  송장 입력하기";
                case AimKind.Board: return "E  게시판에 붙이기";
                case AimKind.RailIn: return sim.Rail.Broken ? "고장! 빈손으로 때려야 해요   ·   E  내려놓기" : "E  레일에 올리기";
                case AimKind.Label: return "E  송장 붙이기";
                case AimKind.Truck: return held.Foreign ? "E  옮겨 놓기   ·   마우스 오른쪽  던지기" : held.Type == ThingType.Box ? "E  싣기   ·   마우스 오른쪽  던지기(누르고 있으면 멀리)" : "E  싣기";
                case AimKind.Card: return !me.Carded ? "E  누르고 있기" : me.Id == 0 ? "E  한 번 더 누르고 있으면 모두 시작" : null;
                case AimKind.Vendor: return sim.State.Vendors[hit.Lane].Wait > 0f ? null : "E  뽑기";
                case AimKind.Cigar: return me.Cigar > 0f ? null : "E  담배 뺏기";
                case AimKind.Boss: return me.Cigar > 0f ? null : "E  담배 뺏기";
                case AimKind.Locker: return "E  누르고 있기";
                case AimKind.Bus: return held != null && held.Type == ThingType.Sack ? "E  자루 싣기" : sim.State.Shift.Loaded ? "E  버스 타기" : "해바라기씨 자루를 먼저 실어야 해요";
                case AimKind.Loot: return held != null && me.Pocket >= 0 && sim.Thing(hit.Thing)?.Loot != LootKind.Sneakers ? null : "E  꺼내기";
                default:
                    if (held == null) return null;
                    if (held.Foreign) return "트럭 안에서만 옮길 수 있음";
                    if (held.Type == ThingType.Crowbar) return "마우스 왼쪽  휘두르기   ·   E  내려놓기";
                    if (held.Type == ThingType.Loot) return "Q  주머니   ·   마우스 오른쪽  던지기   ·   E  내려놓기";
                    if (held.Type == ThingType.Can) return "마우스 왼쪽  마시기   ·   Q  주머니   ·   E  내려놓기";
                    return HandSystem.Throwable(held) ? "E  내려놓기   ·   마우스 오른쪽  던지기(누르고 있으면 멀리)" : "E  내려놓기";
            }
        }

        private void Text(Rect rect, string text, float size, Color color, bool shadow = true)
        {
            _style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
            if (shadow)
            {
                _style.normal.textColor = new Color(0f, 0f, 0f, 0.75f * color.a);
                float d = Mathf.Max(1f, size * 0.07f);
                _style.Draw(new Rect(rect.x + d, rect.y + d, rect.width, rect.height), text, false, false, false, false);
            }
            _style.normal.textColor = color;
            _style.Draw(rect, text, false, false, false, false);
        }

        private static void Fill(Rect rect, Color color) => GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
    }
}
