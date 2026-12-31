using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Scripts
{
    // 송장 입력 창(P-229, P-230, P-239). 트럭 번호와 물건 이름을 치고, 옆 칸의 물건 그림을 끌어다 그림 칸에 놓고 뽑는다.
    // 직접 입력, 그림으로 이름 입력, 주문 클릭으로 전체 입력. 틀리거나 비어 있어도 그대로 인쇄된다.
    // 열고 닫는 것은 판의 SimPlayer.Typing을 따른다. 맞거나 밀려나면 판이 닫는다. 치던 것은 내 화면에만 있고, 뽑을 때 명령으로 보낸다.
    // 모양은 '주황 테이프' 디자인이다: 맨 위 주황 띠에 햄스터 얼굴과 회사 이름, 왼쪽에 번호·바코드·이름, 오른쪽에 테이프로 붙인 그림.
    public sealed class InvoiceTyping : MonoBehaviour
    {
        public GameSession Session;

        private const string _company = "털뭉치 익스프레스";
        private const float _picture = 250f;

        private UiKit _kit;
        private UiGroup _group, _upgrades;
        private Text _numberText, _nameText, _stockText, _tip, _printText, _balance;
        private Button _print;
        private Image _numberEdge, _nameEdge, _pictureEdge;
        private RectTransform _slot, _label;
        private GameObject _hint;
        private Transform _canvas;
        private RectTransform _carried, _placed;
        private readonly List<Image> _sheets = new List<Image>();
        private readonly List<UpgradeRow> _rows = new List<UpgradeRow>();
        private int _kind = -1;                 // 붙인 그림. 없으면 -1
        private string _number = "";
        private readonly List<char> _name = new List<char>();
        private bool _naming;                   // 이름 칸을 치고 있다. 아니면 번호 칸이다
        private Keyboard _keyboard;
        private bool _open, _armed, _leaving, _release;
        private float _leftAt, _shake, _eraseAt;
        private int _hiddenFrame, _submitFrame = -1, _orderFrame = -1;
        private int _shownSeeds = -1, _shownSheets = -1, _shownCapacity = -1;
        private float _sentAt = -1f;

        // ---------- 만들기 ----------

        private void Start()
        {
            _kit = new UiKit { Sound = new UiSound(gameObject) };
            _canvas = UiKit.Canvas(transform, "Invoice typing", 8).transform;
            var root = UiKit.Box(_canvas, "Printer window", Vector2.one * 0.5f, new Vector2(70f, -30f), new Vector2(1180f, 660f));
            BuildLabel(root);
            BuildGoods(root);
            _group = new UiGroup(root, new Vector2(0f, -60f));
            BuildUpgrades();
        }

        private static RectTransform Paper(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var root = UiKit.Box(parent, name, new Vector2(0f, 1f), at, size);
            var shadow = UiKit.Fill(root, "Shadow", -26f);
            shadow.anchoredPosition += new Vector2(0f, -10f);
            UiKit.Paint(shadow, new Color(0f, 0f, 0f, 0.5f), UiKit.Shadow);
            UiKit.Paint(UiKit.Fill(root, "Paper"), UiKit.Paper, UiKit.Round, true);
            return root;
        }

        private void BuildLabel(Transform root)
        {
            _label = Paper(root, "Invoice", Vector2.zero, new Vector2(840f, 660f));
            var band = UiKit.Box(_label, "Band", new Vector2(0f, 1f), Vector2.zero, new Vector2(840f, 104f));
            UiKit.Paint(band, UiKit.Tape, UiKit.Round);
            UiKit.Paint(UiKit.Box(_label, "Band edge", new Vector2(0f, 1f), new Vector2(0f, -80f), new Vector2(840f, 24f)), UiKit.Tape);
            UiKit.Paint(UiKit.Box(_label, "Band line", new Vector2(0f, 1f), new Vector2(0f, -104f), new Vector2(840f, 5f)), UiKit.TapeDark);
            Face(band, new Vector2(62f, 0f));
            UiKit.Write(UiKit.Box(band, "Company", new Vector2(0f, 0.5f), new Vector2(126f, 0f), new Vector2(520f, 80f)), _company, 46, Color.white);
            UiKit.Barcode(band, new Vector2(1f, 0.5f), new Vector2(-34f, 0f), 130f, 46f, 17, new Color(1f, 1f, 1f, 0.8f));

            // 왼쪽: 트럭 번호, 바코드, 물건 이름
            UiKit.Text(_label, "트럭 번호", new Vector2(44f, -128f), new Vector2(300f, 34f), 24, UiKit.Soft);
            var number = Field("Number", new Vector2(44f, -166f), new Vector2(230f, 170f), () => Focus(false), out _numberEdge);
            _numberText = UiKit.Write(UiKit.Fill(number, "Typed"), "", 118, UiKit.Ink, TextAnchor.MiddleCenter);
            UiKit.Barcode(_label, new Vector2(0f, 1f), new Vector2(302f, -186f), 150f, 128f, 41, UiKit.Ink);
            UiKit.Text(_label, "물건 이름", new Vector2(44f, -356f), new Vector2(300f, 34f), 24, UiKit.Soft);
            var name = Field("Name", new Vector2(44f, -394f), new Vector2(410f, 104f), () => Focus(true), out _nameEdge);
            _nameText = UiKit.Write(UiKit.Fill(name, "Typed", 18f), "", 54, UiKit.Ink);
            _nameText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 오른쪽: 테이프로 붙이는 그림 칸
            _slot = UiKit.Box(_label, "Picture", new Vector2(0f, 1f), new Vector2(500f, -160f), Vector2.one * (_picture + 46f));
            _pictureEdge = UiKit.Paint(_slot, UiKit.PaperDark, UiKit.Round, true);
            UiKit.Paint(UiKit.Fill(_slot, "Inside", 6f), Color.white, UiKit.Round);
            var hint = UiKit.Fill(_slot, "Hint");
            UiKit.Write(hint, "물건 그림", 30, UiKit.PaperDark, TextAnchor.MiddleCenter);
            _hint = hint.gameObject;
            _slot.gameObject.AddComponent<UiCarry>().Clicked = () => Stick(-1);   // 누르면 떼어 낸다
            foreach (float s in new[] { -1f, 1f })
            {
                var tape = UiKit.Box(_slot, "Tape", Vector2.one * 0.5f, new Vector2(s * 132f, 136f), new Vector2(104f, 34f));
                tape.localRotation = Quaternion.Euler(0f, 0f, s * -38f);
                UiKit.Paint(tape, new Color(UiKit.Tape.r, UiKit.Tape.g, UiKit.Tape.b, 0.9f));
            }

            // 아래: 남은 종이와 단추
            _tip = UiKit.Text(_label, "", new Vector2(44f, -509f), new Vector2(750f, 38f), 22, UiKit.Soft);
            _stockText = UiKit.Text(_label, "", new Vector2(44f, -562f), new Vector2(160f, 66f), 24, UiKit.Ink);
            _kit.Button(_label, "닫기", new Vector2(500f, -562f), new Vector2(110f, 66f), Leave);
            _print = _kit.Button(_label, "뽑기", new Vector2(626f, -562f), new Vector2(170f, 66f), () => _submitFrame = Time.frameCount, out _printText, true);
        }

        private RectTransform Field(string name, Vector2 at, Vector2 size, System.Action clicked, out Image edge)
        {
            var field = UiKit.Box(_label, name, new Vector2(0f, 1f), at, size);
            edge = UiKit.Paint(field, UiKit.PaperDark, UiKit.Round, true);
            UiKit.Paint(UiKit.Fill(field, "Inside", 5f), Color.white, UiKit.Round);
            field.gameObject.AddComponent<UiCarry>().Clicked = clicked;
            return field;
        }

        // 띠의 햄스터 얼굴
        private static void Face(Transform parent, Vector2 at)
        {
            var root = UiKit.Box(parent, "Hamster", new Vector2(0f, 0.5f), at, Vector2.one);
            var fur = new Color32(250, 214, 160, 255);
            foreach (float s in new[] { -1f, 1f })
            {
                Dot(root, s * 26f, 26f, 28f, 28f, fur);
                Dot(root, s * 26f, 26f, 15f, 15f, new Color32(236, 158, 150, 255));
            }
            Dot(root, 0f, 0f, 80f, 70f, fur);
            foreach (float s in new[] { -1f, 1f })
            {
                Dot(root, s * 22f, -13f, 34f, 28f, UiKit.Paper);
                Dot(root, s * 16f, 8f, 10f, 12f, UiKit.Ink);
                Dot(root, s * 30f, -6f, 12f, 8f, new Color32(240, 150, 130, 255));
            }
            Dot(root, 0f, -3f, 10f, 7f, new Color32(214, 104, 96, 255));
            UiKit.Paint(UiKit.Box(root, "Teeth", Vector2.one * 0.5f, new Vector2(0f, -17f), new Vector2(9f, 11f)), Color.white);
        }

        private static void Dot(Transform parent, float x, float y, float wide, float high, Color color) => UiKit.Paint(UiKit.Box(parent, "Dot", Vector2.one * 0.5f, new Vector2(x, y), new Vector2(wide, high)), color, UiKit.Circle);

        // 옆 칸의 물건 그림. 이름은 적지 않는다.
        private void BuildGoods(Transform root)
        {
            var tray = Paper(root, "Pictures", new Vector2(866f, 0f), new Vector2(314f, 660f));
            for (int i = 0; i < ThingSystem.GoodsKinds; i++)
            {
                var kind = (GoodsKind)i;
                var cell = UiKit.Box(tray, "Cell", new Vector2(0f, 1f), new Vector2(18f + i % 2 * 143f, -18f - i / 2 * 158f), new Vector2(135f, 150f));
                UiKit.Paint(cell, UiKit.PaperDark, UiKit.Round, true);
                GoodsIcon.Build(cell, kind, 108f);
                var carry = cell.gameObject.AddComponent<UiCarry>();
                carry.Began = at => Lift(kind, at);
                carry.Moved = Carry;
                carry.Ended = at => Put(kind, at);
            }
        }

        // ---------- 쉬는 시간의 설비 업그레이드 ----------

        private sealed class UpgradeRow
        {
            public PrinterPart Part;
            public string Name;
            public Text Title, Change, Cost;
            public Button Buy;
            public CanvasGroup Opacity;
            public int Level = -1;
        }

        private void BuildUpgrades()
        {
            var sheet = UiKit.Sheet(_canvas, "설비 업그레이드", new Vector2(1f, 0.5f), new Vector2(-48f, 0f), new Vector2(558f, 582f));
            _balance = UiKit.Text(sheet, "", new Vector2(34f, -83f), new Vector2(490f, 42f), 26, UiKit.Ink);
            Add(PrinterPart.Typewriter, "타자기");
            Add(PrinterPart.Printer, "인쇄기");
            Add(PrinterPart.Cabinet, "용지함");
            _kit.Button(sheet, "닫기", new Vector2(34f, -489f), new Vector2(490f, 62f), Leave);
            _upgrades = new UiGroup(sheet, new Vector2(60f, 0f));

            void Add(PrinterPart part, string name)
            {
                float y = -144f - 111f * _rows.Count;
                var row = new UpgradeRow { Part = part, Name = name };
                UiKit.Paint(UiKit.Box(sheet, "Line", Vector2.up, new Vector2(34f, y), new Vector2(490f, 2f)), UiKit.PaperDark);
                row.Title = UiKit.Text(sheet, "", new Vector2(34f, y - 12f), new Vector2(305f, 43f), 28, UiKit.Ink);
                row.Change = UiKit.Text(sheet, "", new Vector2(34f, y - 53f), new Vector2(305f, 41f), 22, UiKit.Soft);
                row.Buy = _kit.Button(sheet, name, new Vector2(362f, y - 22f), new Vector2(162f, 65f), () => Buy(row), out row.Cost, true);
                row.Cost.fontSize = 25;
                row.Opacity = row.Buy.gameObject.AddComponent<CanvasGroup>();
                _rows.Add(row);
            }
        }

        private void Buy(UpgradeRow row)
        {
            if (!_open || !_upgrades.On || !row.Buy.interactable) return;
            Session.Enqueue(SimCommand.Action(Session.LocalPlayerId, GameSim.UpgradeAction(row.Part, row.Level)));
        }

        private string Effect(PrinterPart part, int level)
        {
            switch (part)
            {
                case PrinterPart.Typewriter: return level == 0 ? "직접 입력" : level == 1 ? "이름 자동" : "주문 클릭";
                case PrinterPart.Printer: return $"{PrinterSystem.SecondsAt(level):0.#}초 · {PrinterSystem.MouthAt(level)}장";
                default: return $"{Session.Sim.Printer.CapacityAt(level)}장";
            }
        }

        private void DrawUpgrades()
        {
            var printer = Session.Sim.Printer;
            int seeds = Session.Sim.State.TeamSeeds;
            if (_shownSeeds != seeds)
            {
                _shownSeeds = seeds;
                _balance.text = $"팀 해바라기씨   {seeds}개";
            }
            foreach (var row in _rows)
            {
                int price = printer.Price(row.Part);
                int level = printer.Level(row.Part);
                bool full = level >= PrinterSystem.MaxLevel(row.Part);
                if (row.Level != level)
                {
                    row.Level = level;
                    row.Title.text = row.Name + (level == 0 ? "   기본형" : $"   {level}단계");
                    row.Change.text = Effect(row.Part, level) + (full ? "" : "  →  " + Effect(row.Part, level + 1));
                    row.Cost.text = full ? "최고 단계" : $"씨앗 {price}개";
                }
                row.Buy.interactable = !full && seeds >= price;
                row.Opacity.alpha = row.Buy.interactable ? 1f : 0.55f;
            }
        }

        // ---------- 그림 끌어다 놓기 ----------

        private void Lift(GoodsKind kind, Vector2 at)
        {
            DropCarried();
            if (!_open) return;
            _carried = GoodsIcon.Build(_canvas, kind, 170f);
            _carried.localRotation = Quaternion.Euler(0f, 0f, 6f);
            Carry(at);
            _kit.Sound.Tick();
        }

        private void Carry(Vector2 at)
        {
            if (_carried != null) _carried.position = at;
        }

        private void Put(GoodsKind kind, Vector2 at)
        {
            bool held = _carried != null;
            DropCarried();
            if (held && _open && RectTransformUtility.RectangleContainsScreenPoint(_slot, at, null)) Stick((int)kind);
        }

        private void DropCarried()
        {
            if (_carried != null) Destroy(_carried.gameObject);
            _carried = null;
        }

        // 그림 칸에 붙인다. -1이면 떼어 낸다.
        private void Stick(int kind)
        {
            if (kind >= 0 && Session.Sim.State.TypewriterLevel >= 1)
            {
                _name.Clear();
                foreach (char c in GoodsRules.Name((GoodsKind)kind)) Hangul.AddKeys(c, _name);
                _naming = false;
            }
            if (kind == _kind) return;
            if (_placed != null) Destroy(_placed.gameObject);
            _placed = null;
            _kind = kind;
            _hint.SetActive(kind < 0);
            _kit.Sound.Tap();
            if (kind < 0) return;
            _placed = GoodsIcon.Build(_slot, (GoodsKind)kind, _picture);
            _placed.SetSiblingIndex(2);   // 테이프 아래에
        }

        // 주문 칸은 WorkHud에서 그린다. 현재 줄에 실제로 보이는 주문만 입력한다.
        public void FillOrder(SimOrder order, int number)
        {
            if (!_open || _upgrades.On || _carried != null || _orderFrame == Time.frameCount ||
                Session.Sim.State.TypewriterLevel < 2 || order.Stage != OrderStage.Waiting) return;
            _orderFrame = Time.frameCount;
            _number = number.ToString();
            Stick((int)order.Kind);
            Draw();
        }

        // ---------- 열고 닫기 ----------

        private void OnDestroy() => Unhook();

        private void Update()
        {
            if (_group == null || Session == null) return;
            var player = Session.Player;
            // 닫은 다음 프레임에 조작을 돌려준다. 닫은 Esc로 메뉴까지 열리지 않게 한다. 커서를 잠그면 화면 가운데로 돌아온다.
            if (_release && Time.frameCount > _hiddenFrame)
            {
                _release = false;
                if (player != null)
                {
                    if (Session.Mode == SessionMode.Playing) player.Lock();
                    player.Typing = false;
                }
            }
            var me = Session.Local;
            bool wanted = Session.Mode == SessionMode.Playing && me != null && me.Typing;
            if (!wanted || Time.unscaledTime - _leftAt > 1.5f) _leaving = false;
            if (_open && (!wanted || _upgrades.On != (Session.Sim.State.Shift.Phase == ShiftPhase.Break))) Hide();
            else if (!_open && wanted && !_leaving && !_release && player != null && !Session.MenuOpen) Show(player);
            if (_open && _upgrades.On)
            {
                if (_keyboard.escapeKey.wasPressedThisFrame) Leave();
                else DrawUpgrades();
            }
            else if (_open) Type();
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _group.Update(dt);
            _upgrades.Update(dt);
        }

        private void Show(PlayerController player)
        {
            _keyboard = Keyboard.current;
            if (_keyboard == null) return;
            _open = true;
            _armed = false;
            _submitFrame = -1;
            _sentAt = -1f;
            _shake = 0f;
            player.Typing = true;
            Cursor.lockState = CursorLockMode.None;   // 창이 열린 동안에만 커서가 풀린다(68번)
            Cursor.visible = true;
            Clear();
            if (Session.Sim.State.Shift.Phase == ShiftPhase.Break)
            {
                _upgrades.Set(true);
                return;
            }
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
            DropCarried();
            _group.Set(false);
            _upgrades.Set(false);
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
            if (!_open) return;
            Session.Enqueue(SimCommand.Action(Session.LocalPlayerId, GameSim.TypeEndAction));
            _leaving = true;
            _leftAt = Time.unscaledTime;
            Hide();
        }

        private void Clear()
        {
            _number = "";
            _name.Clear();
            _naming = false;
            Stick(-1);
        }

        // ---------- 치기 ----------

        private void Focus(bool naming)
        {
            _naming = naming;
            _kit.Sound.Tick();
        }

        // 글자 하나가 들어왔다. 번호 칸에서 숫자를 치면 이름 칸으로 넘어간다. 한글 입력기가 켜져 있어 다 엮인 글자가 와도 낱자로 풀어 쓴다.
        private void Hear(char c)
        {
            if (!_open || !_armed || char.IsControl(c)) return;
            if (!_naming && c >= '0' && c <= '9')
            {
                _number = c.ToString();
                _naming = true;
                _kit.Sound.Tick();
                return;
            }
            _naming = true;
            var before = new List<char>(_name);
            if (c == ' ')
            {
                if (_name.Count == 0) return;
                _name.Add(c);
            }
            else
            {
                bool shift = _keyboard != null && (_keyboard.leftShiftKey.isPressed || _keyboard.rightShiftKey.isPressed);
                if (c == ':') return;   // 명령에서 칸을 나누는 글자다
                Hangul.AddKeys(Hangul.FromKey(c, shift), _name);
            }
            if (Hangul.Compose(_name).Length > PrinterSystem.NameLimit)
            {
                _name.Clear();
                _name.AddRange(before);
                return;
            }
            _kit.Sound.Tick();
        }

        private void Type()
        {
            var keyboard = _keyboard;
            // 판에 접수되기 전 연속 제출만 막고 다음 장을 입력할 수 있게 한다.
            if (_sentAt >= 0f && (Session.Sim.Printer.Printing != null || Time.unscaledTime - _sentAt > 1.5f)) _sentAt = -1f;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null) EventSystem.current.SetSelectedGameObject(null);   // 누른 단추가 Enter와 빈칸을 또 받지 않게 한다
            if (!_armed) _armed = !keyboard.eKey.isPressed;   // 기계를 연 E는 글자가 아니다
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Leave();
                return;
            }
            if (keyboard.tabKey.wasPressedThisFrame) Focus(!_naming);
            if (keyboard.backspaceKey.wasPressedThisFrame) Erase(0.4f);
            else if (keyboard.backspaceKey.isPressed && Time.unscaledTime >= _eraseAt) Erase(0.045f);
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) _submitFrame = Time.frameCount + 1;   // 마지막 글자가 같은 프레임에 늦게 올 수 있다
            if (_submitFrame >= 0 && Time.frameCount >= _submitFrame)
            {
                _submitFrame = -1;
                Submit();
            }
            Draw();
        }

        // 이름을 다 지우면 번호 칸으로 돌아가 번호를 지운다.
        private void Erase(float next)
        {
            _eraseAt = Time.unscaledTime + next;
            if (_naming && _name.Count > 0) _name.RemoveAt(_name.Count - 1);
            else if (_naming) _naming = false;
            else if (_number.Length > 0) _number = "";
            else return;
            _kit.Sound.Tick();
        }

        // 친 그대로 뽑는다. 창은 열린 채로 두어 이어서 뽑을 수 있다. 종이가 없으면 헛돌고 치던 것은 남는다.
        private void Submit()
        {
            if (_sentAt >= 0f || Session.Sim.Printer.Printing != null) return;
            Session.Enqueue(SimCommand.Action(Session.LocalPlayerId, GameSim.PrintKey(_number.Length > 0 ? _number[0] - '0' : 0, _kind, Hangul.Compose(_name))));
            if (Session.Sim.State.Sheets <= 0)
            {
                _shake = 0.35f;
                return;
            }
            _sentAt = Time.unscaledTime;
            _kit.Sound.Stamp();
            Clear();
        }

        // ---------- 그리기 ----------

        private void Draw()
        {
            _shake = Mathf.Max(0f, _shake - Time.unscaledDeltaTime);
            _label.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 70f) * 26f * _shake, 0f);
            string caret = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f ? "|" : "";
            _numberText.text = _naming || _number.Length > 0 ? _number : caret;
            _nameText.text = Hangul.Compose(_name) + (_naming ? caret : "");
            _numberEdge.color = _naming ? UiKit.PaperDark : UiKit.Tape;
            _nameEdge.color = _naming ? UiKit.Tape : UiKit.PaperDark;
            _pictureEdge.color = _carried != null ? UiKit.Tape : UiKit.PaperDark;
            var printer = Session.Sim.Printer;
            int sheets = Session.Sim.State.Sheets, capacity = printer.SheetCapacity;
            int level = Session.Sim.State.TypewriterLevel;
            bool busy = printer.Printing != null;
            _tip.text = busy ? "Esc로 창을 닫아도 인쇄는 계속돼요." :
                level >= 2 ? "왼쪽 위 주문을 누르면 번호, 이름, 그림이 입력돼요." :
                level == 1 ? "그림을 붙이면 이름이 자동으로 입력돼요." : "";
            _print.interactable = !busy && _sentAt < 0f;
            _printText.text = busy ? $"인쇄 {printer.Progress:P0}" : _sentAt >= 0f ? "접수 중" : "뽑기";
            if (_shownSheets == sheets && _shownCapacity == capacity) return;
            _shownSheets = sheets;
            _shownCapacity = capacity;
            _stockText.text = $"용지 {sheets} / {capacity}";
            _stockText.color = sheets > 0 ? UiKit.Ink : UiKit.Bad;
            float step = Mathf.Min(40f, 273f / Mathf.Max(1, capacity));
            while (_sheets.Count < capacity)
                _sheets.Add(UiKit.Paint(UiKit.Box(_label, "Sheet", Vector2.zero, Vector2.zero, Vector2.one), Color.white, UiKit.Round));
            for (int i = 0; i < _sheets.Count; i++)
            {
                var sheet = _sheets[i];
                sheet.gameObject.SetActive(i < capacity);
                sheet.rectTransform.anchoredPosition = new Vector2(192f + i * step, 46f);
                sheet.rectTransform.sizeDelta = new Vector2(0.76f * step, 40f);
                sheet.color = i < sheets ? Color.white : new Color(UiKit.Bad.r, UiKit.Bad.g, UiKit.Bad.b, sheets == 0 ? 0.55f : 0.16f);
            }
        }
    }
}
