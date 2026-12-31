using UnityEngine;

namespace Assets.Scripts
{
    // 근무 중 화면(임시, IMGUI): 영수증(ReceiptHud), 주문 목록, 조준점, 이름, 누를 키. 이것 말고 다른 글은 띄우지 않는다(P-102, P-131, SYS-09 §10).
    // 게임 화면은 저해상도지만 이 글자는 화면 해상도로 그린다(P-201). 정식 UI를 만들면 지운다.
    public sealed class WorkHud : MonoBehaviour
    {
        public GameSession Session;

        private GUIStyle _style;
        private string _got;        // 방금 사물함에서 꺼낸 것의 이름
        private float _gotUntil;
        private Texture2D _edge;    // 가장자리로 갈수록 짙은 그림
        private float _movedAt = -10f, _backAt = -10f;
        private readonly HeartsHud _hearts = new HeartsHud();
        private readonly ReceiptHud _receipt = new ReceiptHud();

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
            if (shift.Phase == ShiftPhase.Working || shift.Phase == ShiftPhase.Ready) DrawOrders(sim, unit);
            _receipt.Draw(sim, unit);
            var me = Session.Local;
            if (me != null)
            {
                _hearts.Draw(sim, me, unit);
                if (me.Coffee > 0f) DrawWind(Mathf.Clamp01(me.Coffee), unit);
                if (me.Pocket >= 0) DrawPocket(sim.Thing(me.Pocket), unit, 0);
                for (int i = 0; i < me.Pockets.Count; i++) DrawPocket(sim.Thing(me.Pockets[me.Pockets.Count - 1 - i]), unit, i + 1);
            }
            DrawGot(unit);
            DrawFail(unit);
            if (me != null) foreach (var e in Session.FrameEvents) if (e.Type == SimEventType.BoxLabeled && e.PlayerId == me.Id) _labeledAt = Time.time;
            if (me != null && (me.LabelBox >= 0 || Time.time - _labeledAt < _labeledSeconds)) DrawLabelBar(me, unit);
            else if (Session.Player.CursorLocked && !Session.Player.Typing) DrawAim(sim, unit);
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
            // 짐칸에 탄 채 실려 가면 달리다 어두워지고, 돌아오면 바로 밝아진다(P-262)
            foreach (var e in Session.FrameEvents) if (e.Type == SimEventType.PlayerRodeBack && e.PlayerId == me.Id) _backAt = Time.time;
            float road = me.Cargo >= 0 ? Mathf.Clamp01((me.CargoTime - 1.2f) / 1.2f) : 1f - (Time.time - _backAt) / 0.4f;
            if (road > 0f) Fill(all, new Color(0.02f, 0.02f, 0.03f, 0.97f * Mathf.Clamp01(road)));
            if (me.Rice > 0f) DrawRice(all, me.Rice);
            if (me.Out)
            {
                Fill(all, new Color(0.04f, 0.03f, 0.08f, 0.3f));
                GUI.DrawTexture(all, _edge, ScaleMode.StretchToFill, true, 0f, new Color(0.03f, 0.02f, 0.07f, 1f), 0f, 0f);
                DrawStars(all);
            }
            else if (sim.Bosses.OnEdge(me)) GUI.DrawTexture(all, _edge, ScaleMode.StretchToFill, true, 0f, new Color(0.35f, 0.03f, 0.05f, 0.65f + beat * 0.25f), 0f, 0f);
            float dark = 1f - (Time.time - _movedAt - 0.5f) / 1.2f;
            if (Time.time - _movedAt < 1.7f) Fill(all, new Color(0f, 0f, 0f, Mathf.Clamp01(dark)));
        }

        // 얼굴에 붙은 밥풀. 화면의 40%쯤을 가리고, 떨어지기 전에 조금씩 흘러내린다(SYS-13 30번).
        private static void DrawRice(Rect all, float left)
        {
            float alpha = Mathf.Clamp01(left * 2f), unit = all.height / 100f;
            for (int i = 0; i < 20; i++)
            {
                float x = Mathf.Repeat(i * 0.6180f + 0.07f, 1f) * all.width, slide = Mathf.Max(0f, 1.4f - left) * (2f + i % 4 * 2f) * unit, y = Mathf.Repeat(i * 0.3819f + 0.11f, 1f) * all.height + slide;
                for (int k = 0; k < 9; k++)
                {
                    float a = k * 2.4f + i, r = Mathf.Sqrt(k + 0.4f) * 3.2f * unit, wide = (5.4f + (i + k) % 3 * 0.9f) * unit, high = 3.3f * unit;
                    var at = new Rect(x + Mathf.Cos(a) * r - wide * 0.5f, y + Mathf.Sin(a) * r * 0.8f - high * 0.5f, wide, high);
                    GUI.DrawTexture(new Rect(at.x, at.y + 0.5f * unit, wide, high), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.8f, 0.77f, 0.68f, alpha), 0f, high * 0.5f);
                    GUI.DrawTexture(at, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.99f, 0.95f, alpha), 0f, high * 0.5f);
                }
            }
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
            _hearts.Dispose();
            _receipt.Dispose();
        }

        // 트럭마다 한 줄. 떠난 트럭의 줄은 사라진다. 트럭이 들어오면 필요한 물건이 모두 뜬다(P-227). 칸: 물건 그림, 맞는 송장이 있으면 오른쪽 위에 종이 표시, 상자에 송장을 붙이면 흐린 그림, 실리면 체크(SYS-09 12번, P-238)
        private void DrawOrders(GameSim sim, float unit)
        {
            float cell = 5.6f * unit, gap = 0.6f * unit, x0 = 2f * unit, y = 2f * unit;
            int count = sim.Tuning.Orders(sim.State.Shift.Number);
            bool quick = sim.State.TypewriterLevel >= 2 && Session.Local?.Typing == true && Session.Local.Panel == SimPanel.Invoice &&
                UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() != true;
            for (int lane = 0; lane < WorkMap.Lanes; lane++, y += cell + gap)
            {
                var truck = sim.Trucks.At(lane);
                if (truck == null || truck.Stage == TruckStage.Left) continue;
                if (sim.State.Shift.Phase == ShiftPhase.Working && sim.Trucks.Soon(truck))
                {
                    // 곧 떠난다: 줄 뒤의 빨간 띠가 남은 시간만큼 짧아진다. 숫자는 쓰지 않는다(P-262)
                    float wide = 4f * unit + count * (cell + gap) + gap, left = Mathf.Clamp01(truck.TimeLeft / Mathf.Max(0.1f, sim.Tuning.TruckSoonSeconds));
                    Fill(new Rect(x0 - 0.3f * unit, y - 0.3f * unit, wide * left, cell + 0.6f * unit), new Color(1f, 0.28f, 0.2f, 0.95f));
                }
                Fill(new Rect(x0, y, 4f * unit, cell), new Color(0.98f, 0.8f, 0.25f, 0.95f));
                Text(new Rect(x0, y, 4f * unit, cell), (lane + 1).ToString(), 4f * unit, new Color(0.14f, 0.15f, 0.17f), false);
                float x = x0 + 4f * unit + gap;
                int drawn = 0;
                foreach (var order in sim.State.Orders)
                {
                    if (order.Truck != truck.Serial || drawn >= count) continue;
                    var rect = new Rect(x + drawn++ * (cell + gap), y, cell, cell);
                    if (quick && order.Stage == OrderStage.Waiting && rect.Contains(Event.current.mousePosition))
                    {
                        Fill(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), UiKit.Tape);
                        if (UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true)
                            Session.GetComponent<InvoiceTyping>()?.FillOrder(order, lane + 1);
                    }
                    float alpha = order.Stage == OrderStage.Waiting ? 1f : 0.3f;
                    var tint = (Color)GoodsModel.Tint(order.Kind);
                    Fill(rect, order.Golden ? new Color(1f, 0.78f, 0.12f, 1f) : new Color(0f, 0f, 0f, 0.45f));   // 황금 주문은 금색 테두리(P-267)
                    Fill(new Rect(rect.x + 0.4f * unit, rect.y + 0.4f * unit, cell - 0.8f * unit, cell - 0.8f * unit), new Color(tint.r, tint.g, tint.b, alpha));
                    bool light = tint.grayscale > 0.6f;
                    if (order.Stage == OrderStage.Loaded) Text(rect, "✓", 4.4f * unit, new Color(0.45f, 1f, 0.5f));
                    else Text(rect, GoodsModel.Name(order.Kind), 1.9f * unit, light ? new Color(0.1f, 0.1f, 0.12f, Mathf.Max(0.5f, alpha)) : new Color(1f, 1f, 1f, Mathf.Max(0.5f, alpha)), false);
                    if (!sim.Orders.Papered(order)) continue;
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

        // 하려던 일이 안 된 까닭을 2.2초 동안 보인다. 송장 입력 창이 열려 있어도 그 위에 보인다. 같은 까닭이 다시 오면 처음부터 다시 흔들린다.
        private void DrawFail(float unit)
        {
            foreach (var e in Session.FrameEvents)
            {
                if (e.Type != SimEventType.ActionFailed || e.PlayerId != Session.LocalPlayerId) continue;
                _fail = FailText.Of((FailReason)Mathf.RoundToInt(e.Amount));
                _failAt = Time.time;
            }
            float age = Time.time - _failAt;
            if (_fail == null || age >= _failSeconds) return;
            float alpha = Mathf.Clamp01((_failSeconds - age) * 3f), size = 2.7f * unit;
            float shake = GameSettings.Calm ? 0f : Mathf.Sin(age * 60f) * Mathf.Clamp01(1f - age / 0.3f) * 1.2f * unit;
            float wide = Mathf.Min(Screen.width * 0.94f, _fail.Length * size * 0.92f + 5f * unit), high = 5.6f * unit;
            var rect = new Rect(Screen.width * 0.5f - wide * 0.5f + shake, Screen.height * 0.27f, wide, high);
            Fill(rect, new Color(0.13f, 0.1f, 0.1f, 0.82f * alpha));
            Fill(new Rect(rect.x, rect.y, 0.8f * unit, high), new Color(0.93f, 0.33f, 0.22f, alpha));
            Text(rect, _fail, size, new Color(1f, 0.93f, 0.86f, alpha));
        }

        private const float _failSeconds = 2.2f;
        private string _fail;
        private float _failAt = -10f;

        // 조끼 주머니에 든 것. 캔은 모두 같은 그림이고(SYS-10 10번), 사물함에서 나온 것은 이름을 적는다.
        private void DrawPocket(SimThing thing, float unit, int order)
        {
            float size = 9f * unit;
            var rect = new Rect(Screen.width - size - 2.5f * unit - order * (size + unit), Screen.height - size - 2.5f * unit, size, size);
            Fill(rect, new Color(0f, 0f, 0f, 0.45f));
            if (thing != null && thing.Type == ThingType.Loot)
            {
                Text(new Rect(rect.x, rect.y + 1f * unit, size, 5f * unit), LootModel.Name(thing.Loot).Replace(' ', '\n'), 1.7f * unit, Color.white);
                Text(new Rect(rect.x, rect.yMax - 2.6f * unit, size, 2.4f * unit), order == 0 ? "Q" : "", 2f * unit, new Color(1f, 0.9f, 0.55f));
                return;
            }
            var can = new Rect(rect.x + 3f * unit, rect.y + 1.4f * unit, 3f * unit, 5f * unit);
            Fill(can, new Color(0.8f, 0.83f, 0.86f));
            Fill(new Rect(can.x, can.y + 0.9f * unit, can.width, 3.2f * unit), new Color(0.84f, 0.25f, 0.31f));
            Text(new Rect(rect.x, rect.yMax - 2.6f * unit, size, 2.4f * unit), order == 0 ? "Q" : "", 2f * unit, new Color(1f, 0.9f, 0.55f));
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

        // 송장 붙이기의 타이밍 바(P-236): 위가 게이지, 아래가 바늘이 오가는 바. 초록이 성공 구역이다.
        // 맞힐 때마다 게이지가 차오르는 것을 보인다. 마지막에 맞혀 다 붙인 뒤에도 끝까지 차는 것을 잠깐 보이고 닫는다.
        private void DrawLabelBar(SimPlayer me, float unit)
        {
            bool done = me.LabelBox < 0;
            float goal = done ? 1f : Mathf.Clamp01(me.LabelGauge / 100f);
            if (!done)
            {
                if (_gaugeBox != me.LabelBox || goal < _gauge) _gauge = goal;   // 새로 시작했거나 줄어든다
                _gaugeBox = me.LabelBox;
                _needle = Session.Needle(me);
            }
            else _gaugeBox = -1;
            _gauge = Mathf.MoveTowards(_gauge, goal, Time.deltaTime * 1.4f);
            foreach (var e in Session.FrameEvents)
            {
                if (e.PlayerId != me.Id || (e.Type != SimEventType.LabelHit && e.Type != SimEventType.LabelMissed)) continue;
                _tapGood = e.Type == SimEventType.LabelHit;
                _tapAt = Time.time;
            }
            float wide = 52f * unit, high = 4.4f * unit, x = Screen.width * 0.5f - wide * 0.5f, y = Screen.height * 0.62f, flash = Mathf.Clamp01(1f - (Time.time - _tapAt) / 0.22f);
            if (flash > 0f && !_tapGood && !GameSettings.Calm) x += Mathf.Sin(Time.time * 80f) * flash * unit;
            Fill(new Rect(x - unit, y - 4.4f * unit, wide + 2f * unit, high + 5.4f * unit), new Color(0.17f, 0.16f, 0.17f, 0.82f));
            float gauge = _gauge;
            Fill(new Rect(x, y - 3.4f * unit, wide, 2f * unit), new Color(1f, 1f, 1f, 0.16f));
            Fill(new Rect(x, y - 3.4f * unit, wide * gauge, 2f * unit), Color.Lerp(done ? new Color(0.25f, 0.72f, 0.36f) : gauge < 0.2f ? new Color(0.95f, 0.3f, 0.2f) : new Color(0.96f, 0.51f, 0.16f), Color.white, _tapGood ? flash : 0f));
            for (int i = 1; i < 4; i++) Fill(new Rect(x + wide * i * 0.25f - 1f, y - 3.4f * unit, 2f, 2f * unit), new Color(0f, 0f, 0f, 0.35f));
            Fill(new Rect(x, y, wide, high), new Color(0.98f, 0.96f, 0.9f));
            Fill(new Rect(x + wide * me.LabelZone, y, wide * me.LabelWide, high), Color.Lerp(new Color(0.25f, 0.72f, 0.36f), Color.white, _tapGood ? flash * 0.7f : 0f));
            Fill(new Rect(x + wide * _needle - 0.45f * unit, y - 0.7f * unit, 0.9f * unit, high + 1.4f * unit), flash > 0f && !_tapGood ? new Color(0.9f, 0.2f, 0.15f) : new Color(0.14f, 0.14f, 0.16f));
            if (!done) Text(new Rect(x, y + high + 1.4f * unit, wide, 3.4f * unit), "마우스 왼쪽  초록에서 누르기   ·   E  그만하기", 2.1f * unit, new Color(1f, 0.9f, 0.55f));
        }

        private const float _labeledSeconds = 0.6f;
        private float _labeledAt = -10f, _gauge, _needle;
        private int _gaugeBox = -1;
        private bool _tapGood;
        private float _tapAt = -10f;

        // 지게차나 버스에서 누를 키. Shift는 박힌 차가 있으면 털기, 없으면 포크 내리기다.
        private static string DriveKeys(GameSim sim, SimPlayer me)
        {
            if (me.BusSeat > 0) return "E  내리기";
            string forks = me.BusSeat >= 0 ? "" : "Space  포크 올리기   ·   " + (sim.Forklifts.Load() > 0 ? "Shift  차 털기   ·   " : sim.State.Forklift.Height > 0f ? "Shift  포크 내리기   ·   " : "");
            return "W S  앞뒤로   ·   A D  돌기   ·   " + forks + "E  내리기";
        }

        private void DrawAim(GameSim sim, float unit)
        {
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f, dot = Mathf.Max(3f, 0.6f * unit);
            Fill(new Rect(cx - dot * 0.5f - 1f, cy - dot * 0.5f - 1f, dot + 2f, dot + 2f), new Color(0f, 0f, 0f, 0.5f));
            Fill(new Rect(cx - dot * 0.5f, cy - dot * 0.5f, dot, dot), Color.white);

            DrawCharge(Session.ThrowCharge, cx, cy, unit);
            var me = Session.Local;
            if (me != null && me.Driving && me.Cargo < 0) Text(new Rect(cx - 40f * unit, Screen.height - 9f * unit, 80f * unit, 3.4f * unit), DriveKeys(sim, me), 2.1f * unit, new Color(1f, 0.9f, 0.55f));
            if (me == null || SlapSystem.Helpless(me) || me.Drinking > 0f) return;
            var eye = Session.Player.CameraPivot.position;
            var look = Session.Player.CameraPivot.forward;
            var held = sim.Hands.Held(me);
            var hit = sim.Aim.Find(eye, look, held, sim.Tuning.Reach);
            var named = held ?? (hit.Kind == AimKind.Thing ? sim.Thing(hit.Thing) : sim.Aim.Named(eye, look, sim.Tuning.NameReach));
            if (hit.Kind == AimKind.Label || hit.Kind == AimKind.Loot) named = sim.Thing(hit.Thing);
            bool buried = held == null && hit.Kind == AimKind.Thing && named?.Buried == true;
            bool digging = buried && me.DigThing == named.Id;
            if (!digging && named != null && named.Type != ThingType.Can) Text(new Rect(cx - 30f * unit, cy + 3f * unit, 60f * unit, 4f * unit), NameOf(sim, named), 2.5f * unit, Color.white);
            string key = me.Eating > 0f || digging ? null : buried ? "마우스 왼쪽  꾹 눌러 파헤치기" : KeyOf(sim, hit, held, me);
            bool ready = held == null || held.Type == ThingType.Crowbar;
            if (ready && (hit.Kind == AimKind.None || hit.Kind == AimKind.Cigar) && sim.Rail.InReach(me.Position, me.YawDeg, held == null ? sim.Tuning.SlapReach : sim.Tuning.CrowbarReach)) key = "마우스 왼쪽  때려서 고치기   ·   물건을 던져도 돼요";
            if (key != null) Text(new Rect(cx - 30f * unit, cy + 7f * unit, 60f * unit, 3.4f * unit), key, 2.1f * unit, new Color(1f, 0.9f, 0.55f));
            // 파낸 양은 물건에 남으므로 잠깐 손을 떼거나 다른 햄스터가 도와줘도 같은 진행도를 보인다.
            if (buried || me.CardHold > 0f || me.PryHold > 0f || me.Eating > 0f)
            {
                float wide = 14f * unit;
                float done = Mathf.Clamp01(buried ? 1f - named.Cover :
                    me.Eating > 0f ? 1f - me.Eating / sim.Tuning.EatSeconds :
                    me.PryHold > 0f ? me.PryHold / (me.PryLocker == BarnSystem.Door ? sim.Tuning.BarnPrySeconds : sim.Tuning.PrySeconds) :
                    me.CardHold / sim.Tuning.CardSeconds);
                float y = cy + (buried ? -6f : 11f) * unit;
                Fill(new Rect(cx - wide * 0.5f, y, wide, unit), new Color(0f, 0f, 0f, 0.5f));
                Fill(new Rect(cx - wide * 0.5f, y, wide * done, unit), new Color(1f, 0.85f, 0.3f));
            }
        }

        private static string NameOf(GameSim sim, SimThing thing)
        {
            if (thing.Buried) return "톱밥에 묻힌 물건";
            if (thing.Type == ThingType.Crowbar) return "빠루";
            if (thing.Type == ThingType.Tray) return "점심 식판";
            if (thing.Type == ThingType.Loot) return LootModel.Name(thing.Loot);
            if (thing.Type == ThingType.Sack) return "해바라기씨 자루";
            if (thing.Foreign) return "다른 센터 상자";
            if (thing.Type == ThingType.Carton) return thing.Loose ? $"접힌 박스 {thing.Count}장" : "박스 묶음";
            if (thing.Type == ThingType.PaperPack) return "인쇄 종이";
            if (thing.Type == ThingType.Wrap) return "뽁뽁이";
            if (thing.Type == ThingType.Invoice) return InvoiceName(sim, thing);
            string name = GoodsModel.Name(thing.Kind);
            if (thing.Place == ThingPlace.Held)
                foreach (var p in sim.State.Players) if (p.Held == thing.Id && p.Papers.Count > 0) name += $"   외 {p.Papers.Count}개";
            if (thing.Type == ThingType.Box && thing.Wrapped) name += " + 뽁뽁이";
            int number = thing.Order >= 0 ? thing.Number : 0;
            return number > 0 ? $"{name}  ·  {number}번" : name;
        }

        // 송장에는 친 그대로 보인다. 오타도 여기서 알아볼 수 있다.
        private static string InvoiceName(GameSim sim, SimThing paper)
        {
            string name = (string.IsNullOrEmpty(paper.Text) ? "(이름 없음)" : paper.Text) + "  ·  " + (paper.Number > 0 ? paper.Number + "번" : "(번호 없음)");
            int more = 0;
            foreach (var p in sim.State.Players) if (p.Held == paper.Id) more = p.Papers.Count;
            return more > 0 ? $"{name}   외 {more}장" : name;
        }

        private static string TableKey(GameSim sim, AimHit hit, SimThing held, SimPlayer me)
        {
            if (held == null) return null;
            var labeled = sim.Pack.BoxAt(hit.Lane);
            if (labeled != null && labeled.Order >= 0 && sim.Hands.CanAdd(me, held, labeled)) return "E  함께 들기";
            var why = sim.Pack.Why(held, hit.Lane);
            if (why == FailReason.CartonTied) return "마우스 왼쪽  묶음 풀기";
            if (why != FailReason.None) return FailText.Of(why);
            switch (held.Type)
            {
                case ThingType.Goods: return "E  박스에 넣기";
                case ThingType.Carton: return "E  박스 한 장 놓기";
                case ThingType.Wrap: return "E  뽁뽁이 넣기";
                default: return "E  테이블에 올리기";
            }
        }

        private static string PileKey(SimThing held, ThingType type, string name) => held == null ? "E  " + name + " 집기" : held.Type == type ? "E  도로 놓기" : null;

        private static string PrinterKey(GameSim sim, SimThing held, SimPlayer me)
        {
            if (sim.State.Shift.Phase == ShiftPhase.Break) return "E  인쇄기 업그레이드";
            if (held != null && held.Type == ThingType.PaperPack) return sim.State.Sheets > 0 ? "아직 종이가 남았어요" : "E  종이 넣기";
            if (sim.Printer.Clerk != null) return "햄스터가 쓰는 중   ·   때리면 비켜요";
            foreach (var p in sim.State.Players) if (p != me && p.Typing && p.Panel == SimPanel.Invoice) return "친구가 쓰는 중";
            return sim.State.Sheets > 0 ? "E  송장 쓰기" : "E  송장 쓰기   ·   종이가 떨어졌어요";
        }

        private static string KeyOf(GameSim sim, AimHit hit, SimThing held, SimPlayer me)
        {
            switch (hit.Kind)
            {
                case AimKind.Thing: return "E  집기";
                case AimKind.Printer:
                    int ready = sim.Printer.HangingCount;
                    if (ready == 0) return sim.Printer.Printing == null ? "출력된 송장이 없어요" : $"인쇄 중  {sim.Printer.Progress:P0}";
                    int take = Mathf.Min(ready, sim.Hands.FreePaperSlots(me, held));
                    if (take == 0) return "손이 가득 찼어요";
                    return take > 1 ? $"E  송장 {take}장 집기" : "E  송장 집기";
                case AimKind.Magazine: return sim.State.Sheets > 0 ? $"용지 {sim.State.Sheets} / {sim.Printer.SheetCapacity}장" : "인쇄 종이 묶음을 가져오세요";
                case AimKind.Terminal: return PrinterKey(sim, held, me);
                case AimKind.Upgrade: return hit.Lane == (int)SimPanel.Scanner ? "E  검수기 업그레이드" : hit.Lane == (int)SimPanel.Table ? "E  포장 테이블 업그레이드" : "E  강화 컴퓨터 켜기";
                case AimKind.Table: return TableKey(sim, hit, held, me);
                case AimKind.CartonPile: return PileKey(held, ThingType.Carton, "박스 묶음");
                case AimKind.PaperPile: return PileKey(held, ThingType.PaperPack, "인쇄 종이");
                case AimKind.WrapPile: return PileKey(held, ThingType.Wrap, "뽁뽁이");
                case AimKind.Trash: return "E  송장 버리기";
                case AimKind.RailIn: return sim.Rail.Broken ? "고장! 빈손으로 때려야 해요   ·   E  내려놓기" : "E  레일에 올리기";
                case AimKind.Label: return "E  송장 붙이기";
                case AimKind.Truck: return held.Foreign ? "E  옮겨 놓기   ·   마우스 오른쪽  던지기" : held.Type == ThingType.Box ? "E  싣기   ·   마우스 오른쪽  던지기(누르고 있으면 멀리)" : "E  싣기";
                case AimKind.Card: return !me.Carded ? "E  누르고 있기" : me.Id == 0 ? "E  한 번 더 누르고 있으면 모두 시작" : null;
                case AimKind.Vendor: return sim.State.Vendors[hit.Lane].Wait > 0f ? null : "E  뽑기";
                case AimKind.Cigar: return me.Cigar > 0f ? null : "E  담배 뺏기";
                case AimKind.Boss: return me.Cigar > 0f ? null : "E  담배 뺏기";
                case AimKind.Feed:
                    var why = sim.Barn.Why(sim.State.Workers[hit.Lane]);
                    return why == FailReason.None ? "E  먹이기" : FailText.Of(why);
                case AimKind.Barn:
                case AimKind.Locker: return held != null ? "E  누르고 있기" : "빠루가 있어야 열려요";
                case AimKind.Bus: return held != null && held.Type == ThingType.Sack ? "E  자루 싣기" : sim.State.Shift.Loaded ? "E  버스 타기" : "해바라기씨 자루를 먼저 실어야 해요";
                case AimKind.Forklift: return sim.State.Forklift.Driver >= 0 ? "친구가 타고 있어요" : "E  지게차 타기";
                case AimKind.BusCab: return sim.Buses.At(0) == null ? "E  버스 운전하기" : "E  버스 타기";
                case AimKind.Counter: return "E  식판 받기";
                case AimKind.Meal: return "E  식판 뺏기";
                case AimKind.Loot: return held != null && !sim.Hands.PocketRoom(me) && sim.Thing(hit.Thing)?.Loot != LootKind.Sneakers ? null : "E  꺼내기";
                default:
                    if (held == null) return null;
                    if (held.Foreign) return "트럭 안에서만 옮길 수 있음";
                    if (held.Type == ThingType.Crowbar) return "마우스 왼쪽  휘두르기   ·   E  내려놓기";
                    if (BarnSystem.IsSeed(held)) return "Q  주머니   ·   E  내려놓기";
                    if (held.Type == ThingType.Loot) return "Q  주머니   ·   마우스 오른쪽  던지기   ·   E  내려놓기";
                    if (held.Type == ThingType.Tray) return "마우스 왼쪽  먹기   ·   마우스 오른쪽  던지기   ·   E  내려놓기";
                    if (held.Type == ThingType.Can) return "마우스 왼쪽  마시기   ·   Q  주머니   ·   E  내려놓기";
                    if (held.Type == ThingType.Invoice) return "E  내려놓기   ·   마우스 오른쪽  던지기";
                    if (held.Type == ThingType.Carton) return held.Loose ? "E  내려놓기   ·   마우스 오른쪽  던지기" : "마우스 왼쪽  묶음 풀기   ·   E  내려놓기";
                    if (GoodsRules.Breaks(held)) return "E  내려놓기   ·   취급 주의! 던지면 깨질 수 있어요";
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
