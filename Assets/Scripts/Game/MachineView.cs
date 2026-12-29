using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 맞은 기계의 모습: 순간 커졌다가 출렁이며 제 크기로 돌아온다. 크기만 바꾸고, 흔들림과 연기는 RailView가 맡는다.
    public sealed class MachineView
    {
        private const float _seconds = 0.45f, _rise = 0.2f, _wide = 0.17f, _tall = 0.22f;

        private readonly Dictionary<int, Transform> _bodies = new Dictionary<int, Transform>();
        private readonly Dictionary<int, Vector3> _sizes = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, float> _ages = new Dictionary<int, float>();
        private readonly List<int> _keys = new List<int>();

        public MachineView(StationModel stations, Transform layout)
        {
            Add(SlapSystem.ScannerMachine, stations.Scanner);
            Add(SlapSystem.PrinterMachine, stations.Printer);
            foreach (Transform child in layout)
            {
                if (!child.name.StartsWith("Vending machine")) continue;
                int near = 0;
                for (int i = 1; i < WorkMap.VendorZ.Length; i++) if (Mathf.Abs(child.position.z - WorkMap.VendorZ[i]) < Mathf.Abs(child.position.z - WorkMap.VendorZ[near])) near = i;
                Add(SlapSystem.VendorMachine + near, child);
            }
        }

        private void Add(int id, Transform body)
        {
            if (body == null || _bodies.ContainsKey(id)) return;
            _bodies[id] = body;
            _sizes[id] = body.localScale;
        }

        public void Draw(GameSession session)
        {
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.MachineHit && _bodies.ContainsKey(e.Id)) _ages[e.Id] = 0f;
            _keys.Clear();
            _keys.AddRange(_ages.Keys);
            foreach (int id in _keys)
            {
                float k = (_ages[id] + Time.deltaTime) / _seconds;
                _ages[id] += Time.deltaTime;
                var size = _sizes[id];
                if (k >= 1f)
                {
                    _bodies[id].localScale = size;
                    _ages.Remove(id);
                    continue;
                }
                float swell = Swell(k);
                _bodies[id].localScale = new Vector3(size.x * (1f + _wide * swell), size.y * (1f + _tall * swell), size.z * (1f + _wide * swell));
            }
        }

        // 빠르게 1까지 커지고, 조금 작아졌다가 0으로 돌아온다.
        private static float Swell(float k)
        {
            if (k < _rise) return Mathf.Sin(k / _rise * Mathf.PI * 0.5f);
            float t = (k - _rise) / (1f - _rise);
            return Mathf.Exp(-3.2f * t) * Mathf.Cos(t * Mathf.PI * 1.5f) * (1f - t * t);
        }
    }
}
