using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 쉬는 곳의 모습: 자판기의 불과 덜컹거림, 날아가는 담배, 담배 연기, 내가 문 담배. 판을 읽기만 한다. WorkView가 만든다.
    public sealed class RestView
    {
        private const int _maxPuffs = 40;
        private const float _cigarLife = 3.5f, _puffLife = 1.8f;

        private sealed class Flying
        {
            public Transform Root;
            public Vector3 From, Way;
            public float Time;
        }

        private sealed class Puff
        {
            public Transform Root;
            public Vector3 Drift;
            public float Time;
        }

        private readonly Transform _parent, _mine;
        private readonly GoodsModel _paint;
        private readonly Transform[] _machines = new Transform[WorkMap.VendorZ.Length];
        private readonly Vector3[] _rest = new Vector3[WorkMap.VendorZ.Length];
        private readonly MeshRenderer[] _windows = new MeshRenderer[WorkMap.VendorZ.Length];
        private readonly Material _lit, _dark, _smoke;
        private readonly List<Flying> _flying = new List<Flying>();
        private readonly List<Puff> _puffs = new List<Puff>();
        private float _nextPuff;

        public RestView(Transform parent, Transform layout, GoodsModel paint)
        {
            _parent = parent;
            _paint = paint;
            _lit = paint.Paint(new Color32(206, 250, 255, 255));
            _dark = paint.Paint(new Color32(38, 44, 56, 255));
            _smoke = paint.Paint(new Color32(222, 224, 226, 255));
            foreach (Transform child in layout)
            {
                if (!child.name.StartsWith("Vending machine")) continue;
                for (int i = 0; i < _machines.Length; i++)
                {
                    if (Mathf.Abs(child.localPosition.z - WorkMap.VendorZ[i]) > 0.3f) continue;
                    _machines[i] = child;
                    _rest[i] = child.localPosition;
                    var window = child.Find("Window");
                    if (window != null) _windows[i] = window.GetComponent<MeshRenderer>();
                }
            }
            _mine = new GameObject("My cigarette").transform;
            _mine.SetParent(parent, false);
            HamsterModel.Cigarette(_mine, paint);
            _mine.gameObject.SetActive(false);
        }

        public void Draw(GameSession session, GameSim sim)
        {
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.CigarFlew) Launch(e.To, e.Amount);
            for (int i = 0; i < _machines.Length && i < sim.State.Vendors.Count; i++) DrawMachine(i, sim.State.Vendors[i]);
            DrawMine(session);
            DrawFlying();
            DrawPuffs(session, sim);
        }

        private void DrawMachine(int i, SimVendor vendor)
        {
            if (_machines[i] == null) return;
            var material = vendor.Wait > 0f ? _dark : _lit;
            if (_windows[i] != null && _windows[i].sharedMaterial != material) _windows[i].sharedMaterial = material;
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
            HamsterModel.Cigarette(root, _paint);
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
                at.y = Mathf.Lerp(one.From.y, 0.03f, k * k) + 0.5f * k * (1f - k);
                one.Root.position = at;
                if (k < 1f) one.Root.rotation = Quaternion.Euler(one.Time * 1100f, one.Time * 700f, 0f);
                else one.Root.rotation = Quaternion.Euler(0f, 40f, 0f);
            }
        }

        // ---------- 연기 ----------

        private void DrawPuffs(GameSession session, GameSim sim)
        {
            _nextPuff -= Time.deltaTime;
            if (_nextPuff <= 0f)
            {
                _nextPuff = 0.45f;
                foreach (var w in sim.State.Workers) if (w.Smoking && Random.value < 0.4f) Blow(ChaseSystem.Mouth(w.Position, w.YawDeg));
                foreach (var p in sim.State.Players)
                    if (p.Present && p.Cigar > 0f && p.Id != session.LocalPlayerId && Random.value < 0.6f) Blow(ChaseSystem.Mouth(p.Position, p.YawDeg));
                if (_mine.gameObject.activeSelf && Random.value < 0.6f) Blow(_mine.position + _mine.forward * 0.12f);
            }
            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                var puff = _puffs[i];
                puff.Time += Time.deltaTime;
                float k = puff.Time / _puffLife;
                if (k >= 1f)
                {
                    Object.Destroy(puff.Root.gameObject);
                    _puffs.RemoveAt(i);
                    continue;
                }
                puff.Root.position += puff.Drift * Time.deltaTime;
                puff.Root.localScale = Vector3.one * (0.09f * Mathf.Sin(Mathf.Sqrt(k) * Mathf.PI));   // 커졌다가 사라진다
            }
        }

        private void Blow(Vector3 at)
        {
            if (_puffs.Count >= _maxPuffs) return;
            var root = GoodsModel.Part(_parent, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.zero, _smoke);
            root.position = at;
            _puffs.Add(new Puff { Root = root, Drift = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.3f, 0.5f), Random.Range(-0.12f, 0.12f)) });
        }
    }
}
