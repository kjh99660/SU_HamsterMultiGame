using System;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts
{
    // 꾸미기 송장 안의 진열대. 한 번에 9칸만 만들고 모양과 색을 바꿔 쓴다.
    internal sealed class WardrobeView
    {
        private enum Section { Coat, Vest, Hat, Extra }

        private sealed class Tile
        {
            public RectTransform Root;
            public RawImage Icon;
            public Text Name;
            public Image Back;
            public GameObject Check, None;
        }

        private readonly UiKit _kit;
        private readonly TitleStage _stage;
        private readonly Tile[] _tiles = new Tile[9];
        private readonly GameObject[] _rings = new GameObject[HamsterStyle.HatColors];
        private readonly Image[] _tabs = new Image[4], _versions = new Image[2];
        private readonly Text _caption, _note;
        private readonly RectTransform _palette;
        private readonly Texture2D _atlas;
        private static readonly Vector2 Top = new Vector2(0f, 1f);
        private static readonly Vector2 Middle = Vector2.one * 0.5f;
        private static readonly Color Selected = new Color32(255, 222, 166, 255);
        private static readonly Color Mark = new Color32(22, 139, 118, 255);
        private Section _section;
        private int _color, _pattern;
        private bool Patterns => GameSettings.Style.Pattern != 0;

        public WardrobeView(UiKit kit, TitleStage stage, RectTransform sheet, Action done)
        {
            _kit = kit;
            _stage = stage;
            _atlas = Resources.Load<Texture2D>("Chorong/Wardrobe");
            _versions[0] = Tab(sheet, "Ver.1   털색", 48, 88, 326, 57, () => Version(false));
            _versions[1] = Tab(sheet, "Ver.2   무늬", 386, 88, 326, 57, () => Version(true));
            var labels = new[] { "털", "조끼", "모자", "소품" };
            for (int i = 0; i < labels.Length; i++)
            {
                var section = (Section)i;
                _tabs[i] = Tab(sheet, labels[i], 48 + 168 * i, 158, 160, 50,
                    () => { _section = section; Refresh(); });
            }
            _caption = UiKit.Text(sheet, "", new Vector2(50, -218), new Vector2(660, 42), 23, UiKit.TapeDark);
            for (int i = 0; i < _tiles.Length; i++) _tiles[i] = Item(sheet, i);
            _palette = UiKit.Box(sheet, "Accessory colors", Top, new Vector2(50, -652), new Vector2(660, 56));
            for (int i = 0; i < _rings.Length; i++)
            {
                int color = i;
                kit.Swatch(_palette, StyleCatalog.HatColors[i], new Vector2(6 + 66 * i, 0), 49f, () =>
                {
                    var style = GameSettings.Style;
                    style.HatColor = color;
                    Apply(style);
                }, out _rings[i]);
            }
            _note = UiKit.Text(sheet, "", new Vector2(50, -714), new Vector2(660, 36), 18, UiKit.Soft, TextAnchor.MiddleCenter, false);
            kit.Button(sheet, "아무거나", new Vector2(50, -764), new Vector2(230, 84), Shuffle);
            kit.Button(sheet, "다 골랐어요", new Vector2(300, -764), new Vector2(410, 84), done, true);
        }

        private Image Tab(Transform parent, string label, float x, float y, float width, float height, Action click)
        {
            var root = UiKit.Box(parent, label, Top, new Vector2(x,-y), new Vector2(width,height));
            var bg = UiKit.Paint(root, UiKit.PaperDark, UiKit.Round, true);
            UiKit.Write(UiKit.Fill(root,"Label"),label,23,UiKit.Ink,TextAnchor.MiddleCenter);
            Press(root, root, bg, click, 0.025f);
            return bg;
        }

        private void Press(RectTransform root, RectTransform body, Image bg, Action click, float grow)
        {
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { _kit.Sound.Tap(); click(); });
            var hover = root.gameObject.AddComponent<UiHover>();
            hover.Body = body;
            hover.Entered = _kit.Sound.Tick;
            hover.Grow = grow;
        }

        private Tile Item(Transform parent, int i)
        {
            var tile = new Tile();
            var root = tile.Root = UiKit.Box(parent, "Item " + i, Top, Vector2.zero, new Vector2(210, 140));
            var body = UiKit.Fill(root, "Body");
            tile.Back = UiKit.Paint(body, Color.clear, UiKit.Round, true);
            var icon = UiKit.Box(body, "Model", Middle, new Vector2(0, 12), Vector2.one * 110);
            tile.Icon = icon.gameObject.AddComponent<RawImage>();
            tile.Icon.raycastTarget = false;
            tile.Icon.texture = _atlas;
            var none = UiKit.Box(body, "Remove", Middle, new Vector2(0, 14), Vector2.one * 66);
            tile.None = none.gameObject;
            UiKit.Paint(none, UiKit.Soft, UiKit.Circle);
            UiKit.Paint(UiKit.Fill(none,"Center",5), UiKit.Paper, UiKit.Circle);
            Stroke(none, 0, 0, 64, 45, UiKit.Soft);
            var label = UiKit.Box(body, "Name", new Vector2(.5f,0), new Vector2(0,3), new Vector2(204,30));
            tile.Name = UiKit.Write(label, "", 19, UiKit.Ink, TextAnchor.MiddleCenter);
            var check = UiKit.Box(body,"Worn", Vector2.one, new Vector2(-12,-12), Vector2.one*32);
            tile.Check = check.gameObject;
            UiKit.Paint(check, Mark, UiKit.Circle);
            Stroke(check,-5,-2,11,-45,Color.white);
            Stroke(check,3,1,17,45,Color.white);
            Press(root,body,tile.Back,()=> Choose(i),.08f);
            return tile;
        }

        private static void Stroke(Transform root,float x,float y,float width,float angle,Color color)
        {
            var r = UiKit.Box(root,"Line",Middle,new Vector2(x,y),new Vector2(width,4));
            r.localRotation = Quaternion.Euler(0,0,angle);
            UiKit.Paint(r,color);
        }

        public void Open()
        {
            _section = Section.Coat;
            _color = Mathf.Clamp(PlayerPrefs.GetInt("hm_last_color",0),0,HamsterStyle.Furs-1);
            _pattern = Mathf.Clamp(PlayerPrefs.GetInt("hm_last_pattern",0),0,HamsterStyle.Patterns-1);
            Remember(GameSettings.Style);
            Refresh();
        }

        private void Remember(HamsterStyle s)
        {
            if (s.Pattern > 0) _pattern = s.Pattern - 1;
            else _color = s.Fur;
        }

        private void Version(bool patterns)
        {
            _section = Section.Coat;
            var s = GameSettings.Style;
            s.Fur = patterns ? HamsterStyle.Furs + _pattern : _color;
            Apply(s);
        }

        private void Choose(int i)
        {
            var s = GameSettings.Style;
            switch (_section)
            {
                case Section.Coat: s.Fur = (Patterns ? HamsterStyle.Furs : 0) + i; break;
                case Section.Vest: s.Vest = i; break;
                case Section.Hat: s.Hat = i; break;
                case Section.Extra: s.Extra = i; break;
            }
            Apply(s);
        }

        private void Shuffle()
        {
            int Pick(int max) => UnityEngine.Random.Range(0, max);
            Apply(new HamsterStyle
            {
                Fur = Patterns ? HamsterStyle.Furs + Pick(HamsterStyle.Patterns) : Pick(HamsterStyle.Furs),
                Vest = Pick(HamsterStyle.Vests), Hat = Pick(HamsterStyle.Hats),
                HatColor = Pick(HamsterStyle.HatColors), Extra = Pick(HamsterStyle.Extras)
            });
        }

        private void Apply(HamsterStyle next)
        {
            if (!GameSettings.Style.Same(next))
            {
                GameSettings.Style = next;
                Remember(next);
                PlayerPrefs.SetInt("hm_last_pattern", _pattern);
                PlayerPrefs.SetInt("hm_last_color", _color);
                _stage.Restyle();
            }
            Refresh();
        }

        private static void Highlight(Image[] group,int index)
        {
            for(int i=0; i<group.Length; i++)
            {
                group[i].color = i==index ? UiKit.TapeDark : UiKit.PaperDark;
                group[i].GetComponentInChildren<Text>(true).color = i==index ? Color.white : UiKit.Ink;
            }
        }

        private void Refresh()
        {
            var s = GameSettings.Style;
            Highlight(_versions, Patterns ? 1 : 0);
            Highlight(_tabs, (int)_section);
            bool extras = _section == Section.Extra;
            bool accessory = _section == Section.Hat || extras;
            _palette.gameObject.SetActive(accessory);
            for (int i=0;i<_rings.Length;i++) _rings[i].SetActive(i == s.HatColor);
            string[] names;
            int selected, first;
            switch (_section)
            {
                case Section.Vest: names = StyleCatalog.VestNames; selected = s.Vest; first = 17; break;
                case Section.Hat: names = StyleCatalog.HatNames; selected = s.Hat; first = 25 + s.HatColor * 9 - 1; break;
                case Section.Extra: names = StyleCatalog.ExtraNames; selected = s.Extra; first = 30 + s.HatColor * 9 - 1; break;
                default:
                    names = Patterns ? StyleCatalog.PatternNames : StyleCatalog.FurNames;
                    selected = Patterns ? s.Pattern - 1 : s.Fur;
                    first = Patterns ? HamsterStyle.Furs : 0;
                    break;
            }
            _caption.text = "선택한 모습   ·   " + names[selected];
            _note.text = accessory && s.Extra != 0 && !StyleCatalog.TintableExtra(s.Extra) ?
                "모자 색   ·   " + StyleCatalog.HatColorNames[s.HatColor] + "      " + StyleCatalog.ExtraNames[s.Extra] + " 색은 고정이에요." :
                accessory ? "모자와 소품 색   ·   " + StyleCatalog.HatColorNames[s.HatColor] :
                _section == Section.Vest ? "친구와 조끼 색이 겹치면 먼저 온 순서에 따라 다음 색으로 바뀌어요." :
                "버전을 바꾸면 마지막으로 고른 털색과 무늬를 비교할 수 있어요.";
            for (int i=0;i<_tiles.Length;i++)
            {
                var item = _tiles[i];
                bool show = i < names.Length;
                item.Root.gameObject.SetActive(show);
                if (!show) continue;
                float pitch = extras ? 129 : accessory ? 185 : 149;
                item.Root.anchoredPosition = new Vector2(48 + (i % 3) * 224, -263 - (i / 3) * pitch);
                item.Root.sizeDelta = new Vector2(214, pitch-8);
                item.Icon.rectTransform.sizeDelta = Vector2.one * (extras ? 92 : accessory ? 140 : 107);
                item.Name.text = names[i];
                item.Check.SetActive(i == selected);
                item.Back.color = i == selected ? Selected : new Color(1f,1f,1f,.32f);
                item.None.SetActive(accessory && i==0);
                item.Icon.gameObject.SetActive(!(accessory && i==0));
                // 아이콘을 다른 탭에서도 재사용하므로 텍스처와 UV를 함께 갱신한다.
                bool helmet = _section == Section.Hat && i == 1;
                bool paletteStrip = extras ? StyleCatalog.TintableExtra(i) : _section == Section.Hat && i > 1;
                string model = _section == Section.Hat ? StyleCatalog.HatItem(i) : extras ? StyleCatalog.FaceItem(i) : null;
                int id = first + i;
                item.Icon.color = helmet ? (Color)StyleCatalog.HatColors[s.HatColor] : Color.white;
                item.Icon.texture = model == null ? _atlas : Resources.Load<Texture2D>("Chorong/" + model + "_Icon");
                item.Icon.uvRect = model == null ? new Rect(id%16/16f, id/16/8f, 1/16f, 1/8f) :
                    paletteStrip ? new Rect((float)s.HatColor / HamsterStyle.HatColors, 0, 1f / HamsterStyle.HatColors, 1) :
                    new Rect(0, 0, 1, 1);
            }
        }
    }
}
