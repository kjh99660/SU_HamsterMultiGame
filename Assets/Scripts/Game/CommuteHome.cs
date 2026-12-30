using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 퇴근 버스(SYS-16 24~30번): AI 햄스터들이 우르르 달려와 탄다 → 문이 닫히고 노을 속으로 떠난다 → 밤길을 달리는 버스 안. 버스 안에서 하루의 기록이 뜬다(DayRecordView).
    // 버스는 실제로 달리지 않는다. 맵 위로 띄워 놓고 길, 가로등, 나무를 뒤로 흘린다. HomeStage가 쓴다.
    public sealed class CommuteHome
    {
        public const float DoorAt = 5.4f, GoAt = 6.6f, RideAt = 9.6f, RecordAt = 10.4f;   // 기록은 HomeSystem.ReadySeconds(14초)부터 닫을 수 있다
        public float Veil { get; private set; }

        private const int _seats = 8;
        private const float _run = 4.2f, _gap = 0.8f, _cruise = 9f, _reach = 36f;
        private static readonly Color32[] _furs = { new Color32(226, 162, 92, 255), new Color32(196, 188, 178, 255), new Color32(172, 116, 70, 255), new Color32(240, 214, 170, 255) };

        private sealed class Passing
        {
            public Transform Root;
            public float X, Z, Speed;
        }

        private readonly Sunflower.ShuttleDoor _door;
        private readonly Transform _bus, _set, _cabin, _beams;
        private readonly Vector3 _home;
        private readonly Quaternion _turn;
        private readonly GoodsModel _paint;
        private readonly Material _glow;
        private readonly HamsterModel[] _runners = new HamsterModel[_seats];
        private readonly List<HamsterModel> _riders = new List<HamsterModel>();
        private readonly List<Vector3> _path = new List<Vector3>();
        private readonly List<Passing> _passing = new List<Passing>();
        private readonly Light[] _sweeps = new Light[2];
        private float _pathLength;
        private string _crew;
        private int _players;

        // 버스를 찾지 못하면 null. 그때는 기록만 보여 준다.
        public static CommuteHome Begin(Transform parent, GoodsModel paint, Material screen)
        {
            var door = Object.FindFirstObjectByType<Sunflower.ShuttleDoor>();
            return door != null ? new CommuteHome(door, parent, paint, screen) : null;
        }

        private CommuteHome(Sunflower.ShuttleDoor door, Transform parent, GoodsModel paint, Material screen)
        {
            _door = door;
            _paint = paint;
            _bus = door.transform;
            _home = _bus.position;
            _turn = _bus.rotation;
            _glow = OutlineShell.Paint(screen, paint.Paint(new Color32(255, 255, 255, 255)));
            _glow.SetColor("_BaseColor", new Color(1f, 0.86f, 0.58f));
            _glow.SetFloat("_Cull", 2f);
            _set = new GameObject("Ride home").transform;
            _set.SetParent(parent, false);
            CommuteIntro.Walkway(_bus, _path);
            _path.Reverse();
            for (int i = 1; i < _path.Count; i++) _pathLength += (_path[i] - _path[i - 1]).magnitude;
            for (int i = 0; i < _runners.Length; i++)
            {
                _runners[i] = HamsterModel.Build(_set, paint, _furs[i % _furs.Length], null, null);
                _runners[i].Root.gameObject.SetActive(false);
            }
            _beams = CommuteIntro.Beams(_bus, paint);
            _beams.gameObject.SetActive(false);
            _cabin = Cabin();
            Road();
        }

        // 버스 안의 등
        private Transform Cabin()
        {
            var root = new GameObject("Cabin lights").transform;
            root.SetParent(_bus, false);
            foreach (float z in new[] { 1.7f, -1.9f })
            {
                var lamp = new GameObject("Lamp").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = new Vector3(0f, 2.35f, z);
                lamp.type = LightType.Point;
                lamp.range = 5f;
                lamp.intensity = 5f;
                lamp.color = new Color(1f, 0.84f, 0.62f);
                lamp.shadows = LightShadows.None;
            }
            return root;
        }

        // 창밖으로 흘러가는 밤길
        private void Road()
        {
            var road = new GameObject("Night road").transform;
            road.SetParent(_set, false);
            road.SetPositionAndRotation(_home + Vector3.up * _lift, _turn);
            _road = road;
            var pole = _paint.Paint(new Color32(70, 76, 86, 255));
            var leaf = _paint.Paint(new Color32(38, 58, 52, 255));
            var trunk = _paint.Paint(new Color32(52, 42, 36, 255));
            var line = _paint.Paint(new Color32(196, 190, 170, 255));
            GoodsModel.Part(road, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(170f, 0.1f, 170f), Vector3.zero, _paint.Paint(new Color32(44, 60, 48, 255)));
            GoodsModel.Part(road, PrimitiveType.Cube, new Vector3(-1.6f, -0.13f, 0f), new Vector3(9f, 0.1f, 170f), Vector3.zero, _paint.Paint(new Color32(44, 46, 54, 255)));
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                    GoodsModel.Part(road, PrimitiveType.Sphere, new Vector3(s * (62f + i % 2 * 9f), -4f, -54f + i * 36f), new Vector3(44f, 20f + i % 3 * 6f, 50f), Vector3.zero, _paint.Paint(new Color32(34, 44, 62, 255)));
            for (float z = -_reach; z < _reach - 0.1f; z += 4f) GoodsModel.Part(Pass(road, -3f, z, _cruise), PrimitiveType.Cube, new Vector3(0f, -0.07f, 0f), new Vector3(0.16f, 0.02f, 1.7f), Vector3.zero, line);
            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var lamp = Pass(road, side < 0f ? -7.4f : 4.6f, -_reach + i * 6f, _cruise);
                GoodsModel.Part(lamp, PrimitiveType.Cylinder, new Vector3(0f, 2f, 0f), new Vector3(0.1f, 2.1f, 0.1f), Vector3.zero, pole);
                GoodsModel.Part(lamp, PrimitiveType.Cube, new Vector3(-side * 0.5f, 4.1f, 0f), new Vector3(1.1f, 0.07f, 0.1f), Vector3.zero, pole);
                GoodsModel.Part(lamp, PrimitiveType.Sphere, new Vector3(-side * 0.95f, 4f, 0f), new Vector3(0.42f, 0.22f, 0.34f), Vector3.zero, _glow);
            }
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, tall = 2.2f + i * 5 % 7 * 0.35f;
                var tree = Pass(road, side * (12f + i * 7 % 5 * 2.2f), -_reach + i * 4f, _cruise * 0.8f);
                GoodsModel.Part(tree, PrimitiveType.Cylinder, new Vector3(0f, tall * 0.3f, 0f), new Vector3(0.3f, tall * 0.35f, 0.3f), Vector3.zero, trunk);
                GoodsModel.Part(tree, PrimitiveType.Sphere, new Vector3(0f, tall, 0f), new Vector3(tall * 0.9f, tall * 1.1f, tall * 0.9f), Vector3.zero, leaf);
            }
            for (int i = 0; i < _sweeps.Length; i++)
            {
                var light = new GameObject("Passing light").AddComponent<Light>();
                light.transform.SetParent(road, false);
                light.type = LightType.Point;
                light.range = 7f;
                light.intensity = 12f;
                light.color = new Color(1f, 0.78f, 0.46f);
                light.shadows = LightShadows.None;
                _sweeps[i] = light;
            }
            road.gameObject.SetActive(false);
        }

        private const float _lift = 24f;
        private Transform _road;

        private Transform Pass(Transform road, float x, float z, float speed)
        {
            var root = new GameObject("Passing").transform;
            root.SetParent(road, false);
            root.localPosition = new Vector3(x, 0f, z);
            _passing.Add(new Passing { Root = root, X = x, Z = z, Speed = speed });
            return root;
        }

        // ---------- 버스에 앉은 햄스터들 ----------

        // 플레이어가 앞자리에 앉고, 떠난 뒤에는 AI가 나머지 자리를 채운다. sack: 통로에 놓인 자루의 높이
        public void Crew(List<SimPlayer> players, bool full, float sack)
        {
            string crew = (full ? "full " : "wait ") + sack.ToString("0.00");
            foreach (var p in players) crew += " " + p.Id + p.Style.Key;
            if (crew == _crew) return;
            _crew = crew;
            foreach (var one in _riders) Object.Destroy(one.Root.gameObject);
            _riders.Clear();
            foreach (var p in players) if (_riders.Count < _seats) _riders.Add(HamsterModel.Build(_set, _paint, p.Style));
            _players = _riders.Count;
            while (full && _riders.Count < _seats) _riders.Add(HamsterModel.Build(_set, _paint, _furs[_riders.Count % _furs.Length], null, null));
            if (_sack != null) Object.Destroy(_sack.gameObject);
            _sack = new GameObject("Sunflower seed sack").transform;
            _sack.SetParent(_bus, false);
            _sack.localPosition = new Vector3(0f, 0.82f + sack * 0.5f, -0.9f);
            _sack.localRotation = Quaternion.Euler(0f, 180f, 0f);   // 해바라기가 앞을 본다
            SackModel.Build(_sack, _paint, sack);
        }

        private Transform _sack;

        private void Seat(float t)
        {
            for (int i = 0; i < _riders.Count; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, sway = Mathf.Sin(t * 1.7f + i * 0.4f) * 4f;
                var one = _riders[i];
                one.Move(_bus.TransformPoint(new Vector3(side * 0.79f, 1.23f, 0.74f - i / 2 * 1.16f)), _bus.rotation, false, false, false, motionSpeed: 0f);
                one.Body.localPosition = Vector3.zero;
                if (i < _players)
                {
                    // 플레이어는 깨어서 서로 돌아보고 들썩인다.
                    float look = Mathf.Sin(t * 0.7f + i * 1.9f);
                    one.Body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(t * 3.1f + i)) * 0.035f);
                    one.Body.localRotation = Quaternion.Euler(3f, look * 34f, sway * 0.7f);
                    continue;
                }
                float nod = Mathf.Repeat(t * 0.33f + i * 0.31f, 1f), drop = nod < 0.85f ? Mathf.SmoothStep(0f, 1f, nod / 0.85f) : 1f - (nod - 0.85f) / 0.15f;
                one.Body.localRotation = Quaternion.Euler(7f + 26f * drop, 0f, sway + (i % 3 == 0 ? -side * 11f : 0f));
            }
        }

        // ---------- 장면 ----------

        private static void Aim(Camera lens, Vector3 at, Vector3 look, float fov, float side = 0f)
        {
            lens.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at) * Quaternion.Euler(0f, side, 0f));
            lens.fieldOfView = fov;
        }

        // 버스 앞쪽에서 뒤를 돌아본다. side만큼 고개를 돌리면 햄스터들이 화면 왼쪽으로 가고 오른쪽에 기록이 뜬다.
        private void Inside(Camera lens, float t, float side)
        {
            Seat(t);
            Aim(lens, _bus.TransformPoint(new Vector3(0.05f, 1.95f, 2.75f)), _bus.TransformPoint(new Vector3(-0.05f, 1.5f, -1.8f)), 58f, side);
        }

        // 서 있는 버스에서 친구를 기다린다.
        public void Wait(Camera lens, float t)
        {
            Veil = 0f;
            _bus.SetPositionAndRotation(_home, _turn);
            Inside(lens, t, 0f);
        }

        public void Draw(Camera lens, float t)
        {
            bool ride = t >= RideAt;
            if (_road.gameObject.activeSelf != ride) _road.gameObject.SetActive(ride);
            bool beams = t >= GoAt - 0.6f && !ride;
            if (_beams.gameObject.activeSelf != beams) _beams.gameObject.SetActive(beams);
            if (t < GoAt) Board(lens, t);
            else if (!ride) Leave(lens, t - GoAt);
            else Drive(lens, t - RideAt);
            if (t >= DoorAt) _door.Close();
            StaffDoorView.Guest = t < 3f;   // 달려 나오는 동안 직원 문이 열려 있다
            float cut = Mathf.Abs(t - RideAt);
            Veil = Mathf.Max(1f - Mathf.Clamp01(t / 0.6f), 1f - Mathf.Clamp01(cut / 0.55f));
        }

        // AI들이 직원 문 쪽에서 달려와 차례로 탄다.
        private void Board(Camera lens, float t)
        {
            _bus.SetPositionAndRotation(_home, _turn);
            Seat(t);
            for (int i = 0; i < _runners.Length; i++)
            {
                float s = _pathLength - 14.5f - i * _gap + _run * t;   // 끝(통로 안쪽)까지 남은 거리로 줄을 세운다
                bool show = s > 0f && s < _pathLength - 1f;
                var one = _runners[i].Root.gameObject;
                if (one.activeSelf != show) one.SetActive(show);
                if (!show) continue;
                Vector3 at = Along(s), way = Along(s + 0.35f) - Along(s - 0.12f);
                way.y = 0f;
                at.y += Mathf.Abs(Mathf.Sin(s * 3.4f + i)) * 0.11f;
                _runners[i].Move(at, way.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(way) : _turn, false, false, false);
            }
            float k = Mathf.SmoothStep(0f, 1f, t / GoAt);
            Aim(lens, Vector3.Lerp(new Vector3(9.8f, 1f, 24.4f), new Vector3(10.2f, 0.95f, 24.9f), k), Vector3.Lerp(new Vector3(12.3f, 0.75f, 21.5f), new Vector3(13.6f, 1f, 21.1f), k), 46f);
        }

        // 노을 속으로 떠난다.
        private void Leave(Camera lens, float t)
        {
            foreach (var one in _runners) if (one.Root.gameObject.activeSelf) one.Root.gameObject.SetActive(false);
            float x = _home.x - 0.5f * t * t;
            _bus.SetPositionAndRotation(new Vector3(x, _home.y + Mathf.Abs(Mathf.Sin(t * 6f)) * 0.01f, _home.z), _turn * Quaternion.Euler(-0.8f * Mathf.Clamp01(t) * Mathf.Exp(-t * 0.8f), 0f, 0f));
            Seat(t + GoAt);
            float k = Mathf.SmoothStep(0f, 1f, t / (RideAt - GoAt));
            Aim(lens, Vector3.Lerp(new Vector3(6.4f, 1.2f, 21.8f), new Vector3(5.2f, 1.5f, 22f), k), new Vector3(x - 4f, 1.4f, 19.7f), 44f);
        }

        // 밤길을 달린다. 기록을 닫을 때까지 이어진다.
        private void Drive(Camera lens, float t)
        {
            _bus.SetPositionAndRotation(_home + Vector3.up * _lift, _turn);
            Vector3 at = _bus.TransformPoint(new Vector3(0.05f, 1.95f, 2.75f));
            _bus.position += Vector3.up * (Mathf.Abs(Mathf.Sin(t * 5.2f)) * 0.018f);
            foreach (var one in _passing)
            {
                float z = Mathf.Repeat(one.Z - one.Speed * t + _reach, _reach * 2f) - _reach;
                one.Root.localPosition = new Vector3(one.X, 0f, z);
            }
            for (int i = 0; i < _sweeps.Length; i++) _sweeps[i].transform.localPosition = new Vector3(i == 0 ? -4.2f : 3.6f, 3.4f, Mathf.Repeat(i * 6f - _cruise * t, 12f) - 6f);
            Inside(lens, t, 17f * Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 0.9f));
            lens.transform.position = at;
        }

        private Vector3 Along(float s)
        {
            s = Mathf.Max(0f, s);
            for (int i = 1; i < _path.Count; i++)
            {
                float d = (_path[i] - _path[i - 1]).magnitude;
                if (s <= d) return Vector3.Lerp(_path[i - 1], _path[i], s / d);
                s -= d;
            }
            return _path[_path.Count - 1];
        }

        public void Remove()
        {
            StaffDoorView.Guest = false;
            if (_bus != null)
            {
                _bus.SetPositionAndRotation(_home, _turn);
                _door.Open();
            }
            foreach (var part in new[] { _beams, _cabin, _sack, _set }) if (part != null) Object.Destroy(part.gameObject);
            if (_glow != null) Object.Destroy(_glow);
        }
    }
}
