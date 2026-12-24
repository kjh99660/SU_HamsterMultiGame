using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Assets.Scripts
{
    // 화면(uGUI)을 코드로 만드는 도구. 모양은 택배 송장이다: 크림색 종이, 주황 테이프, 먹색 글자, 바코드.
    // 글꼴: Assets/Resources/Fonts/UI 에 글꼴을 넣으면 그것을 쓰고, 없으면 윈도우의 맑은 고딕을 쓴다.
    // 자리는 1920 x 1080을 기준으로 적는다.
    public sealed class UiKit
    {
        public static readonly Color Paper = new Color32(252, 246, 230, 255), PaperDark = new Color32(238, 226, 200, 255), Ink = new Color32(44, 40, 44, 255), Soft = new Color32(128, 114, 100, 255), PaperLit = new Color32(250, 206, 150, 255);
        public static readonly Color Tape = new Color32(244, 130, 40, 255), TapeDark = new Color32(206, 92, 22, 255), Good = new Color32(60, 150, 84, 255), Bad = new Color32(204, 58, 44, 255);

        private static Font _font;
        private static Sprite _round, _soft, _circle, _fade;

        public UiSound Sound;

        // ---------- 바탕 ----------

        public static Canvas Canvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        // 마우스와 키보드로 단추를 누르게 한다. 씬에 이미 있으면 그대로 쓴다.
        public static void EnsureEvents(Transform parent)
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<Font>("Fonts/UI");
                if (_font == null) _font = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 32);
                return _font;
            }
        }

        // ---------- 그림 ----------

        private static Sprite Draw(string name, int width, int height, float border, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f))));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        // 모서리가 둥근 네모의 가장자리까지 거리(안쪽이 음수)
        private static float Edge(float x, float y, float size, float radius)
        {
            float half = size * 0.5f, dx = Mathf.Abs(x - half) - (half - radius), dy = Mathf.Abs(y - half) - (half - radius);
            return new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
        }

        public static Sprite Round => _round != null ? _round : _round = Draw("Ui round", 48, 48, 16f, (x, y) => 0.5f - Edge(x, y, 48f, 12f));
        public static Sprite Shadow => _soft != null ? _soft : _soft = Draw("Ui shadow", 96, 96, 40f, (x, y) => Mathf.Pow(Mathf.Clamp01(-Edge(x, y, 96f, 30f) / 26f), 1.4f));
        public static Sprite Circle => _circle != null ? _circle : _circle = Draw("Ui circle", 64, 64, 0f, (x, y) => 31.5f - new Vector2(x - 32f, y - 32f).magnitude);
        public static Sprite Fade => _fade != null ? _fade : _fade = Draw("Ui fade", 128, 2, 0f, (x, y) => Mathf.SmoothStep(1f, 0f, x / 128f));

        // ---------- 조각 ----------

        // anchor와 pivot이 같다. at은 그 점에서의 거리, size는 크기다.
        public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Fill(Transform parent, string name, float inset = 0f)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
            return rect;
        }

        public static Image Paint(RectTransform rect, Color color, Sprite sprite = null, bool blocks = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            image.raycastTarget = blocks;
            return image;
        }

        public static Text Write(RectTransform rect, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = true)
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.12f;
            label.raycastTarget = false;
            return label;
        }

        public static Text Text(Transform parent, string text, Vector2 at, Vector2 size, int font, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = true) =>
            Write(Box(parent, "Text", new Vector2(0f, 1f), at, size), text, font, color, align, bold);

        // 종이 한 장: 그림자, 종이, 위쪽 주황 테이프와 제목. 안의 것은 왼쪽 위가 원점이다.
        public static RectTransform Sheet(Transform parent, string title, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var root = Box(parent, title, anchor, at, size);
            var shadow = Fill(root, "Shadow", -26f);
            shadow.anchoredPosition += new Vector2(0f, -10f);
            Paint(shadow, new Color(0f, 0f, 0f, 0.5f), Shadow);
            Paint(Fill(root, "Paper"), Paper, Round, true);
            var tape = Box(root, "Tape", new Vector2(0f, 1f), new Vector2(36f, 20f), new Vector2(330f, 74f));
            tape.localRotation = Quaternion.Euler(0f, 0f, 1.6f);
            Paint(tape, Tape);
            Write(Fill(tape, "Title"), title, 34, Color.white, TextAnchor.MiddleCenter);
            Barcode(root, new Vector2(1f, 1f), new Vector2(-40f, -28f), 150f, 40f, title.Length * 7 + 3, new Color(Ink.r, Ink.g, Ink.b, 0.55f));
            return root;
        }

        // 송장의 바코드 무늬
        public static RectTransform Barcode(Transform parent, Vector2 anchor, Vector2 at, float width, float height, int seed, Color color)
        {
            var root = Box(parent, "Barcode", anchor, at, new Vector2(width, height));
            float x = 0f;
            for (int i = 0; x < width - 7f; i++)
            {
                float bar = 2f + (seed * 31 + i * i * 7 + i * 13) % 5;
                Paint(Box(root, "Bar", new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(bar, height)), color);
                x += bar + 2f + (seed + i * 5) % 4;
            }
            return root;
        }

        // ---------- 누르는 것 ----------

        private Button Press(RectTransform rect, Graphic target, Action click, bool stamp)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = target;
            button.onClick.AddListener(() =>
            {
                if (stamp) Sound.Stamp();
                else Sound.Tap();
                click();
            });
            return button;
        }

        // 메뉴의 송장 단추. 왼쪽 번호표, 이름, 오른쪽 바코드. 올리면 옆으로 밀려 나온다.
        public Button MenuLabel(Transform parent, int number, string text, Vector2 at, Action click)
        {
            var root = Box(parent, text, new Vector2(0f, 1f), at, new Vector2(460f, 76f));
            Paint(root, Color.clear, null, true);
            var body = Fill(root, "Body");
            var shadow = Fill(body, "Shadow", -14f);
            shadow.anchoredPosition += new Vector2(0f, -6f);
            Paint(shadow, new Color(0f, 0f, 0f, 0.42f), Shadow);
            var paper = Paint(Fill(body, "Paper"), Paper, Round);
            var stub = Box(body, "Stub", new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(60f, 60f));
            var stubPaint = Paint(stub, PaperDark, Round);
            var stubText = Write(Fill(stub, "Number"), number.ToString(), 32, TapeDark, TextAnchor.MiddleCenter);
            var name = Write(Box(body, "Name", new Vector2(0f, 0.5f), new Vector2(92f, 0f), new Vector2(270f, 60f)), text, 31, Ink);
            Barcode(body, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), 74f, 38f, number * 11 + 5, new Color(Ink.r, Ink.g, Ink.b, 0.5f));
            var hover = root.gameObject.AddComponent<UiHover>();
            hover.Body = body;
            hover.Slide = 26f;
            hover.Entered = Sound.Tick;
            hover.Changed = on =>
            {
                paper.color = on ? Tape : Paper;
                stubPaint.color = on ? Color.white : PaperDark;
                stubText.color = TapeDark;
                name.color = on ? Color.white : Ink;
            };
            return Press(root, paper, click, false);
        }

        // 보통 단추. strong이면 주황, 아니면 종이색이다. 글을 돌려주어 나중에 바꿀 수 있다.
        public Button Button(Transform parent, string text, Vector2 at, Vector2 size, Action click, out Text label, bool strong = false)
        {
            var root = Box(parent, text, new Vector2(0f, 1f), at, size);
            Paint(root, Color.clear, null, true);
            var body = Fill(root, "Body");
            var face = Paint(body, strong ? Tape : PaperDark, Round);
            label = Write(Fill(body, "Label"), text, Mathf.RoundToInt(Mathf.Min(30f, size.y * 0.44f)), strong ? Color.white : Ink, TextAnchor.MiddleCenter);
            var hover = root.gameObject.AddComponent<UiHover>();
            hover.Body = body;
            hover.Entered = Sound.Tick;
            hover.Changed = on => face.color = strong ? (on ? TapeDark : Tape) : (on ? PaperLit : PaperDark);
            return Press(root, face, click, strong);
        }

        public Button Button(Transform parent, string text, Vector2 at, Vector2 size, Action click, bool strong = false) => Button(parent, text, at, size, click, out _, strong);

        // 색 고르기의 동그라미. 고른 것에는 테두리가 생긴다(Ring을 켠다).
        public Button Swatch(Transform parent, Color color, Vector2 at, float size, Action click, out GameObject ring)
        {
            var root = Box(parent, "Swatch", new Vector2(0f, 1f), at, Vector2.one * size);
            Paint(root, Color.clear, null, true);
            var body = Fill(root, "Body");
            var mark = Fill(body, "Ring", -6f);
            Paint(mark, Tape, Circle);
            Paint(Fill(body, "Rim", -1f), Paper, Circle);
            var face = Paint(Fill(body, "Color", 3f), color, Circle);
            ring = mark.gameObject;
            var hover = root.gameObject.AddComponent<UiHover>();
            hover.Body = body;
            hover.Grow = 0.14f;
            hover.Entered = Sound.Tick;
            return Press(root, face, click, false);
        }

        public Slider Slider(Transform parent, Vector2 at, float width, float min, float max, float value, Action<float> changed)
        {
            var root = Box(parent, "Slider", new Vector2(0f, 1f), at, new Vector2(width, 44f));
            Paint(root, Color.clear, null, true);
            var track = Fill(root, "Track");
            track.offsetMin = new Vector2(0f, 15f);
            track.offsetMax = new Vector2(0f, -15f);
            Paint(track, PaperDark, Round);
            var fillArea = Fill(root, "Fill area");
            fillArea.offsetMin = new Vector2(0f, 15f);
            fillArea.offsetMax = new Vector2(0f, -15f);
            var fill = Fill(fillArea, "Fill");
            Paint(fill, Tape, Round);
            var handleArea = Fill(root, "Handle area");
            handleArea.offsetMin = new Vector2(18f, 0f);
            handleArea.offsetMax = new Vector2(-18f, 0f);
            var handle = Fill(handleArea, "Handle");
            handle.sizeDelta = new Vector2(40f, -4f);
            var knob = Paint(handle, Ink, Circle, true);
            Paint(Fill(handle, "Dot", 11f), Paper, Circle);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.targetGraphic = knob;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => changed(v));
            return slider;
        }

        public InputField Input(Transform parent, Vector2 at, Vector2 size, string hint, int limit)
        {
            var root = Box(parent, "Input", new Vector2(0f, 1f), at, size);
            var frame = Paint(root, Ink, Round, true);
            Paint(Fill(root, "Paper", 3f), Color.white, Round);
            var area = Fill(root, "Area", 8f);
            area.offsetMin = new Vector2(24f, 8f);
            area.offsetMax = new Vector2(-24f, -8f);
            var placeholder = Write(Fill(area, "Hint"), hint, 26, new Color(Soft.r, Soft.g, Soft.b, 0.75f), TextAnchor.MiddleLeft, false);
            var text = Write(Fill(area, "Value"), "", 34, Ink);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            area.gameObject.AddComponent<RectMask2D>();
            var field = root.gameObject.AddComponent<InputField>();
            field.transition = Selectable.Transition.None;
            field.targetGraphic = frame;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.characterLimit = limit;
            field.lineType = InputField.LineType.SingleLine;
            field.caretColor = Tape;
            field.customCaretColor = true;
            field.caretWidth = 3;
            field.selectionColor = new Color(1f, 0.7f, 0.35f, 0.6f);
            return field;
        }
    }
}
