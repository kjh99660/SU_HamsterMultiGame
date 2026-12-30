using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Assets.Scripts
{
    // 사물함 칸막이 안쪽의 큰 거울(P-246, LV-01 §4). 1인칭이라 못 보던 내 햄스터가 여기서 보인다. WorkView가 만든다.
    // 거울 너머의 눈(내 눈을 거울면에 뒤집은 자리)에서 거울 크기의 창으로 내다본 그림을 거울에 붙인다. 그래서 특별한 셰이더가 필요 없다.
    // 화면을 한 번 더 그리는 것이라 거울 앞에서 거울 쪽을 볼 때만 그린다(Q-17). 내 몸은 거울 카메라만 보는 레이어에 둔다.
    public sealed class MirrorView
    {
        // 거울이 자기 화면이나 1인칭용 앞발을 다시 그리지 않게 한다.
        internal const int FirstPersonLayer = 29;
        private const int _bodyLayer = 30, _pixels = 240;      // 화면(360)보다 조금 거칠게
        private const float _near = 8f;                         // 이보다 멀면 그리지 않는다
        private static readonly Vector3 _centre = new Vector3(12.8f, 1.2f, 12.5f);
        private static readonly Vector2 _size = new Vector2(3.2f, 2.2f);

        private readonly Transform _root;
        private readonly GoodsModel _paint;
        private readonly GameLook _look;
        private readonly Camera _lens;
        private readonly Material _glass;
        private readonly RenderTexture _image;
        private HamsterModel _me;
        private HamsterStyle _style;
        private bool _shod;

        public MirrorView(Transform parent, GoodsModel paint)
        {
            _paint = paint;
            _root = new GameObject("Mirror").transform;
            _root.SetParent(parent, false);
            var gold = paint.Paint(new Color32(236, 184, 58, 255));
            float wide = _size.x, high = _size.y;
            Frame(new Vector3(0f, high * 0.5f + 0.05f, 0f), new Vector3(0.07f, 0.1f, wide + 0.2f), gold);
            Frame(new Vector3(0f, -high * 0.5f - 0.05f, 0f), new Vector3(0.07f, 0.1f, wide + 0.2f), gold);
            foreach (float s in new[] { -1f, 1f }) Frame(new Vector3(0f, 0f, s * (wide * 0.5f + 0.05f)), new Vector3(0.07f, high, 0.1f), gold);
            // 위쪽 가운데의 해바라기 장식
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Frame(new Vector3(0.01f, high * 0.5f + 0.16f + Mathf.Cos(a) * 0.13f, Mathf.Sin(a) * 0.13f), new Vector3(0.05f, 0.1f, 0.1f), gold);
            }
            GoodsModel.Part(_root, PrimitiveType.Sphere, _centre + new Vector3(0.03f, high * 0.5f + 0.16f, 0f), new Vector3(0.08f, 0.18f, 0.18f), Vector3.zero, paint.Paint(new Color32(96, 62, 38, 255)));

            _look = Object.FindFirstObjectByType<GameLook>();
            if (_look == null || _look.Lens == null || _look.ScreenMaterial == null) return;   // 아트 화면이 없으면 테두리만 있다
            _image = new RenderTexture(Mathf.RoundToInt(_pixels * wide / high), _pixels, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Mirror image", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _image.Create();
            _glass = new Material(_look.ScreenMaterial) { name = "Mirror glass" };
            _glass.SetTexture("_BaseMap", _image);
            if (_glass.HasProperty("_Cull")) _glass.SetFloat("_Cull", (float)CullMode.Off);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Glass";
            quad.layer = FirstPersonLayer;
            var collider = quad.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            quad.transform.SetParent(_root, false);
            quad.transform.localPosition = _centre;
            quad.transform.localRotation = Quaternion.LookRotation(Vector3.left);   // 앞면이 사물함 쪽(x+)을 본다
            quad.transform.localScale = new Vector3(-wide, high, 1f);               // 거울 뒤에서 내다본 그림이라 좌우를 뒤집어 붙인다
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _glass;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            _look.Lens.cullingMask &= ~(1 << _bodyLayer);   // 1인칭 화면에는 내 몸이 보이지 않는다
            var go = new GameObject("Mirror eye");
            go.transform.SetParent(_root, false);
            _lens = go.AddComponent<Camera>();
            _lens.enabled = false;
            _lens.targetTexture = _image;
            _lens.depth = _look.Lens.depth - 1f;
            _lens.cullingMask = (_look.Lens.cullingMask | (1 << _bodyLayer)) & ~(1 << FirstPersonLayer);
            _lens.clearFlags = _look.Lens.clearFlags;
            _lens.backgroundColor = _look.Lens.backgroundColor;
            _lens.allowMSAA = false;
            _lens.transform.rotation = Quaternion.LookRotation(Vector3.right);
            _lens.GetUniversalAdditionalCameraData().SetRenderer(_look.Retro ? 1 : 0);
        }

        private void Frame(Vector3 at, Vector3 size, Material material) => GoodsModel.Part(_root, PrimitiveType.Cube, _centre + at, size, Vector3.zero, material);

        public void Draw(GameSession session)
        {
            if (_lens == null) return;
            var me = session.Mode == SessionMode.Playing ? session.Local : null;
            var eye = _look.Lens.transform;
            var to = _centre - eye.position;
            bool show = me != null && session.Player != null && !session.Player.Riding && eye.position.x > _centre.x + 0.08f && to.magnitude < _near && Vector3.Dot(eye.forward, to) > -0.6f;
            if (_lens.enabled != show) _lens.enabled = show;
            if (_me != null && _me.Root.gameObject.activeSelf != show) _me.Root.gameObject.SetActive(show);
            if (!show) return;
            DrawMe(session, me);

            // 거울 뒤로 뒤집은 눈에서 거울 테두리만큼만 내다본다.
            var from = eye.position;
            float away = Mathf.Max(0.06f, from.x - _centre.x);
            _lens.transform.position = new Vector3(_centre.x - away, from.y, from.z);
            float left = -(_centre.z + _size.x * 0.5f - from.z), right = -(_centre.z - _size.x * 0.5f - from.z), bottom = _centre.y - _size.y * 0.5f - from.y, top = _centre.y + _size.y * 0.5f - from.y;
            _lens.projectionMatrix = Matrix4x4.Frustum(left, right, bottom, top, away, away + 40f);
        }

        // 꾸민 모습, 신은 운동화, 문 담배까지 그대로 비친다. 손에 든 것은 WorkView가 눈앞에 그린 것이 함께 비친다.
        private void DrawMe(GameSession session, SimPlayer p)
        {
            if (_me == null || !_style.Same(p.Style))
            {
                if (_me != null) Object.Destroy(_me.Root.gameObject);
                _style = p.Style;
                _me = HamsterModel.Build(_root, _paint, _style);
                _me.Root.name = "Me in the mirror";
                Layer(_me.Root);
                _shod = false;
            }
            foreach (var e in session.FrameEvents)
                if (e.PlayerId == p.Id && (e.Type == SimEventType.Slapped || e.Type == SimEventType.CrowbarSwung)) _me.Slap(e.Type == SimEventType.Slapped ? e.Amount : 1f);
            _me.Dizzy = VendorSystem.Dizzy(p);
            _me.Show(p.Cigar > 0f, false, false);
            _me.Shod(p.Sneakers);
            if (p.Sneakers != _shod)
            {
                _shod = p.Sneakers;
                Layer(_me.Root);
            }
            _me.Move(session.Player.transform.position, Quaternion.Euler(0f, session.Player.YawDeg, 0f), p.Held >= 0, p.Stun > 0f || p.Cough > 0f, p.Down > 0f,
                p.Velocity.magnitude, session.Tuning.RunningSpeed * (p.Coffee > 0f ? session.Tuning.CoffeeSpeed : 1f));
        }

        private static void Layer(Transform root)
        {
            foreach (var part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = _bodyLayer;
        }

        public void Dispose()
        {
            if (_image != null)
            {
                _image.Release();
                Object.Destroy(_image);
            }
            if (_glass != null) Object.Destroy(_glass);
        }
    }
}
