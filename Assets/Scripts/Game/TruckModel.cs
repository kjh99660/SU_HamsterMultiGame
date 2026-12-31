using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 원점은 짐칸 뒤끝의 지면이다. 시뮬레이션은 +Z, FBX는 -Z가 차량 앞이다.
    public sealed class TruckModel
    {
        public readonly Transform Root;
        public readonly FreightPile Pile;
        private const float Floor = WorkMap.BedFloor, High = WorkMap.BedHeight, Half = WorkMap.BedHalf, Depth = WorkMap.BedDepth;
        private const float Run = WorkMap.TruckBack - WorkMap.RampFoot;
        private static readonly float Slope = Mathf.Atan2(Floor, Run) * Mathf.Rad2Deg;
        private static readonly float Length = Mathf.Sqrt(Run * Run + Floor * Floor);
        private readonly Vector3 _rest;
        private readonly Transform _ramp;
        private readonly Transform[] _wheels;
        private readonly BoxCollider _doorSolid, _rampSolid;
        private readonly RollPanel _shutter, _logo;
        private readonly List<Material> _materials = new();
        private readonly MeshRenderer _lamps;
        private readonly Material _lit, _unlit;
        private float _distance, _closed = -1f, _deployed = -1f, _opening;

        public TruckModel(Transform root, GoodsModel paint, int lane)
        {
            Root = root;
            _rest = root.localPosition;
            // 기존 씬의 임시 모델과 차선 표지는 사용하지 않는다.
            root.Find("Box truck")?.gameObject.SetActive(false);
            root.Find("Number " + (lane + 1))?.gameObject.SetActive(false);
            root.Find("Bed (Temp)")?.gameObject.SetActive(false);
            var body = Object.Instantiate(Resources.Load<GameObject>("Trucks/Truck"), root, false).transform;
            body.localRotation = Quaternion.Euler(0f, 180f, 0f);

            Material Coat(string name, bool print = false)
            {
                var mat = new Material(paint.Paint(Color.white))
                {
                    name = "Truck " + name,
                    mainTexture = Resources.Load<Texture2D>("Trucks/Truck_" + name),
                    mainTextureOffset = Vector2.zero,
                    mainTextureScale = Vector2.one
                };
                mat.SetFloat("_Smoothness", 0.16f);
                if (print)
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.49f);
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = 2450;
                }
                _materials.Add(mat);
                return mat;
            }

            var enamel = Coat("BaseColor");
            enamel.EnableKeyword("_EMISSION");
            enamel.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Trucks/Truck_Emission"));
            enamel.SetColor("_EmissionColor", Color.white * 0.86f);
            foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = enamel;
            void Print(string file, params string[] parts)
            {
                var mat = Coat(file, true);
                foreach (var part in parts) body.Find("Print_" + part).GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Print("Side", "Side_L", "Side_R");
            Print("Rear", "Rear");
            Print("Cab", "Cab_L", "Cab_R");
            Print("Lane" + (lane + 1), "Lane");
            Print("Plate" + (lane + 1), "Plate_F", "Plate_B");
            _lamps = body.Find("Hazards").GetComponent<MeshRenderer>();
            _lit = enamel;
            _unlit = Coat("BaseColor");
            _unlit.SetColor("_BaseColor", new Color(0.56f, 0.41f, 0.36f));
            _unlit.DisableKeyword("_EMISSION");
            _wheels = new[] { body.Find("Wheel_Front_L"), body.Find("Wheel_Front_R"), body.Find("Wheel_Back_L"), body.Find("Wheel_Back_R") };

            var bed = new GameObject("Bed").transform;
            bed.SetParent(root, false);
            Pile = new FreightPile(bed, paint);
            Solid(bed, new Vector3(0f, Floor - 0.05f, Depth * 0.5f), new Vector3(Half * 2f + 0.1f, 0.1f, Depth));
            Solid(bed, new Vector3(0f, Floor + High + 0.07f, Depth * 0.5f), new Vector3(Half * 2f + 0.1f, 0.14f, Depth));
            Solid(bed, new Vector3(0f, Floor + High * 0.5f, Depth + 0.03f), new Vector3(Half * 2f + 0.1f, High, 0.06f));
            foreach (float s in new[] { -1f, 1f })
                Solid(bed, new Vector3(s * (Half + 0.025f), Floor + High * 0.5f, Depth * 0.5f), new Vector3(0.05f, High, Depth));
            Solid(bed, new Vector3(0f, 1.4f, 6.57f), new Vector3(2.3f, 2.8f, 2.1f));

            _doorSolid = Solid(bed, Vector3.zero, Vector3.one);
            _shutter = new RollPanel(root, body.Find("Shutter"));
            _logo = new RollPanel(root, body.Find("Print_Rear"));

            _ramp = new GameObject("Ramp hinge").transform;
            _ramp.SetParent(root, false);
            _ramp.localPosition = Vector3.up * Floor;
            body.Find("Ramp").SetParent(_ramp, true);
            var deck = new GameObject("Ramp surface").transform;
            deck.SetParent(_ramp, false);
            deck.localRotation = Quaternion.Euler(-Slope, 0f, 0f);
            _rampSolid = Solid(deck, new Vector3(0f, -0.03f, -Length * 0.5f), new Vector3(WorkMap.RampHalf * 2f, 0.06f, Length + 0.04f));
            SetDock(1f, 0f);
        }

        private static BoxCollider Solid(Transform parent, Vector3 center, Vector3 size)
        {
            var box = parent.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            return box;
        }

        public void Dispose()
        {
            _shutter.Dispose();
            _logo.Dispose();
            foreach (var mat in _materials) Object.Destroy(mat);
        }

        public void Move(float drive, Vector3 shiver, bool replaced)
        {
            Root.localPosition = new Vector3(_rest.x, _rest.y, WorkMap.TruckBack + drive) + shiver;
            if (!replaced && drive != _distance)
                for (int i = 0; i < _wheels.Length; i++)
                    _wheels[i].Rotate(Vector3.left, (drive - _distance) * Mathf.Rad2Deg / (i < 2 ? 0.395f : 0.334f));
            _distance = drive;
        }

        public void Blink(bool on)
        {
            var mat = on && Mathf.Repeat(Time.time * 1.6f, 1f) < 0.5f ? _lit : _unlit;
            if (_lamps.sharedMaterial != mat) _lamps.sharedMaterial = mat;
        }

        private static float Ease(float start, float end, float t) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t));

        // 상자 걸림 판정은 닫힘 시간의 60% 지점이다. 그 전에는 경사판을 걷지 않는다.
        public void AnimateDock(GameSim sim, SimTruck truck, float alpha, bool replaced)
        {
            var phase = sim.State.Shift.Phase;
            float timer = truck.Timer + (1f - Mathf.Clamp01(alpha)) * sim.TickDt;
            if (replaced) _opening = 0f;
            if (truck.Stage == TruckStage.Left || _distance > 0.001f)
            {
                _opening = 0f;
                SetDock(1f, 0f);
            }
            else if (truck.Stage == TruckStage.Closing)
            {
                float t = 1f - Mathf.Clamp01(timer / Mathf.Max(0.001f, sim.Tuning.DoorSeconds));
                _opening = 1f;
                SetDock(Ease(0f, 1f, t), 1f - Mathf.InverseLerp(0.6f, 1f, t));
            }
            else if (truck.Stage == TruckStage.Jammed)
            {
                _opening = 1f;
                SetDock(Ease(0f, 1f, 0.6f) * (1f - Ease(0f, 0.55f, sim.Tuning.JamSeconds - timer)), 1f);
            }
            else if (phase == ShiftPhase.Working || phase == ShiftPhase.Clearing)
            {
                _opening = Mathf.MoveTowards(_opening, 1f, Time.deltaTime / 1.15f);
                // 걸린 상자를 바로 꺼내면 Jammed가 끝나도 셔터가 뛰지 않게 남은 거리를 마저 올린다.
                float closed = Mathf.Max(1f - Ease(0f, 0.94f, _opening), _closed - 2f * Time.deltaTime);
                SetDock(closed, Mathf.InverseLerp(0.06f, 1f, _opening));
            }
            else
            {
                _opening = 0f;
                SetDock(1f, 0f);
            }
        }

        private void SetDock(float closed, float deployed)
        {
            if (_closed != closed)
            {
                _closed = closed;
                float height = High * closed;
                _doorSolid.enabled = height > 0.001f;
                _doorSolid.size = new Vector3(Half * 2f, Mathf.Max(0.001f, height), 0.05f);
                _doorSolid.center = new Vector3(0f, Floor + High - height * 0.5f, 0.03f);
                _shutter.Slide(High - height);
                _logo.Slide(High - height);
            }
            if (_deployed == deployed) return;
            _deployed = deployed;
            // 짐칸 밑에서 수평으로 빼낸 다음 경첩을 축으로 바닥까지 내린다.
            float slide = Ease(0f, 0.56f, deployed), tilt = Ease(0.54f, 1f, deployed);
            _ramp.gameObject.SetActive(deployed > 0f);
            _ramp.localPosition = new Vector3(0f, Floor - 0.068f * (1f - slide), (Length + 0.08f) * (1f - slide));
            _ramp.localRotation = Quaternion.Euler(Slope * (1f - tilt), 0f, 0f);
            _rampSolid.enabled = deployed == 1f;
        }

        // 셔터와 인쇄면을 같은 거리만큼 올리고 상단 레일을 넘는 세로 모서리를 자른다.
        // 잘린 모서리의 UV도 보간하므로 글자와 손잡이가 찌그러지지 않는다.
        private sealed class RollPanel
        {
            private readonly Mesh _mesh;
            private readonly MeshRenderer _renderer;
            private readonly Vector3[] _rest, _points;
            private readonly Vector2[] _ink, _uv;
            private readonly float[] _room;
            private readonly int[] _below;
            private readonly Vector3 _up;
            private readonly float _travel;

            public RollPanel(Transform root, Transform part)
            {
                _renderer = part.GetComponent<MeshRenderer>();
                _mesh = part.GetComponent<MeshFilter>().mesh;
                _mesh.MarkDynamic();
                _points = _mesh.vertices;
                _rest = (Vector3[])_points.Clone();
                _uv = _mesh.uv;
                _ink = (Vector2[])_uv.Clone();
                var local = root.worldToLocalMatrix * part.localToWorldMatrix;
                _up = local.inverse.MultiplyVector(Vector3.up);
                _room = new float[_points.Length];
                _below = new int[_points.Length];
                for (int i = 0; i < _points.Length; i++)
                {
                    _room[i] = Floor + High - local.MultiplyPoint3x4(_rest[i]).y;
                    _travel = Mathf.Max(_travel, _room[i]);
                    _below[i] = i;
                }
                var triangles = _mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                    for (int j = 0; j < 3; j++)
                        for (int k = 0; k < 3; k++)
                        {
                            int a = triangles[i + j], b = triangles[i + k];
                            if (_room[b] <= _room[a]) continue;
                            var offset = _rest[b] - _rest[a] + _up * (_room[b] - _room[a]);
                            if (offset.sqrMagnitude < 0.000001f) _below[a] = b;
                        }
            }

            public void Slide(float rise)
            {
                _renderer.enabled = rise < _travel;
                if (!_renderer.enabled) return;
                for (int i = 0; i < _points.Length; i++)
                {
                    _points[i] = _rest[i] + _up * Mathf.Min(rise, _room[i]);
                    int j = _below[i];
                    _uv[i] = Vector2.Lerp(_ink[i], _ink[j], Mathf.InverseLerp(_room[i], _room[j], rise));
                }
                _mesh.vertices = _points;
                _mesh.uv = _uv;
                _mesh.RecalculateBounds();
            }

            public void Dispose() => Object.Destroy(_mesh);
        }
    }
}
