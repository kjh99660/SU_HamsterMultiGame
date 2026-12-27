using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 포장 기계의 고장(P-226): 덮개가 덜컹거리고, 위에 빨간 경고등이 깜빡이고, 연기가 난다. 고치면 크게 한 번 들썩인다.
    // 덮개는 맵의 "Rail (Temp)" 아래 "Packer"로 시작하는 것들이다. 없으면 경고등과 연기만 나온다.
    public sealed class RailView
    {
        private const int _puffCount = 7;
        private const float _puffSeconds = 1.8f, _punchSeconds = 0.45f;

        private readonly List<Transform> _parts = new List<Transform>();
        private readonly List<Vector3> _rests = new List<Vector3>();
        private readonly Transform _alarm;
        private readonly Transform[] _puffs = new Transform[_puffCount];
        private readonly MeshRenderer _lamp;
        private readonly Material _bright, _dark;
        private float _punch;
        private bool _moved;

        public RailView(Transform parent, Transform rail, GoodsModel paint)
        {
            if (rail != null)
                foreach (Transform part in rail)
                {
                    if (!part.name.StartsWith("Packer")) continue;
                    _parts.Add(part);
                    _rests.Add(part.localPosition);
                }
            _bright = paint.Paint(new Color32(255, 58, 40, 255));
            _dark = paint.Paint(new Color32(104, 26, 24, 255));
            var smoke = paint.Paint(new Color32(92, 92, 98, 255));
            _alarm = new GameObject("Rail alarm").transform;
            _alarm.SetParent(parent, false);
            _alarm.position = new Vector3(WorkMap.Packer.x, 1.82f, WorkMap.Packer.z);
            GoodsModel.Part(_alarm, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.1f, 0.18f, 0.1f), Vector3.zero, smoke);
            _lamp = GoodsModel.Part(_alarm, PrimitiveType.Sphere, new Vector3(0f, 0.5f, 0f), Vector3.one * 0.42f, Vector3.zero, _bright).GetComponent<MeshRenderer>();
            for (int i = 0; i < _puffCount; i++) _puffs[i] = GoodsModel.Part(_alarm, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.zero, smoke);
            _alarm.gameObject.SetActive(false);
        }

        public void Draw(GameSession session, GameSim sim)
        {
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.RailFixed || e.Type == SimEventType.RailBroke) _punch = _punchSeconds;
            _punch = Mathf.Max(0f, _punch - Time.deltaTime);
            bool broken = sim.State.Shift.RailBroken;
            if (_alarm.gameObject.activeSelf != broken) _alarm.gameObject.SetActive(broken);
            if (broken)
            {
                _lamp.sharedMaterial = Mathf.Repeat(Time.time * 2.2f, 1f) < 0.5f ? _bright : _dark;
                Smoke();
            }
            Shake(broken);
        }

        // 덮개의 앞뒤 구멍에서 피어올라 커졌다가 사라진다.
        private void Smoke()
        {
            for (int i = 0; i < _puffCount; i++)
            {
                float k = Mathf.Repeat(Time.time / _puffSeconds + i / (float)_puffCount, 1f);
                float side = i % 2 == 0 ? -1f : 1f, sway = Mathf.Sin(Time.time * 1.7f + i * 2.1f) * 0.12f;
                _puffs[i].localPosition = new Vector3((i % 3 - 1) * 0.4f + sway, -0.15f + k * 1.7f, side * (1.1f + k * 0.25f));
                _puffs[i].localScale = Vector3.one * (0.42f * Mathf.Sin(k * Mathf.PI));
            }
        }

        private void Shake(bool broken)
        {
            float jolt = broken ? 0.012f + 0.03f * Mathf.Clamp01(Mathf.Sin(Time.time * 4.6f) * 4f - 3f) : 0f;
            jolt += 0.09f * (_punch / _punchSeconds);
            if (jolt <= 0f && !_moved) return;
            _moved = jolt > 0f;
            var off = new Vector3(Mathf.Sin(Time.time * 71f), Mathf.Abs(Mathf.Sin(Time.time * 53f)), Mathf.Sin(Time.time * 61f)) * jolt;
            for (int i = 0; i < _parts.Count; i++) _parts[i].localPosition = _rests[i] + off;
        }
    }
}
