using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts
{
    // 강화 컴퓨터의 화면(SYS-17, P-268~P-272). 바탕화면의 아이콘 셋에서 창을 하나씩만 연다.
    // 직원 관리에서 고용과 배치 창으로 가고, 그 둘을 닫으면 직원 관리로, 나머지를 닫으면 바탕화면으로 돌아온다.
    // 창의 내용은 판의 값이 바뀔 때만 다시 만든다. 친구가 산 것도 바로 보인다.
    public sealed class ComputerView
    {
        private enum Window { None, Shift, Staff, Me, Hire, Place }

        private const float _screenWide = 1500f, _screenHigh = 840f, _barHigh = 66f;
        private const int _perPage = 6;
        private static readonly UpgradeKind[] _shift = { UpgradeKind.Pay, UpgradeKind.Early, UpgradeKind.Golden, UpgradeKind.Wake, UpgradeKind.Regular };
        private static readonly UpgradeKind[] _mine = { UpgradeKind.Stick, UpgradeKind.Speed, UpgradeKind.Health, UpgradeKind.Carry, UpgradeKind.Pocket };
        private static readonly Color _desk = new Color32(46, 112, 118, 255), _deskDark = new Color32(28, 66, 72, 255), _power = new Color32(204, 58, 44, 255);

        private readonly UiKit _kit;
        private readonly GameSession _session;
        private readonly Action _leave;
        private readonly UiGroup _group, _scene;
        private readonly RectTransform _screen;
        private readonly Text _balance, _sceneText;
        private readonly Button _placing;
        private readonly StringBuilder _signature = new StringBuilder();
        private RectTransform _window;
        private Window _shown;
        private string _made = "";
        private int _selected = -1;    // 고른 직원의 이름 번호. AI 번호는 고용하면 밀릴 수 있다
        private int _page;

        public int SceneLocker { get; private set; } = -1;   // 고용한 뒤 보여 줄 사물함. 없으면 -1

        public ComputerView(RectTransform canvas, UiKit kit, GameSession session, Action leave)
        {
            _kit = kit;
            _session = session;
            _leave = leave;
            var half = Vector2.one * 0.5f;
            var root = UiKit.Fill(canvas, "Computer");
            UiKit.Paint(UiKit.Fill(root, "Dim"), new Color(0f, 0f, 0f, 0.5f), null, true);
            var frame = UiKit.Box(root, "Monitor", half, new Vector2(0f, 6f), new Vector2(_screenWide + 76f, _screenHigh + 76f));
            UiKit.Paint(frame, UiKit.PaperDark, UiKit.Round, true);
            _screen = UiKit.Box(frame, "Screen", half, Vector2.zero, new Vector2(_screenWide, _screenHigh));
            UiKit.Paint(_screen, _desk, UiKit.Round, true);

            Icon(0, "근무 강화", Window.Shift);
            Icon(1, "직원 관리", Window.Staff);
            Icon(2, "내 능력", Window.Me);

            // 아래 막대: 왼쪽 끝에 끄기, 오른쪽 끝에 씨앗
            var bar = UiKit.Box(_screen, "Bar", Vector2.zero, Vector2.zero, new Vector2(_screenWide, _barHigh));
            UiKit.Paint(bar, _deskDark, UiKit.Round, true);
            _kit.Button(bar, "끄기", new Vector2(10f, -8f), new Vector2(110f, 50f), () => _leave(), out var off, true);
            var red = off.transform.parent.GetComponent<Image>();
            red.color = _power;
            off.transform.parent.parent.GetComponent<UiHover>().Changed = on => red.color = on ? new Color32(150, 36, 28, 255) : (Color32)_power;
            _placing = _kit.Button(bar, "직원 배치", new Vector2(140f, -8f), new Vector2(170f, 50f), () => Go(Window.Place));
            _balance = UiKit.Text(bar, "", new Vector2(_screenWide - 830f, -8f), new Vector2(800f, 50f), 28, Color.white, TextAnchor.MiddleRight);
            _group = new UiGroup(root, Vector2.zero);

            // 고용한 뒤의 사물함 장면
            var card = UiKit.Box(canvas, "Hired", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(760f, 180f));
            UiKit.Paint(card, UiKit.Paper, UiKit.Round, true);
            _sceneText = UiKit.Text(card, "", new Vector2(30f, -20f), new Vector2(700f, 60f), 30, UiKit.Ink, TextAnchor.MiddleCenter);
            _kit.Button(card, "확인", new Vector2(280f, -98f), new Vector2(200f, 60f), EndScene, true);
            _scene = new UiGroup(card, new Vector2(0f, -60f));
        }

        private void Icon(int index, string name, Window window)
        {
            var at = new Vector2(24f, -28f - index * 190f);
            _kit.Button(_screen, "", at, new Vector2(120f, 120f), () => Go(window), out var label);
            var face = label.transform.parent;
            var half = Vector2.one * 0.5f;
            if (window == Window.Shift)
                for (int i = 0; i < 3; i++) UiKit.Paint(UiKit.Box(face, "Bar", new Vector2(0f, 0f), new Vector2(26f + i * 25f, 26f), new Vector2(18f, 26f + i * 20f)), UiKit.Tape);
            else if (window == Window.Staff) InvoiceTyping.Face(face, new Vector2(60f, 0f), new Color32(226, 162, 92, 255), 1f);
            else
            {
                UiKit.Paint(UiKit.Box(face, "Head", half, new Vector2(0f, 20f), Vector2.one * 36f), UiKit.Tape, UiKit.Circle);
                UiKit.Paint(UiKit.Box(face, "Body", half, new Vector2(0f, -22f), new Vector2(66f, 42f)), UiKit.Tape, UiKit.Round);
            }
            UiKit.Text(_screen, name, at + new Vector2(-14f, -122f), new Vector2(148f, 36f), 24, Color.white, TextAnchor.MiddleCenter);
        }

        // ---------- 열고 닫기 ----------

        public void Open()
        {
            SceneLocker = -1;
            _shown = Window.None;
            _made = "";
            _page = 0;
            Clear();
            _group.Set(true);
        }

        public void Close()
        {
            SceneLocker = -1;
            _group.Set(false);
            _scene.Set(false);
        }

        // Esc: 열린 창을 하나 닫는다. 닫을 창이 없으면 false다.
        public bool Back()
        {
            if (SceneLocker >= 0)
            {
                EndScene();
                return true;
            }
            if (_shown == Window.None) return false;
            Go(_shown == Window.Hire || _shown == Window.Place ? Window.Staff : Window.None);
            return true;
        }

        private void Go(Window window)
        {
            if (_shown == window) return;
            _shown = window;
            _page = 0;
            _made = "";
        }

        private void EndScene()
        {
            if (SceneLocker < 0) return;
            SceneLocker = -1;
            _scene.Set(false);
            _group.Set(true);
            Go(Window.Staff);   // 새 직원을 고른 채로 돌아온다
            var staff = Staff();
            for (int i = 0; i < staff.Count; i++) if (staff[i].Name == _selected) _page = i / _perPage;
            _made = "";
        }

        public void Update(float dt)
        {
            _group.Update(dt);
            _scene.Update(dt);
        }

        private void Clear()
        {
            if (_window != null) UnityEngine.Object.Destroy(_window.gameObject);
            _window = null;
        }

        private void Send(string key) => _session.Enqueue(SimCommand.Action(_session.LocalPlayerId, key));

        // ---------- 그리기 ----------

        public void Draw()
        {
            var sim = _session.Sim;
            foreach (var e in _session.FrameEvents)
            {
                if (e.Type != SimEventType.StaffHired || e.PlayerId != _session.LocalPlayerId || e.Id < 0 || e.Id >= sim.State.Workers.Count) continue;
                var w = sim.State.Workers[e.Id];
                _selected = w.Name;
                SceneLocker = w.Locker;
                _sceneText.text = $"{StaffSystem.NameOf(w)}의 사물함이 생겼어요";
                _group.Set(false);
                _scene.Set(true);
            }
            string now = Sign(sim);
            if (now == _made) return;
            _made = now;
            float bonus = sim.Upgrades.Bonus(sim.Upgrades.Crew) / 100f;   // 살 때마다 버는 씨앗이 늘어난다
            _balance.text = $"해바라기씨 {sim.State.TeamSeeds}개" + (bonus > 0f ? $"   ·   버는 씨앗 +{bonus:0.#}%" : "");
            _placing.gameObject.SetActive(_shown == Window.Staff);
            Clear();
            switch (_shown)
            {
                case Window.Shift: Lines("근무 강화", _shift); break;
                case Window.Me: Lines("내 능력   ·   팀 모두가 강해져요", _mine); break;
                case Window.Staff: BuildStaff(sim); break;
                case Window.Hire: BuildHire(sim); break;
                case Window.Place: BuildPlace(sim); break;
            }
        }

        // 화면에 보이는 값을 모두 이어 붙인 것. 달라지면 창을 다시 만든다.
        private string Sign(GameSim sim)
        {
            var state = sim.State;
            _signature.Clear();
            _signature.Append((int)_shown).Append('|').Append(_page).Append('|').Append(_selected).Append('|').Append(state.TeamSeeds).Append('|').Append(sim.Upgrades.Crew).Append('|').Append(state.Purchases);
            foreach (int level in state.Levels) _signature.Append(',').Append(level);
            foreach (var one in state.Applicants) _signature.Append(";a").Append(one.Name);
            foreach (var w in state.Workers)
            {
                if (!StaffSystem.Managed(w)) continue;
                _signature.Append(";w").Append(w.Name);
                foreach (int rank in w.Ranks) _signature.Append(',').Append(rank);
                foreach (int skill in w.Skills) _signature.Append(',').Append(skill);
            }
            return _signature.ToString();
        }

        private RectTransform Frame(string title)
        {
            _window = UiKit.Box(_screen, "Window", new Vector2(0f, 1f), new Vector2(186f, -26f), new Vector2(1290f, 728f));
            var shadow = UiKit.Fill(_window, "Shadow", -22f);
            UiKit.Paint(shadow, new Color(0f, 0f, 0f, 0.4f), UiKit.Shadow);
            UiKit.Paint(UiKit.Fill(_window, "Paper"), UiKit.Paper, UiKit.Round, true);
            var band = UiKit.Box(_window, "Title", new Vector2(0f, 1f), Vector2.zero, new Vector2(1290f, 62f));
            UiKit.Paint(band, UiKit.Tape, UiKit.Round);
            UiKit.Text(band, title, new Vector2(26f, -4f), new Vector2(1000f, 54f), 30, Color.white);
            _kit.Button(band, "X", new Vector2(1226f, -8f), new Vector2(50f, 46f), () => Back());
            return _window;
        }

        // 살 수 없으면 흐리게 보이고 눌리지 않는다. full: 더 올릴 것이 없다. 까닭은 why에 쓴다.
        private void Buy(Transform parent, Vector2 at, Vector2 size, int price, bool full, Action click, string why = "최고 단계")
        {
            var button = _kit.Button(parent, full ? why : $"씨앗 {price}개", at, size, click, true);
            button.interactable = !full && _session.Sim.State.TeamSeeds >= price;
            if (!button.interactable) button.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
        }

        private static void Rule(Transform parent, float x, float y, float wide) => UiKit.Paint(UiKit.Box(parent, "Line", new Vector2(0f, 1f), new Vector2(x, y), new Vector2(wide, 2f)), UiKit.PaperDark);

        private static void Pips(Transform parent, Vector2 at, int level, int most)
        {
            for (int i = 0; i < most; i++) UiKit.Paint(UiKit.Box(parent, "Pip", new Vector2(0f, 1f), at + Vector2.right * (i * 26f), Vector2.one * 18f), i < level ? UiKit.Tape : UiKit.PaperDark, UiKit.Circle);
        }

        // 근무 강화와 내 능력: 한 줄에 하나씩
        private void Lines(string title, UpgradeKind[] kinds)
        {
            var sim = _session.Sim;
            var window = Frame(title);
            for (int i = 0; i < kinds.Length; i++)
            {
                var kind = kinds[i];
                int level = sim.Upgrades.Level(kind), most = UpgradeTable.MaxLevel(kind);
                bool full = level >= most;
                float y = -84f - i * 126f;
                if (i > 0) Rule(window, 34f, y + 10f, 1222f);
                UiKit.Text(window, UpgradeTable.Name(kind), new Vector2(38f, y), new Vector2(300f, 48f), 32, UiKit.Ink);
                Pips(window, new Vector2(42f, y - 62f), level, most);
                UiKit.Text(window, UpgradeTable.About(kind), new Vector2(330f, y), new Vector2(620f, 44f), 23, UiKit.Soft, TextAnchor.MiddleLeft, false);
                string now = UpgradeTable.Effect(kind, level, sim.Tuning);
                UiKit.Text(window, full ? now : now + "  →  " + UpgradeTable.Effect(kind, level + 1, sim.Tuning), new Vector2(330f, y - 46f), new Vector2(680f, 44f), 24, UiKit.Ink);
                Buy(window, new Vector2(1052f, y - 14f), new Vector2(200f, 66f), sim.Upgrades.Price(kind), full, () => Send(GameSim.UpgradeAction(kind, level)));
            }
        }

        // ---------- 직원 ----------

        // 직원, 그 뒤에 도우미
        private List<SimWorker> Staff()
        {
            var list = new List<SimWorker>();
            foreach (var w in _session.Sim.State.Workers) if (StaffSystem.Hired(w)) list.Add(w);
            foreach (var w in _session.Sim.State.Workers) if (StaffSystem.Helps(w)) list.Add(w);
            return list;
        }

        private void Pages(Transform parent, Vector2 at, int count)
        {
            int pages = Mathf.Max(1, (count + _perPage - 1) / _perPage);
            if (pages < 2) return;
            _kit.Button(parent, "<", at, new Vector2(52f, 46f), () => _page = (_page + pages - 1) % pages);
            UiKit.Text(parent, $"{_page + 1} / {pages}", at + new Vector2(56f, 0f), new Vector2(96f, 46f), 24, UiKit.Ink, TextAnchor.MiddleCenter);
            _kit.Button(parent, ">", at + new Vector2(156f, 0f), new Vector2(52f, 46f), () => _page = (_page + 1) % pages);
        }

        private static string Job(SimWorker w)
        {
            var first = StaffSystem.First(w);
            return first == StaffTask.Count ? "맡은 일 없음" : StaffSystem.Tasks[(int)first];
        }

        private void BuildStaff(GameSim sim)
        {
            var window = Frame("직원 관리");
            var staff = Staff();
            var chosen = staff.Find(x => x.Name == _selected) ?? (staff.Count > 0 ? staff[0] : null);
            for (int i = 0; i < _perPage && _page * _perPage + i < staff.Count; i++)
            {
                var w = staff[_page * _perPage + i];
                var row = _kit.Button(window, "", new Vector2(24f, -80f - i * 88f), new Vector2(390f, 80f), () => _selected = w.Name, w == chosen).transform;
                Color ink = w == chosen ? Color.white : UiKit.Ink;
                InvoiceTyping.Face(row, new Vector2(46f, 0f), WorkersView.Fur(w), 0.72f);
                UiKit.Text(row, StaffSystem.NameOf(w), new Vector2(92f, -8f), new Vector2(280f, 36f), 27, ink);
                UiKit.Text(row, Job(w), new Vector2(92f, -42f), new Vector2(280f, 30f), 20, w == chosen ? Color.white : UiKit.Soft, TextAnchor.MiddleLeft, false);
            }
            Pages(window, new Vector2(24f, -656f), staff.Count);
            bool room = sim.Staff.Count < UpgradeTable.MaxStaff;   // 도우미는 세지 않는다
            var hire = _kit.Button(window, room ? "직원 고용" : $"{sim.Staff.Count}마리 (가득)", new Vector2(240f, -656f), new Vector2(174f, 46f), () => Go(Window.Hire), true);
            hire.interactable = room;
            if (!room) hire.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
            if (chosen == null) return;

            const float left = 450f;
            UiKit.Paint(UiKit.Box(window, "Split", new Vector2(0f, 1f), new Vector2(430f, -80f), new Vector2(2f, 622f)), UiKit.PaperDark);
            var head = UiKit.Box(window, "Head", new Vector2(0f, 1f), new Vector2(left, -76f), new Vector2(800f, 88f));
            InvoiceTyping.Face(head, new Vector2(48f, 0f), WorkersView.Fur(chosen), 0.9f);
            UiKit.Text(head, StaffSystem.NameOf(chosen), new Vector2(110f, -10f), new Vector2(400f, 42f), 34, UiKit.Ink);
            UiKit.Text(head, "1순위  " + Job(chosen), new Vector2(110f, -50f), new Vector2(500f, 32f), 22, UiKit.Soft);
            int id = chosen.Id;
            for (int i = 0; i < StaffSystem.Skills.Length; i++)
            {
                var skill = (StaffSkill)i;
                int level = chosen.Skills[i];
                bool able = StaffSystem.Trainable(chosen, skill), full = !able || level >= StaffSystem.MaxSkill;
                float y = -176f - i * 88f;
                Rule(window, left, y + 6f, 812f);
                UiKit.Text(window, StaffSystem.Skills[i], new Vector2(left + 8f, y - 8f), new Vector2(200f, 56f), 26, UiKit.Ink);
                Pips(window, new Vector2(left + 212f, y - 27f), level, StaffSystem.MaxSkill);
                string now = able ? sim.Staff.Effect(skill, level) : "놀지 않아요";
                UiKit.Text(window, full ? now : now + "  →  " + sim.Staff.Effect(skill, level + 1), new Vector2(left + 316f, y - 8f), new Vector2(270f, 56f), 24, UiKit.Ink);
                Buy(window, new Vector2(left + 618f, y - 8f), new Vector2(184f, 58f), sim.Staff.SkillPrice(chosen, skill), full, () => Send(GameSim.TrainAction(id, skill, level)), able ? "최고 단계" : "필요 없음");
            }
        }

        private void BuildHire(GameSim sim)
        {
            var window = Frame("직원 고용");
            if (sim.State.Applicants.Count == 0)
            {
                UiKit.Text(window, "지금은 지원한 햄스터가 없어요", new Vector2(40f, -300f), new Vector2(1210f, 80f), 32, UiKit.Soft, TextAnchor.MiddleCenter);
                return;
            }
            for (int i = 0; i < sim.State.Applicants.Count; i++)
            {
                var one = sim.State.Applicants[i];
                var card = UiKit.Box(window, "Applicant", new Vector2(0f, 1f), new Vector2(26f + i * 312f, -90f), new Vector2(300f, 600f));
                UiKit.Paint(card, UiKit.PaperDark, UiKit.Round);
                InvoiceTyping.Face(card, new Vector2(150f, 190f), WorkersView.Fur(one.Name), 1.6f);
                UiKit.Text(card, StaffSystem.Names[one.Name], new Vector2(10f, -200f), new Vector2(280f, 52f), 36, UiKit.Ink, TextAnchor.MiddleCenter);
                UiKit.Text(card, "잘하는 업무", new Vector2(10f, -268f), new Vector2(280f, 32f), 20, UiKit.Soft, TextAnchor.MiddleCenter);
                UiKit.Text(card, StaffSystem.Tasks[(int)one.Best], new Vector2(10f, -300f), new Vector2(280f, 42f), 28, UiKit.Ink, TextAnchor.MiddleCenter);
                var skill = StaffSystem.SkillOf(one.Best);
                UiKit.Text(card, StaffSystem.Skills[(int)skill], new Vector2(10f, -366f), new Vector2(280f, 32f), 20, UiKit.Soft, TextAnchor.MiddleCenter);
                UiKit.Text(card, sim.Staff.Effect(skill, one.Skills[(int)skill]), new Vector2(10f, -398f), new Vector2(280f, 42f), 28, UiKit.Ink, TextAnchor.MiddleCenter);
                Buy(card, new Vector2(40f, -506f), new Vector2(220f, 66f), sim.Staff.HirePrice, false, () => Send(GameSim.HireAction(one.Name)));
            }
        }

        // 배치: 칸을 누를 때마다 1, 2, 3, 4, X로 돈다(P-271).
        private void BuildPlace(GameSim sim)
        {
            var window = Frame("직원 배치");
            const float first = 330f, step = 232f;
            for (int t = 0; t < StaffSystem.Tasks.Length; t++) UiKit.Text(window, StaffSystem.Tasks[t], new Vector2(first + t * step, -74f), new Vector2(step - 12f, 44f), 23, UiKit.Soft, TextAnchor.MiddleCenter);
            var staff = Staff();
            for (int i = 0; i < _perPage && _page * _perPage + i < staff.Count; i++)
            {
                var w = staff[_page * _perPage + i];
                float y = -124f - i * 88f;
                Rule(window, 24f, y + 4f, 1242f);
                var head = UiKit.Box(window, "Name", new Vector2(0f, 1f), new Vector2(24f, y), new Vector2(300f, 80f));
                InvoiceTyping.Face(head, new Vector2(46f, 0f), WorkersView.Fur(w), 0.72f);
                UiKit.Text(head, StaffSystem.NameOf(w), new Vector2(96f, -14f), new Vector2(200f, 52f), 28, UiKit.Ink);
                for (int t = 0; t < w.Ranks.Length; t++)
                {
                    int id = w.Id, rank = w.Ranks[t], next = rank >= w.Ranks.Length ? 0 : rank + 1;
                    var task = (StaffTask)t;
                    _kit.Button(window, rank == 0 ? "X" : rank.ToString(), new Vector2(first + t * step + 60f, y - 10f), new Vector2(100f, 60f), () => Send(GameSim.PlaceAction(id, task, next)), rank == 1);
                }
            }
            Pages(window, new Vector2(24f, -664f), staff.Count);
            UiKit.Text(window, "1순위 일이 없으면 2순위 일을 해요. X인 일은 하지 않아요.", new Vector2(330f, -664f), new Vector2(930f, 46f), 22, UiKit.Soft, TextAnchor.MiddleLeft, false);
        }
    }
}
