using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 점심시간의 식당: 식탁의 식판, 우는 AI의 눈물, 솥의 김, 아주머니와 던진 것, 막힌 문. 판을 읽기만 한다. WorkView가 만든다.
    public sealed class CafeView
    {
        private sealed class Shot
        {
            public Transform Root;
            public Vector3 At;
            public bool Seen;
        }

        private sealed class Bit
        {
            public Transform Body;
            public Vector3 Speed, Size;
            public float Age;
        }

        private readonly Transform _parent;
        private readonly GoodsModel _paint;
        private readonly CafeModel _room;
        private readonly LadyModel _lady;
        private readonly CapsuleCollider _solid;
        private readonly GameObject[] _plates = new GameObject[WorkMap.Seats];
        private readonly Transform[] _tears = new Transform[WorkMap.Seats * 2], _steam = new Transform[12];
        private readonly Dictionary<int, Shot> _shots = new Dictionary<int, Shot>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<Bit> _bits = new List<Bit>();
        private readonly Material _steamMaterial, _steel, _wood, _rice, _red, _green;
        private Vector3 _at;
        private Quaternion _turn = Quaternion.identity;
        private float _anger;
        private bool _here;

        public CafeView(Transform parent, Transform layout, GoodsModel paint)
        {
            _parent = parent;
            _paint = paint;
            _room = new CafeModel(layout, paint);
            _steel = paint.Paint(new Color32(196, 204, 210, 255));
            _wood = paint.Paint(new Color32(202, 152, 92, 255));
            _rice = paint.Paint(new Color32(252, 249, 238, 255));
            _red = paint.Paint(new Color32(214, 66, 44, 255));
            _green = paint.Paint(new Color32(86, 158, 72, 255));
            _lady = new LadyModel(parent, paint);
            _solid = _lady.Hamster.Root.gameObject.AddComponent<CapsuleCollider>();   // 플레이어가 몸을 뚫고 지나가지 못한다
            _solid.radius = WorkMap.BossRadius / LadyModel.Scale;
            _solid.height = 1f;
            _solid.center = Vector3.up * 0.5f;
            _lady.Hamster.Root.gameObject.SetActive(false);
            var tear = paint.Paint(new Color32(110, 190, 240, 255));
            for (int i = 0; i < WorkMap.Seats; i++)
            {
                var plate = new GameObject("Lunch " + (i + 1)).transform;
                plate.SetParent(_room.Root, false);
                plate.SetPositionAndRotation(WorkMap.PlateSpot(i), Quaternion.Euler(0f, WorkMap.SeatYaw(i), 0f));
                TrayModel.Build(plate, paint, MealState.Full);
                plate.gameObject.SetActive(false);
                _plates[i] = plate.gameObject;
            }
            for (int i = 0; i < _tears.Length; i++)
            {
                _tears[i] = GoodsModel.Part(_room.Root, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.07f, 0.11f, 0.07f), Vector3.zero, tear);
                _tears[i].gameObject.SetActive(false);
            }
            _steamMaterial = new Material(paint.Paint(Color.white)) { name = "Cafe steam", renderQueue = 3000 };
            _steamMaterial.SetOverrideTag("RenderType", "Transparent");
            _steamMaterial.SetFloat("_Surface", 1f);
            _steamMaterial.SetFloat("_ZWrite", 0f);
            _steamMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _steamMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _steamMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _steamMaterial.SetColor("_BaseColor", new Color(1f, 0.96f, 0.91f, 0.17f));
            for (int i = 0; i < _steam.Length; i++)
                _steam[i] = GoodsModel.Part(_room.Root, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.zero, _steamMaterial);
        }

        public void Dispose()
        {
            _room.Dispose();
            Object.Destroy(_steamMaterial);
        }

        public void Draw(GameSession session, GameSim sim)
        {
            var lady = sim.State.Lady;
            foreach (var e in session.FrameEvents)
            {
                if (e.Type == SimEventType.LadyHurt || e.Type == SimEventType.LadyBlocked || e.Type == SimEventType.LadyBanged) _lady.Flash();
                else if (e.Type == SimEventType.LadyAttacked)
                {
                    _lady.Swing();
                    if (e.Id == (int)LadyAttack.Dish) Splash(e.To + Vector3.up * 0.8f, lady.Aim, 34, 5.5f);
                    else if (e.Id == (int)LadyAttack.Paddle) Splash(e.To + Vector3.up * 0.7f + lady.Aim * 0.8f, lady.Aim, 12, 2.5f, true);
                }
                else if (e.Type == SimEventType.LadyShotGone && e.Id == (int)LadyAttack.Tray) Splash(e.To, Vector3.zero, 6, 1.5f);
            }
            DrawMeals(sim);
            DrawSteam(sim.State.Shift.Lunch);
            DrawLady(session, sim, lady);
            DrawShots(lady);
            DrawBits();

            // 문: 싸우는 동안 안에서는 나갈 수 없고, 밖에서는 들어올 수 있다(SYS-13 20번). 문턱에 선 사람은 가두지 않는다.
            var me = session.Mode == SessionMode.Playing && session.Player != null ? session.Player.transform.position : Vector3.zero;
            _room.Gate.enabled = lady.Fighting && WorkMap.InCafe(me) && me.z < WorkMap.CafeTop - 0.25f;
            if (_room.Bars.gameObject.activeSelf != _room.Gate.enabled) _room.Bars.gameObject.SetActive(_room.Gate.enabled);
        }

        private void DrawMeals(GameSim sim)
        {
            for (int i = 0; i < WorkMap.Seats; i++)
            {
                SimWorker w = null;
                foreach (var one in sim.State.Workers) if (one.Seat == i) w = one;
                bool plate = w != null && w.Meal == DinerState.Eating, cry = w != null && w.Meal == DinerState.Crying && w.Path.Count == 0 && w.Down <= 0f;
                if (_plates[i].activeSelf != plate) _plates[i].SetActive(plate);
                for (int k = 0; k < 2; k++)
                {
                    var tear = _tears[i * 2 + k];
                    if (tear.gameObject.activeSelf != cry) tear.gameObject.SetActive(cry);
                    if (!cry) continue;
                    float run = Mathf.Repeat(Time.time * 1.5f + i * 0.37f + k * 0.5f, 1f), side = k == 0 ? -1f : 1f;
                    tear.localPosition = w.Position + Quaternion.Euler(0f, w.YawDeg, 0f) * new Vector3(side * (0.2f + run * 0.22f), 0.68f + 0.5f * run * (0.8f - run * 1.9f), 0.42f + run * 0.1f);
                }
            }
        }

        private void DrawSteam(bool on)
        {
            for (int i = 0; i < _steam.Length; i++)
            {
                var puff = _steam[i];
                if (puff.gameObject.activeSelf != on) puff.gameObject.SetActive(on);
                if (!on) continue;
                float run = Mathf.Repeat(Time.time * 0.35f + i * 0.27f, 1f);
                // 주방 FBX의 세 솥 윗면에서 시작해 가늘게 피어오른다.
                float x = 10.2f + i % 3 * 1.5f;
                puff.localPosition = new Vector3(x + Mathf.Sin(i * 2f + run * 4f) * 0.13f, 1.15f + run * 0.92f, -14.55f);
                puff.localScale = new Vector3(0.18f, 0.4f, 0.15f) * Mathf.Sin(run * Mathf.PI);
            }
        }

        // ---------- 아주머니 ----------

        private void DrawLady(GameSession session, GameSim sim, SimLady lady)
        {
            var root = _lady.Hamster.Root.gameObject;
            if (root.activeSelf != lady.Here) root.SetActive(lady.Here);
            if (!lady.Here)
            {
                _here = false;
                _anger = 0f;
                return;
            }
            var turn = Quaternion.Euler(0f, lady.YawDeg, 0f);
            float pull = 1f - Mathf.Exp(-Time.deltaTime * 18f);
            _at = !_here || (_at - lady.Position).sqrMagnitude > 36f ? lady.Position : Vector3.Lerp(_at, lady.Position, pull);
            _turn = _here ? Quaternion.Slerp(_turn, turn, pull) : turn;
            _here = true;
            float anger = lady.Fighting ? 0.7f + sim.Ladies.Phase * 0.15f : lady.Won ? 0f : 0.7f * lady.Anger / Mathf.Max(1f, sim.Tuning.LadyPatience - 1f);
            _anger = Mathf.MoveTowards(_anger, anger, Time.deltaTime * 0.8f);
            // 뛰어넘는 동안과 배식대 안쪽에서는 막지 않는다. 내 몸과 겹쳐 있으면 비켜난 뒤에 막는다.
            bool stands = lady.Stage == LadyStage.Walk || lady.Stage == LadyStage.Windup || lady.Stage == LadyStage.Guard;
            bool clear = session.Player == null || ThingSystem.Flat(session.Player.transform.position, _at) > WorkMap.BossRadius + WorkMap.BodyRadius + 0.02f;
            if (!stands) _solid.enabled = false;
            else if (clear) _solid.enabled = true;
            // 배식할 때만 시선을 상판 위로 올리고, 뛰어넘을 때는 기존 궤도로 이어진다.
            float lift = Mathf.InverseLerp(WorkMap.CounterBack, WorkMap.LadySpot.z, _at.z) * 0.165f;
            _lady.Draw(lady, _anger, _at + Vector3.up * lift, _turn, lady.Stage == LadyStage.Windup ? Mathf.Clamp01(lady.Timer / sim.Tuning.BossWindupSeconds) : 0f);
        }

        private void DrawShots(SimLady lady)
        {
            foreach (var shown in _shots.Values) shown.Seen = false;
            foreach (var shot in lady.Shots)
            {
                if (!_shots.TryGetValue(shot.Id, out var shown))
                {
                    shown = new Shot { Root = new GameObject(shot.Kind.ToString()).transform, At = shot.Position };
                    shown.Root.SetParent(_parent, false);
                    if (shot.Kind == LadyAttack.Tray)
                    {
                        TrayModel.Build(shown.Root, _paint, MealState.Empty);
                        shown.Root.localScale = Vector3.one * 1.4f;   // 폭 0.6m
                    }
                    else LadyModel.Ladle(shown.Root, _steel, _wood);
                    _shots[shot.Id] = shown;
                }
                shown.Seen = true;
                shown.At = Vector3.Lerp(shown.At, shot.Position, 1f - Mathf.Exp(-Time.deltaTime * 30f));
                var way = Quaternion.LookRotation(shot.Way);
                shown.Root.SetPositionAndRotation(shown.At, shot.Kind == LadyAttack.Tray ? Quaternion.Euler(8f, shot.Age * 900f, 0f) : way * Quaternion.Euler(90f, 0f, shot.Age * 700f));
            }
            _gone.Clear();
            foreach (var pair in _shots) if (!pair.Value.Seen) _gone.Add(pair.Key);
            foreach (int id in _gone)
            {
                Object.Destroy(_shots[id].Root.gameObject);
                _shots.Remove(id);
            }
        }

        // ---------- 튀는 음식 ----------

        // way 쪽 90도로 흩뿌린다. way가 0이면 사방으로 튄다.
        private void Splash(Vector3 from, Vector3 way, int count, float speed, bool rice = false)
        {
            for (int i = 0; i < count; i++)
            {
                var side = way.sqrMagnitude > 0.01f ? Quaternion.Euler(0f, Random.Range(-45f, 45f), 0f) * way : Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                float size = Random.Range(0.06f, 0.15f);
                var bit = new Bit { Speed = side * (speed * Random.Range(0.5f, 1.2f)) + Vector3.up * Random.Range(0.5f, 2.6f), Size = new Vector3(size * 1.3f, size * 0.8f, size) };
                bit.Body = GoodsModel.Part(_parent, PrimitiveType.Sphere, from, bit.Size, new Vector3(0f, i * 40f, 0f), rice || i % 3 == 0 ? _rice : i % 3 == 1 ? _red : _green);
                _bits.Add(bit);
            }
        }

        private void DrawBits()
        {
            const float life = 1.5f;
            float dt = Time.deltaTime;
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var bit = _bits[i];
                bit.Age += dt;
                if (bit.Age >= life)
                {
                    Object.Destroy(bit.Body.gameObject);
                    _bits.RemoveAt(i);
                    continue;
                }
                bit.Speed.y -= 11f * dt;
                var at = bit.Body.position + bit.Speed * dt;
                if (at.y < 0.05f)
                {
                    at.y = 0.05f;
                    bit.Speed = Vector3.zero;
                }
                bit.Body.position = at;
                bit.Body.localScale = bit.Size * Mathf.Clamp01((life - bit.Age) * 3f);
            }
        }
    }
}
