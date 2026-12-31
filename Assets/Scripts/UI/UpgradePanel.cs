using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Scripts
{
    // 쉬는 시간의 강화 창을 열고 닫는다. 설비 앞에서는 카메라가 설비를 비추고, 부품마다 가격표가 선으로 이어진다(P-251). 컴퓨터 앞에서는 ComputerView가 나온다(SYS-17).
    // 열고 닫는 것은 판의 SimPlayer.Typing과 Panel을 따른다. 맞거나 근무가 시작되면 판이 닫는다.
    // 카메라는 PlayerController(Update)와 WorkView(LateUpdate)가 자리를 정한 뒤에 옮긴다. 그래서 WorkView보다 늦게 돈다.
    [DefaultExecutionOrder(200)]
    public sealed class UpgradePanel : MonoBehaviour
    {
        public GameSession Session;

        private sealed class Tag
        {
            public UpgradeKind Kind;
            public RectTransform Card, Line, Dot;
            public Text Level, Change, Cost;
            public Button Buy;
            public CanvasGroup Opacity;
            public int Shown = -1, Price = -1;
            public float Side;      // 선이 나오는 쪽: -1 왼쪽, 1 오른쪽, 0 위
        }

        private const float _wide = 430f, _high = 196f;

        private UiKit _kit;
        private RectTransform _canvas;
        private readonly UiGroup[] _groups = new UiGroup[(int)SimPanel.Computer];
        private readonly List<Tag> _tags = new List<Tag>();
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private UiGroup _bar;
        private Text _title, _balance;
        private ComputerView _computer;
        private SimPanel _panel;
        private bool _open, _leaving, _release;
        private float _leftAt, _blend, _hideAt;
        private int _hiddenFrame, _seeds = -1;
        private WorkView _work;
        private PlayersView _players;

        // ---------- 만들기 ----------

        private void Start()
        {
            _kit = new UiKit { Sound = new UiSound(gameObject) };
            _canvas = (RectTransform)UiKit.Canvas(transform, "Upgrades", 8).transform;
            // 설비를 보는 쪽에서 부품이 놓인 차례대로 둔다. 선이 서로 엇갈리지 않는다.
            Station(SimPanel.Printer, (UpgradeKind.Printer, -1, 210f), (UpgradeKind.Typewriter, -1, -190f), (UpgradeKind.Mouth, 1, 210f), (UpgradeKind.Cabinet, 1, -190f));
            Station(SimPanel.Scanner, (UpgradeKind.Inspect, -1, 60f), (UpgradeKind.Sturdy, 0, -330f), (UpgradeKind.Repair, 1, 60f));
            Station(SimPanel.Table, (UpgradeKind.Table, -1, 120f), (UpgradeKind.Tape, 1, 120f));

            var bar = UiKit.Box(_canvas, "Bar", new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(860f, 84f));
            UiKit.Paint(bar, UiKit.Paper, UiKit.Round, true);
            _title = UiKit.Text(bar, "", new Vector2(30f, -12f), new Vector2(330f, 60f), 34, UiKit.Ink);
            _balance = UiKit.Text(bar, "", new Vector2(330f, -12f), new Vector2(350f, 60f), 28, UiKit.TapeDark, TextAnchor.MiddleRight);
            _kit.Button(bar, "닫기", new Vector2(710f, -12f), new Vector2(124f, 60f), Leave);
            _bar = new UiGroup(bar, new Vector2(0f, 80f));
            _computer = new ComputerView(_canvas, _kit, Session, Leave);
        }

        private void Station(SimPanel panel, params (UpgradeKind Kind, int Side, float High)[] parts)
        {
            var root = UiKit.Fill(_canvas, "Station " + panel);
            foreach (var part in parts) Build(root, part.Kind, part.Side, part.High);
            _groups[(int)panel] = new UiGroup(root, Vector2.zero);
        }

        private void Build(RectTransform root, UpgradeKind kind, int side, float high)
        {
            var tag = new Tag { Kind = kind, Side = side };
            var half = Vector2.one * 0.5f;
            tag.Line = UiKit.Box(root, "Line", half, Vector2.zero, new Vector2(10f, 5f));
            tag.Line.pivot = new Vector2(0f, 0.5f);
            UiKit.Paint(tag.Line, UiKit.Tape);
            tag.Dot = UiKit.Box(root, "Dot", half, Vector2.zero, Vector2.one * 22f);
            UiKit.Paint(tag.Dot, UiKit.Tape, UiKit.Circle);

            tag.Card = UiKit.Box(root, "Tag", half, new Vector2(side * 690f, high), new Vector2(_wide, _high));
            var shadow = UiKit.Fill(tag.Card, "Shadow", -22f);
            UiKit.Paint(shadow, new Color(0f, 0f, 0f, 0.4f), UiKit.Shadow);
            UiKit.Paint(UiKit.Fill(tag.Card, "Paper"), UiKit.Paper, UiKit.Round, true);
            UiKit.Paint(UiKit.Box(tag.Card, "Band", new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(_wide, 12f)), UiKit.Tape, UiKit.Round);
            UiKit.Text(tag.Card, UpgradeTable.Name(kind), new Vector2(24f, -20f), new Vector2(270f, 42f), 30, UiKit.Ink);
            tag.Level = UiKit.Text(tag.Card, "", new Vector2(286f, -20f), new Vector2(120f, 42f), 24, UiKit.Soft, TextAnchor.MiddleRight);
            UiKit.Text(tag.Card, UpgradeTable.About(kind), new Vector2(24f, -60f), new Vector2(382f, 32f), 20, UiKit.Soft, TextAnchor.MiddleLeft, false);
            tag.Change = UiKit.Text(tag.Card, "", new Vector2(24f, -94f), new Vector2(382f, 36f), 24, UiKit.Ink);
            tag.Buy = _kit.Button(tag.Card, "Buy " + kind, new Vector2(24f, -134f), new Vector2(382f, 50f), () => Buy(tag), out tag.Cost, true);
            tag.Opacity = tag.Buy.gameObject.AddComponent<CanvasGroup>();
            tag.Buy.GetComponent<UiHover>().Changed += on =>
            {
                if (Parts == null) return;
                if (on) Parts.Glow = kind;
                else if (Parts.Glow == kind) Parts.Glow = UpgradeKind.Count;
            };
            _tags.Add(tag);
        }

        private WorkView Work => _work != null ? _work : _work = GetComponent<WorkView>();
        private UpgradeParts Parts => Work != null ? Work.Parts : null;

        private void Buy(Tag tag)
        {
            if (!_open || !tag.Buy.interactable) return;
            Session.Enqueue(SimCommand.Action(Session.LocalPlayerId, GameSim.UpgradeAction(tag.Kind, tag.Shown)));
        }

        // ---------- 열고 닫기 ----------

        private void Update()
        {
            if (_computer == null || Session == null) return;
            var player = Session.Player;
            // 닫은 다음 프레임에 조작을 돌려준다. 닫은 Esc로 메뉴까지 열리지 않게 한다.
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
            bool wanted = Session.Mode == SessionMode.Playing && me != null && me.Typing && me.Panel != SimPanel.Invoice;
            if (!wanted || Time.unscaledTime - _leftAt > 1.5f) _leaving = false;
            if (_open && (!wanted || me.Panel != _panel)) Hide();
            else if (!_open && wanted && !_leaving && !_release && player != null && !Session.MenuOpen) Show(player, me.Panel);
            if (_open)
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                {
                    if (_panel != SimPanel.Computer || !_computer.Back()) Leave();   // 컴퓨터에서는 열린 창부터 닫는다
                }
            }
            if (_open) Draw();
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            foreach (var group in _groups) group?.Update(dt);
            _bar.Update(dt);
            _computer.Update(dt);
        }

        private void Show(PlayerController player, SimPanel panel)
        {
            _open = true;
            _panel = panel;
            _blend = 0f;
            _hideAt = 0f;
            _seeds = -1;
            player.Typing = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (panel == SimPanel.Computer)
            {
                _computer.Open();
                return;
            }
            _title.text = panel == SimPanel.Printer ? "인쇄기 업그레이드" : panel == SimPanel.Scanner ? "검수기 업그레이드" : "포장 테이블";
            _groups[(int)panel].Set(true);
            _bar.Set(true);
        }

        private void Hide()
        {
            if (!_open) return;
            _open = false;
            if (_panel == SimPanel.Computer) _computer.Close();
            else
            {
                _groups[(int)_panel].Set(false);
                _bar.Set(false);
            }
            if (Parts != null) Parts.Glow = UpgradeKind.Count;
            Reveal();
            _release = true;
            _hiddenFrame = Time.frameCount;
        }

        private void Leave()
        {
            if (!_open) return;
            Session.Enqueue(SimCommand.Action(Session.LocalPlayerId, GameSim.TypeEndAction));
            _leaving = true;
            _leftAt = Time.unscaledTime;
            Hide();
        }

        private void OnDisable() => Reveal();

        // ---------- 그리기 ----------

        private void Draw()
        {
            var sim = Session.Sim;
            if (_panel == SimPanel.Computer)
            {
                _computer.Draw();
                return;
            }
            int seeds = sim.State.TeamSeeds;
            if (_seeds != seeds)
            {
                _seeds = seeds;
                _balance.text = $"해바라기씨 {seeds}개";
            }
            foreach (var tag in _tags)
            {
                if (UpgradeTable.Panel(tag.Kind) != _panel) continue;
                int level = sim.Upgrades.Level(tag.Kind), price = sim.Upgrades.Price(tag.Kind);
                bool full = level >= UpgradeTable.MaxLevel(tag.Kind);
                if (tag.Shown != level || tag.Price != price)
                {
                    tag.Shown = level;
                    tag.Price = price;
                    tag.Level.text = level == 0 ? "기본" : level + "단계";
                    string now = UpgradeTable.Effect(tag.Kind, level, sim.Tuning);
                    tag.Change.text = full ? now : now + "  →  " + UpgradeTable.Effect(tag.Kind, level + 1, sim.Tuning);
                    tag.Cost.text = full ? "최고 단계" : $"씨앗 {price}개";
                }
                tag.Buy.interactable = !full && seeds >= price;
                tag.Opacity.alpha = tag.Buy.interactable ? 1f : 0.55f;
            }
        }

        // 설비마다 카메라가 서는 곳과 바라보는 곳
        private static void Frame(SimPanel panel, out Vector3 from, out Vector3 to)
        {
            switch (panel)
            {
                case SimPanel.Printer:
                    from = WorkMap.PrinterFoot + new Vector3(3.3f, 1.5f, 0f);
                    to = WorkMap.PrinterFoot + new Vector3(0f, 0.75f, 0f);
                    break;
                case SimPanel.Scanner:
                    from = new Vector3(-5f, 2.4f, 5.6f);
                    to = new Vector3(-5f, 1.7f, 1.7f);
                    break;
                default:
                    from = new Vector3(-5.6f, 2.7f, 7.6f);
                    to = new Vector3(WorkMap.TableX, 0.3f, 7.6f);
                    break;
            }
        }

        private void LateUpdate()
        {
            if (!_open || Session.Player == null || Session.Player.CameraPivot == null) return;
            var eye = Session.Player.CameraPivot;
            if (_panel == SimPanel.Computer)
            {
                if (_computer.SceneLocker < 0) return;
                // 고용한 직원의 사물함을 비춘다. 문이 닫히고 이름표가 보인다(P-270).
                var inside = WorkMap.LockerInside(_computer.SceneLocker);
                eye.position = inside + new Vector3(-2.3f, 0.45f, 0.35f);
                eye.rotation = Quaternion.LookRotation(inside + Vector3.up * 0.15f - eye.position);
                return;
            }
            _blend = Mathf.MoveTowards(_blend, 1f, Time.unscaledDeltaTime * 3f);
            float k = Mathf.SmoothStep(0f, 1f, _blend);
            Frame(_panel, out var from, out var to);
            eye.SetPositionAndRotation(Vector3.Lerp(eye.position, from, k), Quaternion.Slerp(eye.rotation, Quaternion.LookRotation(to - from), k));
            if (Time.unscaledTime >= _hideAt)
            {
                _hideAt = Time.unscaledTime + 0.25f;
                Conceal();
            }
            var lens = eye.GetComponent<Camera>();
            if (lens == null || Parts == null) return;
            foreach (var tag in _tags) if (UpgradeTable.Panel(tag.Kind) == _panel) Connect(tag, lens);
        }

        // 가격표에서 부품까지 선을 긋는다. 화면을 낮은 해상도로 그려도 맞도록 비율로 바꾼다.
        private void Connect(Tag tag, Camera lens)
        {
            var view = lens.WorldToViewportPoint(Parts.Point(tag.Kind));
            var size = _canvas.rect.size;
            var end = new Vector2((view.x - 0.5f) * size.x, (view.y - 0.5f) * size.y);
            // Box의 기준점이 가운데가 아닐 수 있어 가격표의 실제 네모에서 얻는다.
            var rect = tag.Card.rect;
            Vector2 middle = (Vector2)tag.Card.localPosition + rect.center;
            var start = tag.Side == 0f ? middle + Vector2.up * rect.height * 0.5f : middle - new Vector2(tag.Side * rect.width * 0.5f, 0f);
            var way = end - start;
            tag.Line.localPosition = start;
            tag.Line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            tag.Line.sizeDelta = new Vector2(way.magnitude, 5f);
            tag.Dot.localPosition = end + (Vector2)tag.Dot.rect.size * (tag.Dot.pivot - Vector2.one * 0.5f);
            bool seen = view.z > 0f;
            if (tag.Line.gameObject.activeSelf != seen) tag.Line.gameObject.SetActive(seen);
            if (tag.Dot.gameObject.activeSelf != seen) tag.Dot.gameObject.SetActive(seen);
        }

        // 설비를 가리는 플레이어와 AI, 내 앞발을 내 화면에서만 숨긴다.
        private void Conceal()
        {
            if (_players == null) _players = GetComponent<PlayersView>();
            if (_players != null) foreach (var body in _players.Bodies) Conceal(body);
            if (Work == null) return;
            if (Work.Helpers != null) foreach (var body in Work.Helpers.Roots) Conceal(body);
            if (Work.Paw == null) return;
            Conceal(Work.Paw.Root);
            Conceal(Work.Paw.Left);
        }

        private void Conceal(Transform root)
        {
            if (root == null) return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                _hidden.Add(renderer);
            }
        }

        private void Reveal()
        {
            foreach (var renderer in _hidden) if (renderer != null) renderer.forceRenderingOff = false;
            _hidden.Clear();
        }
    }
}
