using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Scripts
{
    // 시작 화면과 Esc 메뉴(SYS-16 §4, P-208). 방 만들기, 방 들어가기, 꾸미기, 설정, 크레딧, 끝내기.
    // 단추는 DP처럼 명령(GameInputCommand)을 큐에 넣고 처리는 명령 처리기가 한다. 배경과 인트로는 TitleStage가 맡는다.
    // 화면을 코드로 만들므로 씬을 다시 만들지 않아도 된다. GameSession이 붙인다.
    public sealed class MenuView : MonoBehaviour
    {
        public GameSession Session;
        public TitleStage Stage;

        private readonly Dictionary<MenuPage, UiGroup> _sheets = new Dictionary<MenuPage, UiGroup>();
        private readonly List<UiGroup> _groups = new List<UiGroup>();
        private UiKit _kit;
        private MenuPage _page = MenuPage.None, _back = MenuPage.Title;
        private int _pageFrame;
        private bool _playing;

        private UiGroup _menu, _pause, _shade, _dim, _toast, _skip;
        private Image _veil;
        private RectTransform _barTop, _barBottom, _logo;
        private float _logoTime = -1f, _toastTime;
        private Text _toastText;

        private Image[] _kindFaces;
        private Text _createNote, _joinNote, _joinLabel;
        private InputField _joinCode;
        private const int RoomRows = 5;
        private readonly Button[] _roomRows = new Button[RoomRows];
        private readonly Text[] _roomNames = new Text[RoomRows], _roomCounts = new Text[RoomRows];
        private readonly string[] _roomIds = new string[RoomRows];
        private Text _roomsEmpty;
        private Button _createStart;

        private Slider _music, _effects, _sensitivity;
        private Text _musicValue, _effectsValue, _sensitivityValue, _calmLabel;

        private readonly List<GameObject> _furRings = new List<GameObject>(), _vestRings = new List<GameObject>(), _hatRings = new List<GameObject>();
        private Text _furName, _vestName, _hatName, _hatColorName, _extraName;

        private ScrollRect _credits;
        private bool _creditsHeld;
        private Text _roomText, _crewText, _copyLabel;
        private GameObject _copyButton;

        private static readonly Vector2 _topLeft = new Vector2(0f, 1f), _left = new Vector2(0f, 0.5f), _centre = Vector2.one * 0.5f;

        private Main Root => Main.Instance != null && Main.Instance.IsInitialized ? Main.Instance : null;
        private GameNetworkSystem Net => Root != null ? Root.Network : null;

        private void Start()
        {
            _kit = new UiKit { Sound = new UiSound(gameObject) };
            var canvas = UiKit.Canvas(transform, "Menu", 10).transform;
            UiKit.EnsureEvents(transform);

            _veil = UiKit.Paint(UiKit.Fill(canvas, "Veil"), Color.black);
            _barTop = Bar(canvas, 1f);
            _barBottom = Bar(canvas, 0f);
            var shade = UiKit.Fill(canvas, "Shade");
            shade.anchorMax = new Vector2(0.62f, 1f);
            UiKit.Paint(shade, new Color(0.05f, 0.03f, 0.02f, 0.78f), UiKit.Fade);
            _shade = Group(shade, Vector2.zero);
            var dim = UiKit.Fill(canvas, "Dim");
            UiKit.Paint(dim, new Color(0.05f, 0.03f, 0.02f, 0.62f), null, true);
            _dim = Group(dim, Vector2.zero);

            BuildLogo(canvas);
            BuildMenu(canvas);
            BuildCreate(canvas);
            BuildJoin(canvas);
            BuildDress(canvas);
            BuildCredits(canvas);
            BuildPause(canvas);
            BuildSettings(canvas);
            BuildLeave(canvas);
            BuildToast(canvas);
            Open(MenuPage.None);
        }

        private UiGroup Group(RectTransform rect, Vector2 away)
        {
            var group = new UiGroup(rect, away);
            _groups.Add(group);
            return group;
        }

        private static RectTransform Bar(Transform parent, float y)
        {
            var bar = UiKit.Fill(parent, "Bar");
            bar.anchorMin = new Vector2(0f, y);
            bar.anchorMax = new Vector2(1f, y);
            bar.pivot = new Vector2(0.5f, y);
            UiKit.Paint(bar, Color.black);
            return bar;
        }

        private void Send(GameInputCommandType type, string text = null)
        {
            if (Root != null) Root.Input.Enqueue(new GameInputCommand(type) { Text = text });
        }

        // ---------- 제목 ----------

        private void BuildLogo(Transform canvas)
        {
            _logo = UiKit.Box(canvas, "Logo", _topLeft, new Vector2(96f, -84f), new Vector2(760f, 230f));
            _logo.localRotation = Quaternion.Euler(0f, 0f, 2.2f);
            var tape = UiKit.Box(_logo, "Tape", _topLeft, new Vector2(4f, -8f), new Vector2(364f, 46f));
            UiKit.Paint(tape, UiKit.Tape);
            UiKit.Write(UiKit.Fill(tape, "English"), "F L U F F B A L L   E X P R E S S", 20, Color.white, TextAnchor.MiddleCenter);
            foreach (var (at, color) in new[] { (new Vector2(5f, -55f), new Color(0.12f, 0.06f, 0.03f, 0.9f)), (new Vector2(0f, -50f), UiKit.Paper) })
                UiKit.Text(_logo, "털뭉치\n익스프레스", at, new Vector2(760f, 200f), 88, color, TextAnchor.UpperLeft).lineSpacing = 0.95f;
            _logo.gameObject.SetActive(false);
        }

        // ---------- 시작 메뉴 ----------

        private void BuildMenu(Transform canvas)
        {
            var root = UiKit.Box(canvas, "Title menu", _topLeft, new Vector2(96f, -396f), new Vector2(520f, 620f));
            (string, System.Action)[] items =
            {
                ("방 만들기", () => Open(MenuPage.Create)), ("방 들어가기", () => Open(MenuPage.Join)), ("꾸미기", () => Open(MenuPage.Dress)),
                ("설정", () => Open(MenuPage.Settings)), ("크레딧", () => Open(MenuPage.Credits)), ("게임 끝내기", () => Send(GameInputCommandType.QuitFromGame)),
            };
            for (int i = 0; i < items.Length; i++) _kit.MenuLabel(root, i + 1, items[i].Item1, new Vector2(0f, -i * 92f), items[i].Item2);
            _menu = Group(root, new Vector2(-120f, 0f));
            var skip = UiKit.Box(canvas, "Skip", new Vector2(1f, 0f), new Vector2(-48f, 34f), new Vector2(420f, 40f));
            UiKit.Write(skip, "아무 키나 누르면 넘어갑니다", 22, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight, false);
            _skip = Group(skip, Vector2.zero);
        }

        private RectTransform Sheet(Transform canvas, MenuPage page, string title, Vector2 size)
        {
            var sheet = UiKit.Sheet(canvas, title, _left, new Vector2(690f, -20f), size);
            _sheets[page] = Group(sheet, new Vector2(90f, 0f));
            return sheet;
        }

        // ---------- 방 만들기 ----------

        private void BuildCreate(Transform canvas)
        {
            var sheet = Sheet(canvas, MenuPage.Create, "방 만들기", new Vector2(820f, 620f));
            _kindFaces = new Image[2];
            string[] names = { "혼자 일하기", "친구와 일하기" };
            string[] notes = { "AI 햄스터 10마리와 함께 일합니다.\nEsc를 누르면 게임이 멈춥니다.", "네 명까지 함께 일합니다.\n누구나 들어올 수 있는 공개방입니다." };
            for (int i = 0; i < 2; i++)
            {
                int kind = i;
                var card = UiKit.Box(sheet, names[i], _topLeft, new Vector2(50f + i * 370f, -110f), new Vector2(350f, 270f));
                _kindFaces[i] = UiKit.Paint(card, UiKit.PaperDark, UiKit.Round, true);
                UiKit.Paint(UiKit.Fill(card, "Inside", 6f), UiKit.Paper, UiKit.Round);
                // 햄스터 얼굴 그림: 혼자는 하나, 친구와는 넷
                int heads = i == 0 ? 1 : 4;
                for (int h = 0; h < heads; h++) Face(card, new Vector2((h - (heads - 1) * 0.5f) * 66f, 58f), heads == 1 ? 84f : 58f, StyleCatalog.Furs[(h * 3) % StyleCatalog.Furs.Length], StyleCatalog.Vests[h]);
                UiKit.Text(card, names[i], new Vector2(0f, -130f), new Vector2(350f, 50f), 32, UiKit.Ink, TextAnchor.MiddleCenter);
                UiKit.Text(card, notes[i], new Vector2(16f, -182f), new Vector2(318f, 70f), 19, UiKit.Soft, TextAnchor.UpperCenter, false);
                var button = card.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => PickKind(kind));
                var hover = card.gameObject.AddComponent<UiHover>();
                hover.Entered = _kit.Sound.Tick;
            }
            _createNote = UiKit.Text(sheet, "", new Vector2(50f, -396f), new Vector2(720f, 70f), 21, UiKit.Soft, TextAnchor.MiddleCenter, false);
            _createStart = _kit.Button(sheet, "출근하기", new Vector2(230f, -490f), new Vector2(360f, 84f), () => Send(GameInputCommandType.CreateGame), true);
        }

        private static void Face(Transform parent, Vector2 at, float size, Color fur, Color vest)
        {
            var face = UiKit.Box(parent, "Face", _centre, at, Vector2.one * size);
            foreach (float s in new[] { -1f, 1f }) UiKit.Paint(UiKit.Box(face, "Ear", _centre, new Vector2(s * size * 0.34f, size * 0.36f), Vector2.one * size * 0.34f), fur, UiKit.Circle);
            UiKit.Paint(UiKit.Box(face, "Vest", _centre, new Vector2(0f, -size * 0.36f), new Vector2(size * 0.8f, size * 0.5f)), vest, UiKit.Circle);
            UiKit.Paint(UiKit.Fill(face, "Head"), fur, UiKit.Circle);
            UiKit.Paint(UiKit.Box(face, "Cheeks", _centre, new Vector2(0f, -size * 0.17f), new Vector2(size * 0.72f, size * 0.44f)), new Color32(252, 244, 228, 255), UiKit.Circle);
            foreach (float s in new[] { -1f, 1f }) UiKit.Paint(UiKit.Box(face, "Eye", _centre, new Vector2(s * size * 0.2f, size * 0.1f), Vector2.one * size * 0.13f), UiKit.Ink, UiKit.Circle);
            UiKit.Paint(UiKit.Box(face, "Nose", _centre, new Vector2(0f, -size * 0.06f), new Vector2(size * 0.12f, size * 0.09f)), new Color32(230, 130, 130, 255), UiKit.Circle);
        }

        private void PickKind(int kind)
        {
            if (Root == null) return;
            _kit.Sound.Tap();
            if ((int)Root.UI.GameMenu.Session != kind) Send(GameInputCommandType.ToggleSessionType);
        }

        // ---------- 방 들어가기 ----------

        private void BuildJoin(Transform canvas)
        {
            var sheet = Sheet(canvas, MenuPage.Join, "방 들어가기", new Vector2(820f, 730f));
            UiKit.Text(sheet, "지금 열려 있는 방", new Vector2(50f, -100f), new Vector2(500f, 44f), 26, UiKit.Ink);
            _kit.Button(sheet, "새로고침", new Vector2(610f, -98f), new Vector2(160f, 48f), () => Net?.Room.Refresh(true));
            for (int i = 0; i < RoomRows; i++)
            {
                int row = i;
                _roomRows[i] = _kit.Button(sheet, "", new Vector2(50f, -158f - i * 70f), new Vector2(720f, 62f), () => JoinListed(row), out _roomNames[i]);
                _roomNames[i].alignment = TextAnchor.MiddleLeft;
                _roomNames[i].rectTransform.offsetMin = new Vector2(26f, 0f);
                _roomCounts[i] = UiKit.Write(UiKit.Fill(_roomNames[i].transform.parent, "Count", 22f), "", 22, UiKit.Soft, TextAnchor.MiddleRight);
                _roomRows[i].gameObject.SetActive(false);
            }
            _roomsEmpty = UiKit.Text(sheet, "", new Vector2(50f, -230f), new Vector2(720f, 120f), 23, UiKit.Soft, TextAnchor.MiddleCenter, false);
            UiKit.Text(sheet, "코드로 들어가기", new Vector2(50f, -572f), new Vector2(400f, 32f), 20, UiKit.Soft);
            _joinCode = _kit.Input(sheet, new Vector2(50f, -610f), new Vector2(350f, 70f), "예: 7KQ2MB", 40);
            _joinCode.onSubmit.AddListener(_ => Join());
            _kit.Button(sheet, "붙여넣기", new Vector2(414f, -610f), new Vector2(156f, 70f), () => _joinCode.text = (GUIUtility.systemCopyBuffer ?? "").Trim());
            _joinNote = UiKit.Text(sheet, "", new Vector2(50f, -510f), new Vector2(720f, 58f), 22, UiKit.Bad, TextAnchor.MiddleCenter);
            _kit.Button(sheet, "들어가기", new Vector2(584f, -610f), new Vector2(186f, 70f), Join, out _joinLabel, true);
        }

        private void JoinListed(int row)
        {
            if (Net != null && _page == MenuPage.Join && !Net.Online && _roomIds[row] != null) Send(GameInputCommandType.JoinListedRoom, _roomIds[row]);
        }

        // 공개방 목록. 화면이 열려 있는 동안 저절로 새로 읽는다(P-223).
        private void ShowRooms(bool busy)
        {
            var room = Net.Room;
            if (!busy) room.Refresh();
            for (int i = 0; i < RoomRows; i++)
            {
                var info = i < room.Rooms.Count ? room.Rooms[i] : null;
                _roomIds[i] = info?.Id;
                if (_roomRows[i].gameObject.activeSelf != (info != null)) _roomRows[i].gameObject.SetActive(info != null);
                if (info == null) continue;
                bool full = info.Players >= GameSim.DefaultMaxPlayers;
                _roomNames[i].text = info.Name;
                _roomCounts[i].text = full ? "꽉 참" : $"{info.Players} / {GameSim.DefaultMaxPlayers}명";
                _roomRows[i].interactable = !busy;
            }
            _roomsEmpty.text = room.Rooms.Count > 0 ? "" : room.ListFailed ? "방 목록을 불러오지 못했습니다.\n인터넷 연결을 확인해 주세요." : room.Listed ? "지금 열려 있는 방이 없습니다.\n'방 만들기'로 먼저 열어 보세요." : "방을 찾는 중입니다...";
        }

        private void Join()
        {
            if (Net == null || _page != MenuPage.Join) return;
            if (Net.IsClient) Send(GameInputCommandType.CancelJoin);
            else if (!Net.Online) Send(GameInputCommandType.JoinGame, _joinCode.text);
        }

        // ---------- 꾸미기 ----------

        private void BuildDress(Transform canvas)
        {
            var drag = UiKit.Fill(canvas, "Turn");
            UiKit.Paint(drag, Color.clear, null, true);
            drag.gameObject.AddComponent<UiDrag>().Dragged = x => Stage.Spin(-x * 0.5f);
            var sheet = UiKit.Sheet(drag, "꾸미기", _left, new Vector2(84f, 0f), new Vector2(760f, 900f));
            _sheets[MenuPage.Dress] = Group(drag, Vector2.zero);

            _furName = Row(sheet, "털색", 100f);
            Swatches(sheet, StyleCatalog.Furs, 146f, _furRings, (ref HamsterStyle s, int i) => s.Fur = i);
            _vestName = Row(sheet, "조끼", 228f);
            Swatches(sheet, StyleCatalog.Vests, 274f, _vestRings, (ref HamsterStyle s, int i) => s.Vest = i);
            UiKit.Text(sheet, "조끼는 서로를 알아보는 색입니다. 먼저 온 친구와 겹치면 다음 색으로 바뀝니다.", new Vector2(50f, -340f), new Vector2(660f, 30f), 18, UiKit.Soft, TextAnchor.MiddleLeft, false);
            _hatName = Chooser(sheet, "모자", 396f, HamsterStyle.Hats, s => s.Hat, (ref HamsterStyle s, int i) => s.Hat = i);
            _hatColorName = Row(sheet, "모자와 소품 색", 496f);
            Swatches(sheet, StyleCatalog.HatColors, 542f, _hatRings, (ref HamsterStyle s, int i) => s.HatColor = i);
            _extraName = Chooser(sheet, "소품", 628f, HamsterStyle.Extras, s => s.Extra, (ref HamsterStyle s, int i) => s.Extra = i);
            _kit.Button(sheet, "아무거나", new Vector2(50f, -764f), new Vector2(230f, 84f), Shuffle);
            _kit.Button(sheet, "다 골랐어요", new Vector2(300f, -764f), new Vector2(410f, 84f), () => Open(MenuPage.Title), true);
            var hint = UiKit.Box(drag, "Hint", new Vector2(1f, 0f), new Vector2(-60f, 44f), new Vector2(560f, 40f));
            UiKit.Write(hint, "햄스터를 옆으로 끌면 돌아봅니다", 22, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleRight, false);
        }

        private delegate void Pick(ref HamsterStyle style, int index);

        private static Text Row(Transform sheet, string name, float y)
        {
            UiKit.Text(sheet, name, new Vector2(50f, -y), new Vector2(300f, 40f), 26, UiKit.Ink);
            return UiKit.Text(sheet, "", new Vector2(410f, -y), new Vector2(300f, 40f), 22, UiKit.TapeDark, TextAnchor.MiddleRight);
        }

        private void Swatches(Transform sheet, Color32[] colors, float y, List<GameObject> rings, Pick pick)
        {
            float gap = 660f / colors.Length, size = Mathf.Min(58f, gap - 12f);
            for (int i = 0; i < colors.Length; i++)
            {
                int index = i;
                _kit.Swatch(sheet, colors[i], new Vector2(50f + i * gap, -y), size, () => Change(pick, index), out var ring);
                rings.Add(ring);
            }
        }

        private Text Chooser(Transform sheet, string name, float y, int count, System.Func<HamsterStyle, int> read, Pick pick)
        {
            UiKit.Text(sheet, name, new Vector2(50f, -y - 14f), new Vector2(200f, 40f), 26, UiKit.Ink);
            _kit.Button(sheet, "<", new Vector2(250f, -y), new Vector2(68f, 68f), () => Change(pick, (read(GameSettings.Style) + count - 1) % count));
            var label = UiKit.Text(sheet, "", new Vector2(328f, -y), new Vector2(304f, 68f), 26, UiKit.TapeDark, TextAnchor.MiddleCenter);
            _kit.Button(sheet, ">", new Vector2(642f, -y), new Vector2(68f, 68f), () => Change(pick, (read(GameSettings.Style) + 1) % count));
            return label;
        }

        private void Change(Pick pick, int index)
        {
            var style = GameSettings.Style;
            pick(ref style, index);
            GameSettings.Style = style;
            Stage.Restyle();
            ShowStyle();
        }

        private void Shuffle()
        {
            GameSettings.Style = new HamsterStyle
            {
                Fur = Random.Range(0, HamsterStyle.Furs), Vest = Random.Range(0, HamsterStyle.Vests), Hat = Random.Range(0, HamsterStyle.Hats),
                HatColor = Random.Range(0, HamsterStyle.HatColors), Extra = Random.Range(0, HamsterStyle.Extras),
            };
            Stage.Restyle();
            ShowStyle();
        }

        private void ShowStyle()
        {
            var style = GameSettings.Style;
            _furName.text = StyleCatalog.FurNames[style.Fur];
            _vestName.text = StyleCatalog.VestNames[style.Vest];
            _hatName.text = StyleCatalog.HatNames[style.Hat];
            _hatColorName.text = StyleCatalog.HatColorNames[style.HatColor];
            _extraName.text = StyleCatalog.ExtraNames[style.Extra];
            Mark(_furRings, style.Fur);
            Mark(_vestRings, style.Vest);
            Mark(_hatRings, style.HatColor);
        }

        private static void Mark(List<GameObject> rings, int on)
        {
            for (int i = 0; i < rings.Count; i++) rings[i].SetActive(i == on);
        }

        // ---------- 설정 ----------

        private void BuildSettings(Transform canvas)
        {
            var sheet = Sheet(canvas, MenuPage.Settings, "설정", new Vector2(820f, 620f));
            _music = SettingRow(sheet, "배경 음악", 110f, 0f, 1f, v => GameSettings.Music = v, out _musicValue);
            _effects = SettingRow(sheet, "효과음", 190f, 0f, 1f, v => GameSettings.Effects = v, out _effectsValue);
            _sensitivity = SettingRow(sheet, "마우스 감도", 270f, GameSettings.MinSensitivity, GameSettings.MaxSensitivity, v => GameSettings.Sensitivity = v, out _sensitivityValue);
            UiKit.Text(sheet, "화면 흔들림 줄이기", new Vector2(50f, -356f), new Vector2(400f, 50f), 26, UiKit.Ink);
            UiKit.Text(sheet, "맞거나 술을 마셔도 화면이 떨리거나 기울지 않습니다.", new Vector2(50f, -398f), new Vector2(520f, 34f), 18, UiKit.Soft, TextAnchor.MiddleLeft, false);
            _kit.Button(sheet, "꺼짐", new Vector2(610f, -356f), new Vector2(160f, 68f), () =>
            {
                GameSettings.Calm = !GameSettings.Calm;
                ShowSettings();
            }, out _calmLabel);
            _kit.Button(sheet, "처음 값으로", new Vector2(50f, -490f), new Vector2(250f, 84f), () =>
            {
                GameSettings.Reset();
                ShowSettings();
            });
            _kit.Button(sheet, "저장하고 닫기", new Vector2(410f, -490f), new Vector2(360f, 84f), Back, true);
        }

        private Slider SettingRow(Transform sheet, string name, float y, float min, float max, System.Action<float> set, out Text value)
        {
            UiKit.Text(sheet, name, new Vector2(50f, -y), new Vector2(220f, 44f), 26, UiKit.Ink);
            value = UiKit.Text(sheet, "", new Vector2(670f, -y), new Vector2(100f, 44f), 24, UiKit.TapeDark, TextAnchor.MiddleRight);
            return _kit.Slider(sheet, new Vector2(280f, -y), 370f, min, max, min, v =>
            {
                set(v);
                ShowSettings();
            });
        }

        private void ShowSettings()
        {
            _music.SetValueWithoutNotify(GameSettings.Music);
            _effects.SetValueWithoutNotify(GameSettings.Effects);
            _sensitivity.SetValueWithoutNotify(GameSettings.Sensitivity);
            _musicValue.text = Mathf.RoundToInt(GameSettings.Music * 100f) + "%";
            _effectsValue.text = Mathf.RoundToInt(GameSettings.Effects * 100f) + "%";
            _sensitivityValue.text = GameSettings.Sensitivity.ToString("0.0") + "배";
            _calmLabel.text = GameSettings.Calm ? "켜짐" : "꺼짐";
        }

        // ---------- 크레딧 ----------

        // 글은 Assets/Resources/Credits.txt에 있다. 이름을 바꾸거나 더할 때는 그 파일만 고친다.
        private void BuildCredits(Transform canvas)
        {
            var sheet = Sheet(canvas, MenuPage.Credits, "크레딧", new Vector2(820f, 760f));
            var view = UiKit.Box(sheet, "View", _topLeft, new Vector2(50f, -100f), new Vector2(720f, 540f));
            UiKit.Paint(view, Color.clear, null, true);
            view.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Fill(view, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = content.pivot = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var file = Resources.Load<TextAsset>("Credits");
            var text = UiKit.Write(content, file != null ? file.text : "Assets/Resources/Credits.txt가 없습니다.", 24, UiKit.Ink, TextAnchor.UpperCenter, false);
            text.supportRichText = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _credits = view.gameObject.AddComponent<ScrollRect>();
            _credits.viewport = view;
            _credits.content = content;
            _credits.horizontal = false;
            _credits.scrollSensitivity = 40f;
            _credits.movementType = ScrollRect.MovementType.Clamped;
            _kit.Button(sheet, "닫기", new Vector2(280f, -660f), new Vector2(260f, 74f), () => Open(MenuPage.Title));
        }

        // ---------- Esc 메뉴 ----------

        private void BuildPause(Transform canvas)
        {
            var root = UiKit.Box(canvas, "Pause menu", _topLeft, new Vector2(96f, -330f), new Vector2(520f, 460f));
            _kit.MenuLabel(root, 1, "계속하기", Vector2.zero, Resume);
            _kit.MenuLabel(root, 2, "설정", new Vector2(0f, -92f), () => Open(MenuPage.Settings));
            _kit.MenuLabel(root, 3, "시작 화면으로", new Vector2(0f, -184f), () => Open(MenuPage.Leave));
            _pause = Group(root, new Vector2(-120f, 0f));

            var sheet = Sheet(canvas, MenuPage.Pause, "근무표", new Vector2(820f, 680f));
            _roomText = UiKit.Text(sheet, "", new Vector2(50f, -100f), new Vector2(520f, 110f), 24, UiKit.Ink);
            _roomText.supportRichText = true;
            var copy = _kit.Button(sheet, "코드 복사", new Vector2(590f, -116f), new Vector2(180f, 72f), () => Send(GameInputCommandType.CopyGameRoomCode), out _copyLabel);
            _copyButton = copy.gameObject;
            _crewText = UiKit.Text(sheet, "", new Vector2(50f, -220f), new Vector2(720f, 150f), 24, UiKit.Ink, TextAnchor.UpperLeft);
            _crewText.supportRichText = true;
            var line = UiKit.Box(sheet, "Line", _topLeft, new Vector2(50f, -384f), new Vector2(720f, 3f));
            UiKit.Paint(line, UiKit.PaperDark);
            UiKit.Text(sheet, "WASD\nShift / Space\nE\n마우스 왼쪽\n마우스 오른쪽\nQ", new Vector2(50f, -400f), new Vector2(210f, 250f), 23, UiKit.TapeDark, TextAnchor.UpperLeft);
            UiKit.Text(sheet, "걷기\n달리기 / 점프\n집기, 놓기, 붙이기, 누르기\n빈손이면 싸대기, 캔은 마시기, 빠루는 휘두르기\n던지기. 누르고 있으면 더 멀리\n주머니에 넣고 꺼내기", new Vector2(270f, -400f), new Vector2(500f, 250f), 23, UiKit.Ink, TextAnchor.UpperLeft, false);
        }

        private void BuildLeave(Transform canvas)
        {
            var sheet = Sheet(canvas, MenuPage.Leave, "나가기", new Vector2(720f, 340f));
            UiKit.Text(sheet, "시작 화면으로 나갈까요?\n<size=20>오늘 한 일은 저장되지 않습니다.</size>", new Vector2(50f, -94f), new Vector2(620f, 110f), 30, UiKit.Ink, TextAnchor.MiddleCenter);
            _kit.Button(sheet, "더 일하기", new Vector2(50f, -224f), new Vector2(300f, 78f), () => Open(MenuPage.Pause));
            _kit.Button(sheet, "나가기", new Vector2(370f, -224f), new Vector2(300f, 78f), () => Send(GameInputCommandType.ReturnToTitle), true);
        }

        private void BuildToast(Transform canvas)
        {
            var toast = UiKit.Box(canvas, "Toast", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(980f, 92f));
            UiKit.Paint(toast, new Color(0.1f, 0.08f, 0.07f, 0.88f), UiKit.Round);
            _toastText = UiKit.Write(UiKit.Fill(toast, "Text", 14f), "", 25, UiKit.Paper, TextAnchor.MiddleCenter);
            _toastText.supportRichText = true;
            _toast = Group(toast, new Vector2(0f, -60f));
        }

        private void Notice(string text, float seconds)
        {
            _toastText.text = text;
            _toastTime = seconds;
        }

        // ---------- 화면 바꾸기 ----------

        private void Open(MenuPage page)
        {
            if (page == MenuPage.Settings && _page != MenuPage.Settings) _back = _page == MenuPage.Pause ? MenuPage.Pause : MenuPage.Title;
            bool leaving = _page == MenuPage.Dress || _page == MenuPage.Settings;
            if (leaving && page != _page) GameSettings.Save();
            _page = page;
            _pageFrame = Time.frameCount;
            bool title = page == MenuPage.Title || page == MenuPage.Create || page == MenuPage.Join || page == MenuPage.Credits || (page == MenuPage.Settings && _back == MenuPage.Title);
            bool pause = page == MenuPage.Pause || page == MenuPage.Leave || (page == MenuPage.Settings && _back == MenuPage.Pause);
            _menu.Set(title);
            _shade.Set(title);
            _pause.Set(pause);
            _dim.Set(pause);
            foreach (var pair in _sheets) pair.Value.Set(pair.Key == page);
            if (Session.Mode == SessionMode.Title) Stage.Dress(page == MenuPage.Dress);
            Session.MenuOpen = page != MenuPage.None && Session.Mode == SessionMode.Playing;
            if (page == MenuPage.Settings) ShowSettings();
            else if (page == MenuPage.Dress) ShowStyle();
            else if (page == MenuPage.Credits)
            {
                _credits.verticalNormalizedPosition = 1f;
                _creditsHeld = false;
            }
            else if (page == MenuPage.Join && Root != null)
            {
                if (string.IsNullOrEmpty(_joinCode.text)) _joinCode.text = Root.UI.GameMenu.JoinAddress ?? "";
                Net.Room.Refresh(true);
            }
        }

        private void Back() => Open(_page == MenuPage.Settings ? _back : _page == MenuPage.Leave ? MenuPage.Pause : MenuPage.Title);

        private void Resume()
        {
            Open(MenuPage.None);
            if (Session.Player != null) Session.Player.Lock();
        }

        // ---------- 매 프레임 ----------

        // PlayerController가 Esc로 마우스를 푼 다음에 본다.
        private void LateUpdate()
        {
            if (_menu == null || Session == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool playing = Session.Mode == SessionMode.Playing;
            if (playing && !_playing) StartPlaying();
            _playing = playing;
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && Time.frameCount > _pageFrame;
            if (playing) Playing(escape);
            else Title(escape);
            DrawLogo(playing, dt);
            _veil.color = new Color(0f, 0f, 0f, Stage.Veil);
            _veil.enabled = Stage.Veil > 0.001f;
            _barTop.sizeDelta = _barBottom.sizeDelta = new Vector2(0f, 118f * Mathf.SmoothStep(0f, 1f, Stage.Bars));
            _skip.Set(!playing && Stage.InIntro && !Stage.LogoOut);
            _toastTime -= dt;
            _toast.Set(_toastTime > 0f);
            foreach (var group in _groups) group.Update(dt);
        }

        private void Title(bool escape)
        {
            if (!Stage.LogoOut || (Stage.Veil >= 1f && _page == MenuPage.None)) return;
            if (_page == MenuPage.None)
            {
                Open(MenuPage.Title);
                if (Net != null && !string.IsNullOrEmpty(Net.EndReasonKey)) Notice(Reason(Net.EndReasonKey), 9f);
            }
            else if (escape && _page != MenuPage.Title) Back();
            if (Root == null) return;
            if (_page == MenuPage.Create) ShowCreate();
            else if (_page == MenuPage.Join) ShowJoin();
            else if (_page == MenuPage.Credits) RollCredits();
        }

        private void ShowCreate()
        {
            var menu = Root.UI.GameMenu;
            for (int i = 0; i < 2; i++) _kindFaces[i].color = (int)menu.Session == i ? UiKit.Tape : UiKit.PaperDark;
            bool closing = Net.State == NetState.Closing;
            _createStart.interactable = !closing;
            string reason = Net.EndReasonKey == NetProtocol.ReasonNoPort ? Reason(Net.EndReasonKey) : null;
            _createNote.text = closing ? "앞의 연결을 끝내는 중입니다..." : reason ?? (menu.Session == SessionKind.Multi ? "시작하면 방이 목록에 올라갑니다. 친구는 '방 들어가기'에서 골라 들어오면 됩니다." : "근무는 8분씩 여덟 번입니다.");
            _createNote.color = reason != null ? UiKit.Bad : UiKit.Soft;
        }

        private void ShowJoin()
        {
            var menu = Root.UI.GameMenu;
            bool busy = Net.IsClient;
            ShowRooms(busy);
            _joinCode.interactable = !busy;
            _joinLabel.text = busy ? "그만두기" : "들어가기";
            string reason = !string.IsNullOrEmpty(menu.JoinError) ? menu.JoinError : Net.EndReasonKey;
            if (busy) _joinNote.text = Net.State == NetState.Loading ? $"물류센터를 받는 중입니다. {Mathf.RoundToInt(Net.LoadProgress * 100f)}%" : "방을 찾아가는 중입니다" + new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);
            else _joinNote.text = Net.State == NetState.Closing ? "앞의 연결을 끝내는 중입니다..." : string.IsNullOrEmpty(reason) ? "" : Reason(reason);
            _joinNote.color = busy ? UiKit.Good : UiKit.Bad;
        }

        // 가만히 두면 저절로 올라간다. 마우스 휠을 쓰면 멈춘다.
        private void RollCredits()
        {
            var mouse = Mouse.current;
            if (mouse != null && (Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f || mouse.leftButton.isPressed)) _creditsHeld = true;
            float hidden = _credits.content.rect.height - _credits.viewport.rect.height;
            if (_creditsHeld || hidden <= 1f || Time.frameCount - _pageFrame < 90) return;
            _credits.verticalNormalizedPosition = Mathf.Max(0f, _credits.verticalNormalizedPosition - Time.unscaledDeltaTime * 34f / hidden);
        }

        private void StartPlaying()
        {
            Open(MenuPage.None);
            _toastTime = 0f;
            if (Session.Player != null) Session.Player.Lock();
            if (Net != null && Net.IsHost) _roomNotice = true;
        }

        private bool _roomNotice;
        private int _lastHost = -1;

        private void Playing(bool escape)
        {
            bool locked = Session.Player != null && Session.Player.CursorLocked;
            if (_page == MenuPage.None)
            {
                if (!locked && !Session.Player.Typing) Open(MenuPage.Pause);
            }
            else if (escape)
            {
                if (_page == MenuPage.Pause) Resume();
                else Back();
            }
            if (_page == MenuPage.Pause) ShowCrew();
            if (Net == null) return;
            // 방 코드가 정해지면 알린다. 버스 전광판(SYS-16 3번)을 만들기 전까지 쓰는 방법이다.
            if (_roomNotice && !string.IsNullOrEmpty(Net.RoomAddress) && Net.Reach != NetRoomReach.Opening)
            {
                _roomNotice = false;
                if (Net.Relayed) Notice($"공개방  <color=#FFB25A>{Net.Room.Name}</color>를 열었습니다.   방 코드  <color=#FFB25A>{Net.RoomAddress}</color>", 12f);
                else Notice($"방 코드  <color=#FFB25A>{Net.RoomAddress}</color>" + (Net.RoomCodeCopied ? "   복사했습니다. 친구에게 보내 주세요." : "   Esc 메뉴에서 복사할 수 있습니다."), 12f);
            }
            if (Net.HostChangedSlot >= 0 && Net.HostChangedSlot != _lastHost)
            {
                _lastHost = Net.HostChangedSlot;
                Notice($"방장이 플레이어 {_lastHost + 1}로 바뀌었습니다.", 6f);
            }
        }

        private void ShowCrew()
        {
            bool online = Net != null && Net.Online;
            if (_copyButton.activeSelf != online) _copyButton.SetActive(online);
            if (!online) _roomText.text = "혼자 일하는 중\n<size=20><color=#80725F>메뉴가 열려 있는 동안 멈춰 있습니다.</color></size>";
            else
            {
                _roomText.text = $"<size=36>{(string.IsNullOrEmpty(Net.RoomAddress) ? "방 코드를 만드는 중..." : Net.RoomAddress)}</size>\n<size=19><color=#80725F>{PortText()}</color></size>";
                _copyLabel.text = Net.RoomCodeCopied ? "복사됨" : "코드 복사";
            }
            var text = new StringBuilder();
            var sim = Session.Sim;
            if (sim != null)
                foreach (var p in sim.State.Players)
                {
                    if (!p.Present && p.ReserveTimer <= 0f) continue;
                    text.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Color.Lerp(StyleCatalog.Vests[p.Style.Safe().Vest], Color.black, 0.25f))).Append(">●</color>  플레이어 ").Append(p.Id + 1);
                    text.Append(p.Id == Session.LocalPlayerId ? " (나)" : p.Present ? "" : $" - 끊김. 자리를 {Mathf.CeilToInt(p.ReserveTimer)}초 동안 맡아 둡니다").Append('\n');
                }
            _crewText.text = text.ToString();
        }

        private string PortText()
        {
            if (!Net.IsHost) return Net.Relayed ? $"{Net.Room.Name}에 들어와 있습니다." : "들어온 방의 코드입니다.";
            switch (Net.Reach)
            {
                case NetRoomReach.Opening: return "인터넷에서 들어올 길을 여는 중입니다...";
                case NetRoomReach.Internet: return Net.Relayed ? $"공개방 '{Net.Room.Name}'. 방 목록이나 이 코드로 들어올 수 있습니다." : "인터넷 어디서나 이 코드로 들어올 수 있습니다.";
                case NetRoomReach.LanOnly: return "접속 서버에 닿지 못해 지금은 같은 공유기에서만 들어올 수 있습니다.\n인터넷을 확인하고 방을 다시 만들어 주세요.";
                default: return "";
            }
        }

        private static string Reason(string key)
        {
            switch (key)
            {
                case "KEY_UI_Join_BadAddress": return "방 코드가 맞지 않습니다. 다시 확인해 주세요.";
                case NetProtocol.ReasonVersion: return "게임 버전이 방장과 다릅니다. 같은 버전으로 들어와 주세요.";
                case NetProtocol.ReasonFull: return "방이 꽉 찼습니다.";
                case NetProtocol.ReasonNoGame: return "방이 아직 시작하지 않았습니다. 잠시 뒤에 다시 들어와 주세요.";
                case NetProtocol.ReasonClosed: return "방장이 나가서 하루가 끝났습니다.";
                case NetProtocol.ReasonLost: return "연결이 끊겼습니다.";
                case NetProtocol.ReasonDesync: return "방장과 게임 상태가 계속 어긋나서 연결을 끊었습니다.";
                case NetProtocol.ReasonSameToken: return "이 컴퓨터는 이미 그 방에 들어가 있습니다.";
                case NetProtocol.ReasonNoPort: return "방을 열 네트워크 포트를 찾지 못했습니다. 다른 프로그램을 끄고 다시 해 보세요.";
                case NetProtocol.ReasonNoRoom: return "그 방이 없습니다. 이미 닫혔거나 코드가 다릅니다.";
                case NetProtocol.ReasonNoService: return "접속 서버에 닿지 못했습니다. 인터넷 연결을 확인하고 다시 해 주세요.";
                default: return "방에 들어가지 못했습니다. 코드와 인터넷 연결을 확인해 주세요.";
            }
        }

        // 제목이 도장처럼 쿵 찍힌다.
        private void DrawLogo(bool playing, float dt)
        {
            bool show = !playing && Stage.LogoOut && (_logoTime >= 0f || Stage.Veil < 1f) && _page != MenuPage.Dress;
            if (_logo.gameObject.activeSelf != show) _logo.gameObject.SetActive(show);
            if (!show) return;
            if (_logoTime < 0f)
            {
                _logoTime = 0f;
                _kit.Sound.Stamp();
            }
            _logoTime += dt;
            float k = Mathf.Clamp01(_logoTime / 0.22f), settle = Mathf.Exp(-Mathf.Max(0f, _logoTime - 0.22f) * 9f) * Mathf.Sin(Mathf.Max(0f, _logoTime - 0.22f) * 26f);
            _logo.localScale = Vector3.one * (Mathf.Lerp(2.1f, 1f, k * k) + settle * 0.05f);
        }
    }
}
