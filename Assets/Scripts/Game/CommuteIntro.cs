using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 인트로(P-212, 글 없이): 새벽 버스 안에서 조는 햄스터들 → 물류센터에 멈추는 버스 → 문이 열리고 하나씩 내린다 → 줄지어 직원 문으로 들어간다.
    // 맵에 서 있는 아트의 버스(Staff Shuttle)와 시간대 조명(WarehouseLighting)을 잠깐 빌려 쓰고, 길가의 나무를 버스 길 밖으로 밀어 두고(RoadsideRow), 끝나면 Remove가 모두 제자리로 돌린다. TitleStage가 쓴다.
    public sealed class CommuteIntro
    {
        public const float Length = 15.4f;
        public float Veil { get; private set; } = 1f;

        private const float _rideEnd = 3.4f, _stopAt = 6.6f, _doorAt = 6.75f, _doorCut = 7.1f, _walkAt = 7.5f, _lineCut = 10.9f;
        private const float _from = 37.5f, _rideSpeed = 3.2f;      // 버스가 달리기 시작하는 x, 버스 안을 보여 주는 동안의 속도
        private const float _walk = 2.3f, _gap = 0.6f, _wait = 0.38f;
        private const int _dawnFrom = 292, _dawnTo = 338;          // 새벽 4시 52분에서 5시 38분까지 밝아 온다
        private static readonly Color32[] _helmets = { new Color32(250, 206, 48, 255), new Color32(58, 128, 220, 255), new Color32(222, 62, 52, 255) };
        private static readonly Color32[] _cloths = { new Color32(214, 74, 88, 255), new Color32(70, 132, 200, 255), new Color32(92, 168, 96, 255), new Color32(236, 176, 62, 255) };
        private static readonly Vector3 _staffDoor = new Vector3(8.62f, 0f, 15f);

        private readonly Sunflower.ShuttleDoor _door;
        private readonly RoadsideRow _row;
        private readonly Transform _bus, _set, _beams;
        private readonly Vector3 _home;
        private readonly Quaternion _homeTurn;
        private readonly HamsterModel[] _line = new HamsterModel[8];   // 맨 앞이 내가 꾸민 햄스터다
        private readonly List<Vector3> _path = new List<Vector3>();
        private readonly float _pathLength;
        private readonly GameLook _look;
        private readonly Sunflower.WarehouseLighting _light;
        private readonly Light _sun;
        private readonly Color _sunColor, _sky, _equator, _ground;
        private readonly float _sunPower;
        private readonly Quaternion _sunTurn;
        private int _minute = -1;
        private bool _opened;

        // 버스를 찾지 못하면 null. 그때는 인트로 없이 시작한다.
        public static CommuteIntro Begin(Transform parent, GoodsModel paint, bool lit)
        {
            var door = Object.FindFirstObjectByType<Sunflower.ShuttleDoor>();
            return door != null ? new CommuteIntro(door, parent, paint, lit) : null;
        }

        // lit: 게임 씬이 활성 씬이라 조명을 바꿔도 된다
        private CommuteIntro(Sunflower.ShuttleDoor door, Transform parent, GoodsModel paint, bool lit)
        {
            _door = door;
            _bus = door.transform;
            _home = _bus.position;
            _homeTurn = _bus.rotation;
            _row = new RoadsideRow(_home);   // 길가의 나뭇가지가 버스 안으로 들어오지 않게 한다
            door.Close();
            _set = new GameObject("Intro set").transform;
            _set.SetParent(parent, false);
            _beams = Beams(paint);
            for (int i = 0; i < _line.Length; i++)
            {
                // 동료들은 보호모를 쓰고 도시락 보따리를 들었다. 형광 조끼는 플레이어만 입는다(P-107).
                _line[i] = i == 0 ? HamsterModel.Build(_set, paint, GameSettings.Style) : HamsterModel.Build(_set, paint, StyleCatalog.Furs[(GameSettings.Style.Fur + i) % StyleCatalog.Furs.Length], _helmets[i % _helmets.Length], null);
                if (i % 3 == 2) continue;
                var cloth = paint.Paint(_cloths[i % _cloths.Length]);
                GoodsModel.Part(_line[i].Body, PrimitiveType.Sphere, new Vector3(0f, 0.38f, 0.43f), new Vector3(0.27f, 0.21f, 0.23f), Vector3.zero, cloth);
                foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(_line[i].Body, PrimitiveType.Sphere, new Vector3(s * 0.055f, 0.505f, 0.43f), new Vector3(0.12f, 0.06f, 0.06f), new Vector3(0f, 0f, s * 28f), cloth);
            }
            // 내려서 걷는 길: 통로 → 계단 → 정류장 → 버스 앞을 돌아 → 직원 문
            foreach (var at in new[] { new Vector3(0f, 0.8f, -1.8f), new Vector3(0f, 0.8f, 3.73f), new Vector3(0.52f, 0.6f, 3.73f), new Vector3(0.82f, 0.4f, 3.73f), new Vector3(1.12f, 0.2f, 3.73f), new Vector3(1.5f, 0f, 3.73f), new Vector3(2.2f, 0f, 3.75f) }) _path.Add(_bus.TransformPoint(at));
            _path.Add(new Vector3(11.4f, 0f, 22.1f));
            _path.Add(new Vector3(8.9f, 0f, 19.2f));
            _path.Add(new Vector3(8.62f, 0f, 16.8f));
            _path.Add(new Vector3(8.62f, 0f, 12.2f));
            for (int i = 1; i < _path.Count; i++) _pathLength += (_path[i] - _path[i - 1]).magnitude;

            if (!lit) return;
            _sun = RenderSettings.sun;
            if (_sun != null)
            {
                _sunColor = _sun.color;
                _sunPower = _sun.intensity;
                _sunTurn = _sun.transform.rotation;
            }
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _light = new Sunflower.WarehouseLighting(door.gameObject.scene);
            _look = Object.FindFirstObjectByType<GameLook>();
            if (_look != null) _look.Haze = _light.Mist;
        }

        // 전조등. 버스에 붙어 함께 움직인다.
        private Transform Beams(GoodsModel paint)
        {
            var root = new GameObject("Intro headlights").transform;
            root.SetParent(_bus, false);
            var glow = paint.Paint(new Color32(255, 246, 206, 255));
            foreach (float s in new[] { -1f, 1f })
            {
                GoodsModel.Part(root, PrimitiveType.Sphere, new Vector3(s * 0.86f, 0.74f, 4.78f), new Vector3(0.24f, 0.17f, 0.08f), Vector3.zero, glow);
                var lamp = new GameObject("Beam").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = new Vector3(s * 0.86f, 0.78f, 4.95f);
                lamp.transform.localRotation = Quaternion.Euler(7f, s * 3f, 0f);
                lamp.type = LightType.Spot;
                lamp.spotAngle = 58f;
                lamp.innerSpotAngle = 22f;
                lamp.range = 20f;
                lamp.intensity = 70f;
                lamp.color = new Color(1f, 0.93f, 0.76f);
                lamp.shadows = LightShadows.None;
            }
            return root;
        }

        public void Draw(Camera lens, float t)
        {
            Dawn(t);
            if (t < _rideEnd) Ride(lens, t);
            else if (t < _doorCut) Arrive(lens, t - _rideEnd);
            else GetOff(lens, t);
            if (!_opened && t >= _doorAt)
            {
                _opened = true;
                _door.Open();
            }
            // 처음과 끝, 버스 안에서 밖으로 넘어갈 때만 어두워진다.
            float cut = Mathf.Abs(t - _rideEnd);
            Veil = Mathf.Max(1f - Mathf.Clamp01(t / 0.9f), Mathf.Max(1f - Mathf.Clamp01(cut / 0.28f), Mathf.Clamp01((t - Length + 0.55f) / 0.5f)));
        }

        private void Dawn(float t)
        {
            if (_light == null) return;
            int minute = Mathf.RoundToInt(Mathf.Lerp(_dawnFrom, _dawnTo, t / Length));
            if (minute == _minute) return;
            _minute = minute;
            _light.SetTime(minute);
        }

        private void Drive(float x, float lift, float pitch) =>
            _bus.SetPositionAndRotation(new Vector3(x, _home.y + lift, _home.z), _homeTurn * Quaternion.Euler(pitch, 0f, 0f));

        private static void Aim(Camera lens, Vector3 at, Vector3 look, float fov)
        {
            lens.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at));
            lens.fieldOfView = fov;
        }

        // ---------- 달리는 버스 안 ----------

        private void Ride(Camera lens, float t)
        {
            float x = _from - _rideSpeed * t, bump = Mathf.Abs(Mathf.Sin(t * 5.2f)) * 0.018f;
            Drive(x, 0f, 0f);
            float k = Mathf.SmoothStep(0f, 1f, t / _rideEnd);
            Vector3 at = _bus.TransformPoint(new Vector3(0.05f, Mathf.Lerp(1.98f, 1.85f, k), Mathf.Lerp(2.85f, 2.4f, k))), look = _bus.TransformPoint(new Vector3(-0.1f, 1.48f, -1.8f));
            Drive(x, bump, 0f);
            Seat(t);
            Aim(lens, at, look, 58f);
        }

        // 두 줄로 앉아 있다. 나는 창밖을 보다 앞을 보고, 나머지는 고개를 떨구며 존다.
        private void Seat(float t)
        {
            for (int i = 0; i < _line.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, sway = Mathf.Sin(t * 1.7f + i * 0.4f) * 4f;
                var one = _line[i];
                one.Move(_bus.TransformPoint(new Vector3(side * 0.79f, 1.23f, 0.74f - i / 2 * 1.16f)), _bus.rotation, true, false, false);
                one.Body.localPosition = Vector3.zero;
                if (i == 0)
                {
                    one.Body.localRotation = Quaternion.Euler(3f, Mathf.Lerp(-62f, 8f, Mathf.SmoothStep(0f, 1f, (t - 1.3f) / 0.7f)), sway * 0.5f);
                    continue;
                }
                float nod = Mathf.Repeat(t * 0.42f + i * 0.31f, 1f), drop = nod < 0.85f ? Mathf.SmoothStep(0f, 1f, nod / 0.85f) : 1f - (nod - 0.85f) / 0.15f;
                one.Body.localRotation = Quaternion.Euler(5f + 24f * drop, 0f, sway + (i % 3 == 0 ? -side * 9f : 0f));
            }
        }

        // ---------- 정류장에 멈춘다 ----------

        private void Arrive(Camera lens, float t)
        {
            float k = Mathf.Clamp01(t / (_stopAt - _rideEnd)), left = 1f - k, after = Mathf.Max(0f, t - (_stopAt - _rideEnd));
            float x = _home.x + (_from - _home.x) * left * left;
            Drive(x, Mathf.Abs(Mathf.Sin(t * 6f)) * 0.012f * left, k < 1f ? 0.9f * k : 0.9f * Mathf.Exp(-5f * after) * Mathf.Cos(after * 11f));   // 멈추며 앞이 숙었다 돌아온다
            Seat(t + _rideEnd);
            float move = Mathf.SmoothStep(0f, 1f, t / (_doorCut - _rideEnd));
            Aim(lens, Vector3.Lerp(new Vector3(5.2f, 1.5f, 22f), new Vector3(7f, 1.15f, 21.8f), move), new Vector3(x - 4.2f, 1.3f, 19.7f), 42f);
        }

        // ---------- 하나씩 내려 줄지어 들어간다 ----------

        private void GetOff(Camera lens, float t)
        {
            Drive(_home.x, 0f, 0f);
            bool near = false;
            for (int i = 0; i < _line.Length; i++)
            {
                float s = 4.75f - i * _gap + _walk * Mathf.Max(0f, t - _walkAt - i * _wait);   // 앞에서부터 차례로 걷기 시작한다
                var one = _line[i].Root.gameObject;
                bool show = s < _pathLength;
                if (one.activeSelf != show) one.SetActive(show);
                if (!show) continue;
                Vector3 at = Along(s), way = Along(s + 0.35f) - Along(s - 0.12f);
                way.y = 0f;
                near |= ThingSystem.Flat(at, _staffDoor) < 2f;
                at.y += Mathf.Abs(Mathf.Sin(s * 4f)) * 0.06f;
                _line[i].Move(at, Quaternion.LookRotation(way), true, false, false);
            }
            StaffDoorView.Guest = near;
            if (t < _lineCut)
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - _doorCut) / (_lineCut - _doorCut));
                Aim(lens, Vector3.Lerp(new Vector3(10.2f, 0.95f, 24.9f), new Vector3(9.8f, 1f, 24.4f), k), Vector3.Lerp(new Vector3(13.5f, 0.95f, 21.1f), new Vector3(12.5f, 0.7f, 21.5f), k), 44f);
                return;
            }
            float end = Mathf.SmoothStep(0f, 1f, (t - _lineCut) / (Length - _lineCut));
            Aim(lens, Vector3.Lerp(new Vector3(4.2f, 1.4f, 20.6f), new Vector3(4.8f, 2f, 21.2f), end), Vector3.Lerp(new Vector3(9.4f, 0.7f, 18.3f), new Vector3(8.7f, 1.6f, 15.6f), end), 50f);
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
            var last = _path[_path.Count - 1];
            return last + (last - _path[_path.Count - 2]).normalized * s;
        }

        // 버스, 문, 조명, 안개를 처음대로 돌린다. 화면이 검을 때 부른다.
        public void Remove()
        {
            StaffDoorView.Guest = false;
            _row.Restore();
            if (_look != null) _look.Haze = null;
            if (_light != null)
            {
                _light.SetTime(Sunflower.WarehouseLighting.DefaultMinute);
                _light.ClearPreview();
                RenderSettings.ambientSkyColor = _sky;
                RenderSettings.ambientEquatorColor = _equator;
                RenderSettings.ambientGroundColor = _ground;
                if (_sun != null)
                {
                    _sun.color = _sunColor;
                    _sun.intensity = _sunPower;
                    _sun.transform.rotation = _sunTurn;
                }
            }
            if (_bus != null)
            {
                _bus.SetPositionAndRotation(_home, _homeTurn);
                _door.Open();
            }
            if (_beams != null) Object.Destroy(_beams.gameObject);
            if (_set != null) Object.Destroy(_set.gameObject);
        }
    }
}
