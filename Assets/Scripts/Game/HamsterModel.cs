using UnityEngine;

namespace Assets.Scripts
{
    // 발이 원점이고 앞은 z+다. 초롱이와 햄저씨는 각자의 모델을, 식당 주인은 기존 몸을 쓴다.
    // AI는 담당 색의 보호모를 쓰고(P-108), 플레이어만 형광 조끼를 입는다(P-107).
    public sealed class HamsterModel
    {
        public Transform Root;      // 발이 원점
        public Transform Body;      // 걸을 때 흔들리는 몸
        public GameObject Hat;
        private GameObject _extra;
        private HamsterStyle _style;
        private ChorongModel _chorong;
        private BossModel _boss;
        private GameObject Paws;     // 든 것을 받치는 앞발
        public GameObject Cigar;    // 문 담배
        public GameObject Can;      // 자판기 앞의 AI가 마시는 캔
        public float Dizzy;         // 술에 취한 정도 0~1. 볼이 빨갛고 비틀거린다

        public static Vector3 Eye;  // 보는 카메라의 자리. 머리 위 표시가 이쪽을 본다

        private GameObject _blush, _anger, _shoes, _cheeks, _glint;
        private Transform _sign, _signInk;
        private GoodsModel _paint;
        private bool _idle;
        private readonly float _phase = Random.value * 7f;
        private int _idleKind;
        private int _mood;               // 1 환호, -1 풀 죽음, 0 보통
        private float _joy, _gloom;      // 환호하는, 풀 죽은 정도 0~1
        private float _idleFor, _rest;   // 놀고 있은 초, 노는 자세 0~1

        private Vector3 _last;
        private float _walk;
        private HamsterAction _action;

        // 꾸민 모습의 햄스터(플레이어)
        public static HamsterModel Build(Transform parent, GoodsModel paint, HamsterStyle style)
        {
            style = style.Safe();
            var model = Build(parent, paint, StyleCatalog.FurColor(style), null, StyleCatalog.Vests[style.Vest], pattern: style.Pattern);
            model._style = style;
            model.WearHat(paint, style.Hat, StyleCatalog.HatColors[style.HatColor]);
            model.WearExtra(paint, style.Extra, StyleCatalog.HatColors[style.HatColor]);
            return model;
        }

        private void WearHat(GoodsModel paint, int kind, Color32 color)
        {
            if (kind == 0) return;
            Hat = new GameObject("Hat");
            var t = Hat.transform;
            t.SetParent(_chorong.Face, false);
            t.localPosition = Vector3.up * 0.08f;
            var main = paint.Paint(color);
            var cream = paint.Paint(new Color32(250, 244, 228, 255));
            switch (kind)
            {
                case 1:
                    Helmet(t, main);
                    break;
                case 2:
                    Ball(t, 0f, 0.86f, 0.02f, 0.52f, 0.34f, 0.5f, main);
                    GoodsModel.Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.86f, 0.27f), new Vector3(0.36f, 0.012f, 0.32f), new Vector3(8f, 0f, 0f), main);
                    Ball(t, 0f, 0.95f, 0.2f, 0.16f, 0.12f, 0.06f, cream);
                    Ball(t, 0f, 1.03f, 0.02f, 0.06f, 0.04f, 0.06f, cream);
                    break;
                case 3:
                    Ball(t, 0f, 0.9f, 0.01f, 0.54f, 0.42f, 0.52f, main);
                    Ball(t, 0f, 0.84f, 0.02f, 0.59f, 0.15f, 0.57f, cream);
                    Ball(t, 0f, 1.13f, 0f, 0.16f, 0.16f, 0.16f, cream);
                    break;
                case 4:
                    var straw = paint.Paint(new Color32(236, 204, 124, 255));
                    GoodsModel.Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.88f, 0.02f), new Vector3(0.92f, 0.012f, 0.9f), new Vector3(4f, 0f, 0f), straw);
                    Ball(t, 0f, 0.92f, 0.01f, 0.48f, 0.34f, 0.46f, straw);
                    GoodsModel.Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.92f, 0.01f), new Vector3(0.49f, 0.03f, 0.47f), Vector3.zero, main);
                    break;
                default:
                    var gold = paint.Paint(new Color32(255, 206, 58, 255));
                    GoodsModel.Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.95f, 0.01f), new Vector3(0.34f, 0.045f, 0.34f), Vector3.zero, gold);
                    for (int i = 0; i < 6; i++)
                    {
                        var way = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 0.145f;
                        GoodsModel.Part(t, PrimitiveType.Cube, new Vector3(way.x, 1.02f, way.z + 0.01f), new Vector3(0.075f, 0.12f, 0.03f), new Vector3(0f, i * 60f, 0f), gold);
                        Ball(t, way.x, 1.1f, way.z + 0.01f, 0.05f, 0.05f, 0.05f, main);
                    }
                    break;
            }
        }

        private static void Helmet(Transform hat, Material shell)
        {
            Ball(hat, 0f, 0.88f, 0.03f, 0.5f, 0.3f, 0.48f, shell);
            Ball(hat, 0f, 0.86f, 0.2f, 0.4f, 0.05f, 0.3f, shell);
            Ball(hat, 0f, 0.95f, 0.03f, 0.1f, 0.2f, 0.42f, shell);
        }

        private void WearExtra(GoodsModel paint, int kind, Color32 color)
        {
            if (kind == 0) return;
            _extra = new GameObject("Extra");
            var t = _extra.transform;
            t.SetParent(_chorong.Face, false);
            var main = paint.Paint(color);
            var ink = paint.Paint(new Color32(44, 40, 44, 255));
            switch (kind)
            {
                case 1:   // 동그란 안경. 테는 작은 토막을 둥글게 이었다
                    foreach (float s in new[] { -1f, 1f })
                    {
                        for (int i = 0; i < 10; i++)
                        {
                            float a = i * 36f * Mathf.Deg2Rad;
                            GoodsModel.Part(t, PrimitiveType.Cube, new Vector3(s * 0.15f + Mathf.Sin(a) * 0.085f, 0.78f + Mathf.Cos(a) * 0.085f, 0.335f), new Vector3(0.056f, 0.018f, 0.02f), new Vector3(0f, 0f, -i * 36f), ink);
                        }
                        GoodsModel.Part(t, PrimitiveType.Cube, new Vector3(s * 0.26f, 0.78f, 0.22f), new Vector3(0.016f, 0.016f, 0.22f), new Vector3(0f, s * 12f, 0f), ink);
                    }
                    GoodsModel.Part(t, PrimitiveType.Cube, new Vector3(0f, 0.795f, 0.34f), new Vector3(0.14f, 0.018f, 0.02f), Vector3.zero, ink);
                    break;
                case 2:
                    Ball(t, 0f, 0.53f, 0.04f, 0.8f, 0.17f, 0.73f, main);
                    GoodsModel.Part(t, PrimitiveType.Cube, new Vector3(0.14f, 0.4f, 0.395f), new Vector3(0.13f, 0.26f, 0.045f), new Vector3(8f, 0f, 6f), main);
                    GoodsModel.Part(t, PrimitiveType.Cube, new Vector3(0.127f, 0.29f, 0.412f), new Vector3(0.132f, 0.03f, 0.05f), new Vector3(8f, 0f, 6f), paint.Paint(new Color32(250, 244, 228, 255)));
                    break;
                case 3:
                    foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(t, PrimitiveType.Sphere, new Vector3(0.2f + s * 0.075f, 0.985f, 0.06f), new Vector3(0.15f, 0.11f, 0.06f), new Vector3(0f, 0f, s * 24f), main);
                    Ball(t, 0.2f, 0.985f, 0.075f, 0.055f, 0.055f, 0.06f, paint.Paint(new Color32(250, 244, 228, 255)));
                    break;
                default:
                    foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(t, PrimitiveType.Capsule, new Vector3(s * 0.075f, 0.63f, 0.4f), new Vector3(0.05f, 0.08f, 0.04f), new Vector3(0f, 0f, 90f + s * 18f), ink);
                    break;
            }
        }

        public static HamsterModel Build(Transform parent, GoodsModel paint, Color32 fur, Color32? hat, Color32? vest, bool special = false, int pattern = 0)
        {
            var model = new HamsterModel { Root = new GameObject("Hamster").transform };
            model.Root.SetParent(parent, false);
            model._paint = paint;
            var body = model.Body = new GameObject("Body").transform;
            body.SetParent(model.Root, false);
            var black = paint.Paint(new Color32(34, 28, 28, 255));
            if (special) model.BuildSpecialBody(paint, fur, black);
            else model._chorong = new ChorongModel(body, paint.Chorong, fur, vest, pattern);
            var face = model._chorong?.Face ?? body;
            model.Cigar = new GameObject("Cigarette");
            model.Cigar.transform.SetParent(face, false);
            model.Cigar.transform.localPosition = new Vector3(0.04f, 0.61f, 0.4f);
            Cigarette(model.Cigar.transform, paint);
            model.Can = new GameObject("Can");
            model.Can.transform.SetParent(body, false);
            model.Can.transform.localPosition = new Vector3(0.1f, 0.5f, 0.42f);
            paint.Can(model.Can.transform);
            var red = paint.Paint(new Color32(238, 78, 74, 255));
            model._blush = new GameObject("Blush");
            model._blush.transform.SetParent(face, false);
            foreach (float s in new[] { -1f, 1f }) Ball(model._blush.transform, s * 0.17f, 0.65f, 0.27f, 0.13f, 0.09f, 0.08f, red);
            // 화난 얼굴: 이마가 붉고 눈썹이 모인다.
            model._anger = new GameObject("Anger");
            model._anger.transform.SetParent(face, false);
            Ball(model._anger.transform, 0f, 0.76f, 0.09f, 0.52f, 0.36f, 0.46f, red);
            foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(model._anger.transform, PrimitiveType.Cube, new Vector3(s * 0.12f, 0.84f, 0.3f), new Vector3(0.13f, 0.03f, 0.04f), new Vector3(0f, 0f, s * 24f), black);
            foreach (var extra in new[] { model.Cigar, model.Can, model._blush, model._anger }) extra.SetActive(false);
            if (hat.HasValue)
            {
                model.Hat = new GameObject("Hat");
                model.Hat.transform.SetParent(face, false);
                if (!special) model.Hat.transform.localPosition = Vector3.up * 0.08f;
                Helmet(model.Hat.transform, paint.Paint(hat.Value));
            }
            return model;
        }

        internal static HamsterModel BuildBoss(Transform parent, GoodsModel paint, BossModel boss)
        {
            var model = new HamsterModel { Root = new GameObject("Smoking boss").transform, _paint = paint, _boss = boss };
            model.Root.SetParent(parent, false);
            model.Root.localScale = Vector3.one * BossModel.Scale;
            model.Body = Object.Instantiate(Resources.Load<GameObject>("Chorong/Hamjeossi"), model.Root, false).transform;
            if (model.Body.TryGetComponent(out Animator animator)) animator.enabled = false;
            var material = paint.Chorong.BossCoat(false);
            foreach (var part in model.Body.GetComponentsInChildren<Renderer>(true)) part.sharedMaterial = material;
            return model;
        }

        internal void SetHat(bool visible)
        {
            if (Hat == null) return;
            Hat.SetActive(visible);
            if (_boss == null) return;
            foreach (Transform part in Body)
                if (part.name.StartsWith("Comb_")) part.gameObject.SetActive(!visible);
        }

        private void BuildSpecialBody(GoodsModel paint, Color32 fur, Material black)
        {
            var body = Body;
            var coat = paint.Paint(fur);
            var belly = paint.Paint(new Color32(250, 240, 222, 255));
            var pink = paint.Paint(new Color32(236, 158, 150, 255));
            Ball(body, 0f, 0.36f, 0f, 0.68f, 0.68f, 0.62f, coat);
            Ball(body, 0f, 0.33f, 0.09f, 0.52f, 0.54f, 0.5f, belly);
            Ball(body, 0f, 0.7f, 0.05f, 0.56f, 0.48f, 0.52f, coat);
            Ball(body, 0f, 0.63f, 0.2f, 0.42f, 0.26f, 0.28f, belly);      // 볼
            Ball(body, 0f, 0.68f, 0.34f, 0.07f, 0.05f, 0.05f, pink);
            Ball(body, 0f, 0.3f, -0.32f, 0.1f, 0.1f, 0.1f, pink);         // 꼬리
            foreach (float s in new[] { -1f, 1f })
            {
                Ball(body, s * 0.2f, 0.9f, -0.02f, 0.18f, 0.18f, 0.08f, coat);
                Ball(body, s * 0.2f, 0.9f, 0.02f, 0.11f, 0.11f, 0.05f, pink);
                Ball(body, s * 0.13f, 0.76f, 0.27f, 0.08f, 0.1f, 0.05f, black);
                Ball(body, s * 0.16f, 0.04f, 0.1f, 0.18f, 0.09f, 0.26f, pink);
            }
            Paws = new GameObject("Paws");
            Paws.transform.SetParent(body, false);
            foreach (float s in new[] { -1f, 1f }) Ball(Paws.transform, s * 0.22f, 0.42f, 0.32f, 0.14f, 0.12f, 0.2f, coat);
        }

        // 담배 한 개비. 끝이 z+다.
        public static void Cigarette(Transform parent, GoodsModel paint)
        {
            GoodsModel.Part(parent, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.03f), new Vector3(0.028f, 0.06f, 0.028f), new Vector3(90f, 0f, 0f), paint.Paint(new Color32(250, 248, 240, 255)));
            GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.095f), Vector3.one * 0.036f, Vector3.zero, paint.Paint(new Color32(255, 104, 30, 255)));
        }

        // 훔친 운동화를 신는다(SYS-11).
        public void Shod(bool on)
        {
            if (_shoes == null)
            {
                if (!on) return;
                _shoes = new GameObject("Sneakers");
                _shoes.transform.SetParent(Root, false);
                foreach (float s in new[] { -1f, 1f }) LootModel.Shoe(_shoes.transform, new Vector3(s * 0.18f, 0.06f, 0.035f), _paint);
                _shoes.transform.localScale = new Vector3(1.12f, 1f, 1.12f);
            }
            Set(_shoes, on);
        }

        // 해바라기씨를 넣어 불룩한 볼(SYS-14). puff: 부푼 정도 0~1, glint: 눈이 반짝인다
        public void Puff(float puff, bool glint)
        {
            if (_cheeks == null)
            {
                if (puff <= 0f) return;
                var cream = _paint.Paint(new Color32(250, 240, 222, 255));
                _cheeks = new GameObject("Cheeks");
                _cheeks.transform.SetParent(_chorong?.Face ?? Body, false);
                _cheeks.transform.localPosition = new Vector3(0f, 0.6f, 0.17f);
                foreach (float s in new[] { -1f, 1f }) Ball(_cheeks.transform, s * 0.2f, 0f, 0f, 0.27f, 0.22f, 0.27f, cream);
                _glint = new GameObject("Glint");
                _glint.transform.SetParent(_chorong?.Face ?? Body, false);
                foreach (float s in new[] { -1f, 1f }) Ball(_glint.transform, s * 0.165f + 0.012f, 0.79f, 0.275f, 0.035f, 0.04f, 0.03f, _paint.Paint(new Color32(255, 253, 244, 255)));
            }
            Set(_cheeks, puff > 0f);
            Set(_glint, glint);
            if (puff > 0f) _cheeks.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, puff);
        }

        // 지금 상태의 얼굴과 소품
        public void Show(bool cigar, bool can, bool angry)
        {
            Set(Cigar, cigar);
            if (_boss != null) return;   // 볼과 눈썹은 햄저씨 모델에 포함
            Set(Can, can);
            Set(_anger, angry);
            Set(_blush, Dizzy > 0.05f);
        }

        private static void Set(GameObject part, bool on)
        {
            if (part.activeSelf != on) part.SetActive(on);
        }

        private static void Ball(Transform parent, float x, float y, float z, float w, float h, float d, Material material) =>
            GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(w, h, d), Vector3.zero, material);

        // ---------- 놀고 있는 모습(P-209) ----------

        // 할 일이 없는 AI를 멀리서도 알아보게 한다. kind 0: 앉아서 존다(말풍선에 Z). 1: 춤춘다(말풍선에 음표).
        public void Idle(bool on, int kind)
        {
            _idle = on;
            _idleKind = kind;
        }

        private void DrawIdle(float speed)
        {
            _idleFor = _idle ? _idleFor + Time.deltaTime : 0f;
            bool show = _idleFor > 0.7f;   // 일과 일 사이의 짧은 틈에는 깜빡이지 않게 한다
            _rest = Mathf.MoveTowards(_rest, show && speed < 0.3f ? 1f : 0f, Time.deltaTime * 3f);
            if (show && _sign == null) BuildSign();
            if (_sign == null) return;
            if (_sign.gameObject.activeSelf != show) _sign.gameObject.SetActive(show);
            if (!show) return;
            float grow = Mathf.Clamp01((_idleFor - 0.7f) * 5f), beat = Time.time * (_idleKind == 0 ? 1.6f : 7f);
            _sign.position = Root.position + Vector3.up * (1.62f + Mathf.Sin(beat) * 0.04f);
            var away = _sign.position - Eye;
            if (away.sqrMagnitude > 0.01f) _sign.rotation = Quaternion.LookRotation(away);
            _sign.localScale = Vector3.one * grow;
            _signInk.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(beat * (_idleKind == 0 ? 1f : 0.5f)) * (_idleKind == 0 ? 8f : 16f));
            _signInk.localScale = Vector3.one * (1f + Mathf.Sin(beat) * 0.12f);
        }

        private void BuildSign()
        {
            _sign = new GameObject("Idle sign").transform;
            _sign.SetParent(Root, false);
            var white = _paint.Paint(new Color32(255, 253, 244, 255));
            var ink = _paint.Paint(_idleKind == 0 ? new Color32(56, 92, 190, 255) : new Color32(232, 88, 40, 255));
            Ball(_sign, 0f, 0f, 0.05f, 0.72f, 0.56f, 0.06f, white);
            Ball(_sign, 0f, -0.34f, 0.05f, 0.14f, 0.12f, 0.05f, white);
            Ball(_sign, 0f, -0.45f, 0.05f, 0.08f, 0.07f, 0.05f, white);
            _signInk = new GameObject("Ink").transform;
            _signInk.SetParent(_sign, false);
            if (_idleKind == 0)
            {
                Letter(-0.13f, -0.05f, 0.17f, ink);
                Letter(0.11f, 0.05f, 0.25f, ink);
            }
            else
            {
                Ball(_signInk, -0.09f, -0.11f, 0f, 0.15f, 0.11f, 0.03f, ink);
                Ball(_signInk, 0.13f, -0.07f, 0f, 0.15f, 0.11f, 0.03f, ink);
                GoodsModel.Part(_signInk, PrimitiveType.Cube, new Vector3(-0.03f, 0.03f, 0f), new Vector3(0.035f, 0.27f, 0.02f), Vector3.zero, ink);
                GoodsModel.Part(_signInk, PrimitiveType.Cube, new Vector3(0.19f, 0.07f, 0f), new Vector3(0.035f, 0.27f, 0.02f), Vector3.zero, ink);
                GoodsModel.Part(_signInk, PrimitiveType.Cube, new Vector3(0.08f, 0.18f, 0f), new Vector3(0.26f, 0.06f, 0.02f), new Vector3(0f, 0f, 10f), ink);
            }
        }

        // Z 한 글자. size는 높이다.
        private void Letter(float x, float y, float size, Material ink)
        {
            float wide = size * 0.85f, thick = size * 0.2f;
            GoodsModel.Part(_signInk, PrimitiveType.Cube, new Vector3(x, y + size * 0.4f, 0f), new Vector3(wide, thick, 0.02f), Vector3.zero, ink);
            GoodsModel.Part(_signInk, PrimitiveType.Cube, new Vector3(x, y - size * 0.4f, 0f), new Vector3(wide, thick, 0.02f), Vector3.zero, ink);
            GoodsModel.Part(_signInk, PrimitiveType.Cube, new Vector3(x, y, 0f), new Vector3(size * 1.02f, thick, 0.02f), new Vector3(0f, 0f, 48f), ink);
        }

        // 근무가 끝났을 때의 기분(P-220). 1: 두 앞발을 들고 폴짝폴짝 뛴다. -1: 고개를 푹 숙인다. 0: 보통
        public void Feel(int mood) => _mood = mood;

        // 앞발을 휘두른다. side: 왼쪽 -1, 오른쪽 1
        public void Slap(float side) => _action.Slap(side);
        internal void Impact(Vector3 push, bool fall) => _action.Impact(push, fall);

        internal void PlayerAction(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Slapped: Slap(e.Amount); break;
                case SimEventType.CrowbarSwung: Slap(1f); break;
                case SimEventType.PlayerHit: Impact(e.To, false); break;
                case SimEventType.PlayerFell:
                case SimEventType.PlayerFlung:
                case SimEventType.PlayerFainted: Impact(e.To, true); break;
            }
        }

        // 꾸미기에서는 골격을 그대로 두고 바뀐 장식만 교체한다.
        internal void BeginPose(HamsterStyle style, int gesture)
        {
            style = style.Safe();
            bool colorChanged = style.HatColor != _style.HatColor;
            var color = StyleCatalog.HatColors[style.HatColor];
            if (style.Hat != _style.Hat || colorChanged)
            {
                RemoveAccessory(ref Hat);
                WearHat(_paint, style.Hat, color);
            }
            if (style.Extra != _style.Extra || colorChanged)
            {
                RemoveAccessory(ref _extra);
                WearExtra(_paint, style.Extra, color);
            }
            _style = style;
            _chorong.BeginPose(style, gesture);
        }

        private static void RemoveAccessory(ref GameObject part)
        {
            if (part == null) return;
            part.SetActive(false);
            Object.Destroy(part);
            part = null;
        }

        internal void BlendPose(float arm, float hand) => _chorong.BlendPose(arm, hand);

        // 자리를 옮기고, 움직인 만큼 뒤뚱거린다.
        public void Move(Vector3 position, Quaternion rotation, bool carrying, bool stunned, bool down, float? motionSpeed = null, float runSpeed = 3.6f, bool worker = false)
        {
            var delta = position - _last;
            delta.y = 0f;
            float moved = delta.magnitude;
            _last = position;
            if (moved < 1f) _walk += moved * 9f;
            float speed = motionSpeed ?? (Time.deltaTime > 0f && moved < 1f ? moved / Time.deltaTime : 0f);
            float sway = _chorong == null ? Mathf.Clamp01(speed * 0.6f) : 0f;
            Root.SetPositionAndRotation(position, rotation);
            float reel = stunned ? 0f : Mathf.Sin(Time.time * Mathf.PI) * 14f * Dizzy;
            Body.localRotation = Quaternion.Euler(sway * 5f, 0f, Mathf.Sin(_walk) * 6f * sway + reel);
            Body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Cos(_walk)) * 0.04f * sway + Mathf.Sin(Time.time * 2.4f + _walk) * 0.006f);
            DrawIdle(speed);
            if (_rest > 0f)
            {
                float t = Time.time + _phase;   // 저마다 다른 박자
                if (_idleKind == 0)
                {
                    // 주저앉아 고개를 떨구다가 번쩍 든다.
                    float nod = Mathf.Repeat(t * 0.35f, 1f);
                    float drop = nod < 0.85f ? Mathf.SmoothStep(0f, 1f, nod / 0.85f) : 1f - (nod - 0.85f) / 0.15f;
                    Body.localRotation *= Quaternion.Euler((4f + 24f * drop) * _rest, 0f, 0f);
                    Body.localPosition += Vector3.down * 0.13f * _rest;
                    Body.localScale = new Vector3(1f + 0.08f * _rest, 1f - 0.08f * _rest, 1f + 0.05f * _rest);
                }
                else
                {
                    // 좌우로 흔들며 콩콩 뛴다.
                    Body.localRotation *= Quaternion.Euler(0f, Mathf.Sin(t * 3.5f) * 28f * _rest, Mathf.Sin(t * 7f) * 15f * _rest);
                    Body.localPosition += Vector3.up * (Mathf.Abs(Mathf.Sin(t * 7f)) * 0.13f * _rest);
                    Body.localScale = Vector3.one;
                }
            }
            else if (Body.localScale != Vector3.one) Body.localScale = Vector3.one;
            _joy = Mathf.MoveTowards(_joy, _mood > 0 ? 1f : 0f, Time.deltaTime * 5f);
            _gloom = Mathf.MoveTowards(_gloom, _mood < 0 ? 1f : 0f, Time.deltaTime * 2.2f);
            if (_joy > 0f)
            {
                float beat = (Time.time + _phase) * (5.6f + _phase * 0.16f), hop = Mathf.Abs(Mathf.Sin(beat)), land = 1f - Mathf.Clamp01(hop * 3.5f);   // 저마다 다른 빠르기로 뛴다
                Root.position += Vector3.up * (hop * 0.34f * _joy);   // 발까지 떠오른다
                Body.localRotation *= Quaternion.Euler(-9f * hop * _joy, Mathf.Sin(beat * 0.5f) * 20f * _joy, Mathf.Sin(beat) * 7f * _joy);
                Body.localScale = new Vector3(1f + 0.08f * land * _joy, 1f + (0.07f * hop - 0.12f * land) * _joy, 1f + 0.08f * land * _joy);
            }
            else if (_gloom > 0f)
            {
                float sigh = Mathf.Sin((Time.time + _phase) * 1.5f);
                Body.localRotation *= Quaternion.Euler((37f + sigh * 3f) * _gloom, 0f, Mathf.Sin((Time.time + _phase) * 0.8f) * 3f * _gloom);
                Body.localPosition += new Vector3(0f, -0.03f, -0.1f) * _gloom;
                Body.localScale = new Vector3(1f + 0.05f * _gloom, 1f - (0.09f - sigh * 0.015f) * _gloom, 1f);
            }
            _action.Step(Body, stunned, down, _chorong?.OnFour ?? false, _chorong?.Vested ?? false, Time.deltaTime);
            if (_boss != null)
            {
                _boss.MoveLimbs(_walk, sway, carrying, _joy, _action);
                return;
            }
            if (_chorong != null)
            {
                _chorong.Move(speed, runSpeed, carrying || Can.activeSelf, stunned || down, _joy, _action, worker);
                if (_shoes != null)
                    _shoes.transform.SetLocalPositionAndRotation(Body.localPosition + Body.localRotation * _chorong.ShoesOffset, Body.localRotation);
                return;
            }
            Paws.transform.localPosition = new Vector3(0f, 0.4f, -0.08f) * _joy;   // 만세
            Paws.transform.localScale = new Vector3(1f + 0.45f * _joy, 1f, 1f);
            bool paws = carrying || _joy > 0f || (_rest > 0.5f && _idleKind == 1) || _action.Swing.Side != 0f || Can.activeSelf;
            if (Paws.activeSelf != paws) Paws.SetActive(paws);
        }
    }
}
