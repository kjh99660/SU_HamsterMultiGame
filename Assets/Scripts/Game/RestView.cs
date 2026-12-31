using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 쉬는 곳의 모습: 자판기의 불과 덜컹거림, 날아가는 담배, 담배 연기, 내가 문 담배. 판을 읽기만 한다. WorkView가 만든다.
    public sealed class RestView
    {
        private const float _cigarLife = 3.5f;

        private sealed class Flying
        {
            public Transform Root;
            public Vector3 From, Way;
            public float Time;
        }

        private readonly Transform _parent, _mine;
        private readonly GoodsModel _paint;
        private readonly Transform[] _machines = new Transform[WorkMap.VendorZ.Length];
        private readonly Vector3[] _rest = new Vector3[WorkMap.VendorZ.Length];
        private readonly MeshRenderer[][] _displays = new MeshRenderer[WorkMap.VendorZ.Length][];
        private readonly Material _lit, _dark;
        private readonly List<Flying> _flying = new List<Flying>();

        public RestView(Transform parent, Transform layout, GoodsModel paint)
        {
            _parent = parent;
            _paint = paint;
            var prefab = Resources.Load<GameObject>("Vending");
            _lit = new Material(paint.Paint(Color.white))
            {
                name = "Vending ready",
                mainTexture = Resources.Load<Texture2D>("Vending_BaseColor"),
                mainTextureScale = Vector2.one,
                mainTextureOffset = Vector2.zero
            };
            _lit.SetFloat("_Smoothness", 0.24f);
            _lit.EnableKeyword("_EMISSION");
            _lit.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Vending_Emission"));
            _lit.SetColor("_EmissionColor", Color.white * 0.84f);
            _dark = new Material(_lit) { name = "Vending waiting" };
            _dark.DisableKeyword("_EMISSION");
            _dark.SetColor("_EmissionColor", Color.black);
            _dark.SetColor("_BaseColor", new Color32(164, 174, 185, 255));
            foreach (Transform child in layout)
            {
                if (!child.name.StartsWith("Vending machine")) continue;
                for (int i = 0; i < _machines.Length; i++)
                {
                    if (Mathf.Abs(child.localPosition.z - WorkMap.VendorZ[i]) > 0.3f) continue;
                    _machines[i] = child;
                    _rest[i] = child.localPosition;
                    // 기존 본체의 충돌과 타격 애니메이션을 유지하고 겉모습만 바꾼다.
                    foreach (var part in child.GetComponentsInChildren<MeshRenderer>()) part.enabled = false;
                    var cabinet = Object.Instantiate(prefab, child, false);
                    // 이 FBX의 높이 축은 -Z, 전면은 -Y. 맵에서는 전면이 +X를 향한다.
                    cabinet.transform.localRotation = Quaternion.Euler(90f, -90f, 0f);
                    var displays = new List<MeshRenderer>();
                    foreach (var part in cabinet.GetComponentsInChildren<MeshRenderer>())
                    {
                        part.sharedMaterial = _lit;
                        if (part.name == "Showcase" || part.name == "Window" || part.name == "Button") displays.Add(part);
                    }
                    _displays[i] = displays.ToArray();
                    break;
                }
            }
            _mine = new GameObject("My cigarette").transform;
            _mine.SetParent(parent, false);
            HamsterModel.Cigarette(_mine, paint, 0.32f);
            MirrorView.OnlyMine(_mine);
            _mine.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            Object.Destroy(_lit);
            Object.Destroy(_dark);
        }

        public void Draw(GameSession session, GameSim sim)
        {
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.CigarFlew) Launch(e.To, e.Amount);
            for (int i = 0; i < _machines.Length && i < sim.State.Vendors.Count; i++) DrawMachine(i, sim.State.Vendors[i]);
            DrawMine(session);
            DrawFlying();
        }

        private void DrawMachine(int i, SimVendor vendor)
        {
            if (_machines[i] == null) return;
            var material = vendor.Wait > 0f ? _dark : _lit;
            var displays = _displays[i];
            if (displays.Length > 0 && displays[0].sharedMaterial != material)
                foreach (var part in displays) part.sharedMaterial = material;
            var shake = vendor.Out > 0f ? new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 47f)) * 0.02f, Mathf.Sin(Time.time * 61f) * 0.025f) : Vector3.zero;
            _machines[i].localPosition = _rest[i] + shake;
        }

        // 화면 아래에 담배 끝이 조금 보인다(SYS-12 §8).
        private void DrawMine(GameSession session)
        {
            var me = session.Local;
            var eye = session.Player != null ? session.Player.CameraPivot : null;
            bool show = me != null && me.Cigar > 0f && eye != null;
            if (_mine.gameObject.activeSelf != show) _mine.gameObject.SetActive(show);
            if (show) _mine.SetPositionAndRotation(eye.position + eye.rotation * new Vector3(0.07f, -0.17f, 0.32f), eye.rotation * Quaternion.Euler(8f, 12f, 0f));
        }

        // ---------- 날아가는 담배 ----------

        private void Launch(Vector3 from, float yaw)
        {
            var root = new GameObject("Flying cigarette").transform;
            root.SetParent(_parent, false);
            root.position = from;
            HamsterModel.Cigarette(root, _paint, 0.55f);
            _flying.Add(new Flying { Root = root, From = from, Way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward });
        }

        // 0.5초 동안 2m 날아가 떨어지고, 3초 뒤에 꺼진다(SYS-12 2번).
        private void DrawFlying()
        {
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                var one = _flying[i];
                one.Time += Time.deltaTime;
                if (one.Time >= _cigarLife)
                {
                    Object.Destroy(one.Root.gameObject);
                    _flying.RemoveAt(i);
                    continue;
                }
                float k = Mathf.Clamp01(one.Time / 0.5f);
                var at = one.From + one.Way * (2f * k);
                float floor = WorkMap.InDen(at) ? BossView.Ground : 0f;
                at.y = Mathf.Lerp(one.From.y, floor + SmokingProps.Radius, k * k) + 0.5f * k * (1f - k);
                one.Root.position = at;
                if (k < 1f) one.Root.rotation = Quaternion.Euler(one.Time * 1100f, one.Time * 700f, 0f);
                else one.Root.rotation = Quaternion.Euler(0f, 40f, 0f);
            }
        }
    }
}
