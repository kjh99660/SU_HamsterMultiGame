using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Scripts
{
    // 송장 입력 화면(P-225). 송장 기계에 E를 누르면 열리고, 기다리는 송장의 글을 그대로 치고 Enter를 누르면 송장이 나온다.
    // 열고 닫는 것은 판의 SimPlayer.Typing을 따른다. 맞거나 밀려나면 판이 닫는다. 친 글은 내 화면에만 있고, 다 맞으면 주문 번호만 보낸다.
    public sealed class InvoiceTyping : MonoBehaviour
    {
        public GameSession Session;

        private const int _limit = 40;          // 칠 수 있는 낱자 수
        private const int _lines = 5;           // 트럭 하나에 보이는 줄

        private UiKit _kit;
        private UiGroup _group;
        private Text _target, _typedText, _speed;
        private readonly Text[] _waiting = new Text[WorkMap.Lanes];   // 트럭마다 한 칸
        private RectTransform _paper;
        private readonly List<char> _typed = new List<char>();
        private readonly List<SimOrder> _orders = new List<SimOrder>();
        private readonly Dictionary<int, float> _sent = new Dictionary<int, float>();   // 보냈지만 아직 판에 반영되지 않은 주문
        private int _current = -1;              // 지금 치는 주문
        private Keyboard _keyboard;
        private bool _open, _armed, _leaving, _release;
        private float _leftAt, _shake, _eraseAt;
        private int _hiddenFrame, _submitFrame = -1;
        private int _good, _total;
        private float _busy;                    // 글을 치고 있던 초

        private void Start()
        {
            _kit = new UiKit { Sound = new UiSound(gameObject) };
            var canvas = UiKit.Canvas(transform, "Invoice typing", 8).transform;
            _paper = UiKit.Sheet(canvas, "송장 입력", Vector2.one * 0.5f, new Vector2(0f, -60f), new Vector2(980f, 600f));
            _target = UiKit.Text(_paper, "", new Vector2(50f, -84f), new Vector2(880f, 90f), 56, UiKit.Ink);
            var field = UiKit.Box(_paper, "Field", new Vector2(0f, 1f), new Vector2(50f, -182f), new Vector2(880f, 96f));
            UiKit.Paint(field, UiKit.Ink, UiKit.Round);
            UiKit.Paint(UiKit.Fill(field, "Paper", 3f), Color.white, UiKit.Round);
            _typedText = UiKit.Write(UiKit.Fill(field, "Typed", 20f), "", 50, UiKit.Ink);
            _typedText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _speed = UiKit.Text(_paper, "", new Vector2(50f, -286f), new Vector2(880f, 40f), 24, UiKit.TapeDark, TextAnchor.MiddleRight);
            for (int i = 0; i < _waiting.Length; i++)
            {
                _waiting[i] = UiKit.Text(_paper, "", new Vector2(50f + i * 298f, -334f), new Vector2(290f, 200f), 25, UiKit.Soft, TextAnchor.UpperLeft, false);
                _waiting[i].supportRichText = true;
            }
            UiKit.Text(_paper, "Enter  송장 뽑기     ·     Esc  그만하기", new Vector2(50f, -546f), new Vector2(880f, 34f), 21, UiKit.Soft, TextAnchor.MiddleCenter, false);
            _target.supportRichText = true;
            _group = new UiGroup(_paper, new Vector2(0f, -60f));
        }

        private void OnDestroy() => Unhook();

        private void Update()
        {
            if (_group == null || Session == null) return;
            var player = Session.Player;
            // 닫은 다음 프레임에 조작을 돌려준다. 닫은 Esc로 메뉴까지 열리지 않게 한다(에디터는 Esc를 누르면 마우스를 스스로 푼다).
            if (_release && Time.frameCount > _hiddenFrame)
            {
                _release = false;
                if (player != null)
                {
                    if (Session.Mode == SessionMode.Playing && !player.CursorLocked) player.Lock();
                    player.Typing = false;
                }
            }
            var me = Session.Local;
            bool wanted = Session.Mode == SessionMode.Playing && me != null && me.Typing;
            if (!wanted || Time.unscaledTime - _leftAt > 1.5f) _leaving = false;
            if (_open && !wanted) Hide();
            else if (!_open && wanted && !_leaving && !_release && player != null && !Session.MenuOpen) Show(player);
            if (_open) Type();
            _group.Update(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        // ---------- 열고 닫기 ----------

        private void Show(PlayerController player)
        {
            _keyboard = Keyboard.current;
            if (_keyboard == null) return;
            _open = true;
            _armed = false;
            player.Typing = true;
            _typed.Clear();
            _sent.Clear();
            _current = -1;
            _submitFrame = -1;
            _good = _total = 0;
            _busy = _shake = 0f;
            _keyboard.SetIMEEnabled(false);   // 한글은 Hangul이 엮는다
            _keyboard.onTextInput += Hear;
            _group.Set(true);
            Draw();
        }

        private void Hide()
        {
            if (!_open) return;
            _open = false;
            Unhook();
            _group.Set(false);
            _release = true;
            _hiddenFrame = Time.frameCount;
        }

        private void Unhook()
        {
            if (_keyboard != null) _keyboard.onTextInput -= Hear;
            _keyboard = null;
        }

        private void Leave()
        {
            Session.Enqueue(SimCommand.Action(Session.LocalPlayerId, GameSim.TypeEndAction));
            _leaving = true;
            _leftAt = Time.unscaledTime;
            Hide();
        }

        // ---------- 치기 ----------

        // 글자 하나가 들어왔다. 한글 입력기가 켜져 있어 다 엮인 글자가 와도 낱자로 풀어 쓴다.
        private void Hear(char c)
        {
            if (!_open || !_armed || char.IsControl(c)) return;
            if (c == ' ')
            {
                if (_typed.Count > 0 && _typed.Count < _limit) _typed.Add(c);
                return;
            }
            if (_typed.Count >= _limit) return;
            var keyboard = _keyboard;
            bool shift = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            int before = _typed.Count;
            Hangul.AddKeys(Hangul.FromKey(c, shift), _typed);
            PickCurrent();
            var order = Find(_current);
            bool right = order != null && Matched(order) == Count(_typed);
            _total += _typed.Count - before;
            if (right) _good += _typed.Count - before;
            _kit.Sound.Tick();
        }

        private void Type()
        {
            var keyboard = _keyboard;
            if (!_armed) _armed = !keyboard.eKey.isPressed;   // 기계를 연 E는 글자가 아니다
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Leave();
                return;
            }
            if (_typed.Count > 0) _busy += Time.unscaledDeltaTime;
            if (keyboard.backspaceKey.wasPressedThisFrame) Erase(0.4f);
            else if (keyboard.backspaceKey.isPressed && Time.unscaledTime >= _eraseAt) Erase(0.045f);
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) _submitFrame = Time.frameCount + 1;   // 마지막 글자가 같은 프레임에 늦게 올 수 있다
            Collect();
            PickCurrent();
            if (_submitFrame >= 0 && Time.frameCount >= _submitFrame)
            {
                _submitFrame = -1;
                Submit();
                if (!_open) return;
            }
            Draw();
        }

        private void Erase(float next)
        {
            _eraseAt = Time.unscaledTime + next;
            if (_typed.Count == 0) return;
            _typed.RemoveAt(_typed.Count - 1);
            _kit.Sound.Tick();
        }

        private void Submit()
        {
            if (Count(_typed) == 0)
            {
                Leave();   // 빈 칸에서 Enter
                return;
            }
            var order = Find(_current);
            if (order == null || Matched(order) != Count(_typed) || Count(_typed) != Hangul.Keys(Line(order)).Count)
            {
                _shake = 0.35f;
                _kit.Sound.Tap();
                return;
            }
            Session.Enqueue(SimCommand.Action(Session.LocalPlayerId, GameSim.PrintKey(order.Id)));
            _sent[order.Id] = Time.unscaledTime;
            _typed.Clear();
            _kit.Sound.Stamp();
            Collect();
            PickCurrent();
        }

        // ---------- 기다리는 송장 ----------

        private void Collect()
        {
            _orders.Clear();
            foreach (var order in Session.Sim.State.Orders)
            {
                if (order.Stage != OrderStage.Requested) continue;
                if (_sent.TryGetValue(order.Id, out float at) && Time.unscaledTime - at < 2f) continue;
                if (Session.Sim.Orders.TruckNumber(order.Id) > 0) _orders.Add(order);
            }
        }

        private SimOrder Find(int id)
        {
            foreach (var order in _orders) if (order.Id == id) return order;
            return null;
        }

        private string Line(SimOrder order) => $"{Session.Sim.Orders.TruckNumber(order.Id)}번 트럭 {GoodsModel.Name(order.Kind)}";

        // 친 글과 가장 많이 맞는 줄을 고른다. 같으면 치던 줄, 그다음은 먼저 온 줄이다.
        private void PickCurrent()
        {
            int best = -1;
            float most = -1f;
            foreach (var order in _orders)
            {
                float score = Matched(order) + (order.Id == _current ? 0.5f : 0f);
                if (score <= most) continue;
                most = score;
                best = order.Id;
            }
            _current = best;
        }

        private static int Count(List<char> keys)
        {
            int count = 0;
            foreach (char c in keys) if (c != ' ') count++;
            return count;
        }

        // 처음부터 이어서 맞은 낱자의 수. 띄어쓰기는 보지 않는다.
        private int Matched(SimOrder order)
        {
            var want = Hangul.Keys(Line(order));
            int at = 0;
            foreach (char c in _typed)
            {
                if (c == ' ') continue;
                if (at >= want.Count || want[at] != c) break;
                at++;
            }
            return at;
        }

        // ---------- 그리기 ----------

        private void Draw()
        {
            _shake = Mathf.Max(0f, _shake - Time.unscaledDeltaTime);
            var order = Find(_current);
            int matched = order != null ? Matched(order) : 0, count = Count(_typed);
            bool wrong = count > matched;
            if (order == null) _target.text = "<color=#80725F>기다리는 송장이 없습니다</color>";
            else
            {
                // 다 친 글자는 초록
                var text = new StringBuilder();
                var keys = new List<char>();
                int left = matched;
                foreach (char c in Line(order))
                {
                    if (c == ' ')
                    {
                        text.Append(c);
                        continue;
                    }
                    keys.Clear();
                    Hangul.AddKeys(c, keys);
                    bool done = left >= keys.Count;
                    left = done ? left - keys.Count : 0;
                    if (done) text.Append("<color=#3C9654>").Append(c).Append("</color>");
                    else text.Append(c);
                }
                _target.text = text.ToString();
            }
            _typedText.text = Hangul.Compose(_typed) + (Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f ? "|" : "");
            _typedText.color = wrong ? UiKit.Bad : UiKit.Ink;
            _typedText.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 70f) * 26f * _shake, 0f);
            _speed.text = _total == 0 || _busy < 0.5f ? "" : $"{Mathf.RoundToInt(_good * 60f / _busy)}타     정확도 {Mathf.RoundToInt(_good * 100f / _total)}%";
            for (int lane = 0; lane < _waiting.Length; lane++)
            {
                var list = new StringBuilder();
                int shown = 0;
                foreach (var other in _orders)
                {
                    if (Session.Sim.Orders.TruckNumber(other.Id) != lane + 1 || shown++ >= _lines) continue;
                    bool now = other.Id == _current;
                    list.Append(now ? "<color=#CE5C16><b>▶ " : "    ").Append(Line(other)).Append(now ? "</b></color>\n" : "\n");
                }
                _waiting[lane].text = list.ToString();
            }
        }
    }
}
