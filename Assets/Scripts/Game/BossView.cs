using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 흡연장 싸움의 모습: 아저씨, 담배 연기, 고리, 꽁초, 기절한 사람 머리 위의 별. 판을 읽기만 한다. WorkView가 만든다.
    // 연기 속에서는 덩어리를 감추고 안개를 짙게 해 1m 앞까지만 보이게 한다. 밖에서는 연기 덩어리로 보인다(SYS-12 26번, Q-46).
    public sealed class BossView
    {
        private sealed class Shown
        {
            public Transform Root;
            public Transform[] Parts;
            public Vector3[] Places;
            public Vector3 Last;
            public bool Seen;
        }

        public static float Smother { get; private set; }   // 내 눈이 연기에 묻힌 정도 0~1. WorkHud가 화면을 뿌옇게 덮는다

        private readonly Transform _parent;
        private readonly GoodsModel _paint;
        private readonly BossModel _model;
        private readonly CapsuleCollider _solid;
        private readonly GameLook _look;
        private readonly Material _pale, _grey, _ring, _ember, _hot, _star;
        private readonly Dictionary<int, Shown> _hazards = new Dictionary<int, Shown>();
        private readonly Dictionary<int, Shown> _stars = new Dictionary<int, Shown>();
        private readonly List<int> _gone = new List<int>();
        private Vector3 _at;
        private Quaternion _turn = Quaternion.identity;
        private bool _here;

        public BossView(Transform parent, GoodsModel paint)
        {
            _parent = parent;
            _paint = paint;
            _model = new BossModel(parent, paint, false);
            _solid = _model.Hamster.Root.gameObject.AddComponent<CapsuleCollider>();   // 플레이어가 몸을 뚫고 지나가지 못한다
            _solid.radius = WorkMap.BossRadius / BossModel.Scale;
            _solid.height = 1f;
            _solid.center = Vector3.up * 0.5f;
            _model.Hamster.Root.gameObject.SetActive(false);
            _pale = paint.Paint(new Color32(214, 214, 218, 255));
            _grey = paint.Paint(new Color32(190, 191, 198, 255));
            _ring = paint.Paint(new Color32(236, 236, 240, 255));
            _ember = paint.Paint(new Color32(255, 96, 28, 255));
            _hot = paint.Paint(new Color32(222, 52, 34, 255));
            _star = paint.Paint(new Color32(255, 218, 74, 255));
            _look = Object.FindFirstObjectByType<GameLook>();
            Smother = 0f;
        }

        public void Draw(GameSession session, GameSim sim)
        {
            var boss = sim.State.Boss;
            foreach (var e in session.FrameEvents)
            {
                if (e.Type == SimEventType.BossHurt) _model.Flash();
                else if (e.Type == SimEventType.BossSlapped) _model.Hamster.Slap(e.Amount);
            }
            DrawBoss(sim, boss);
            DrawHazards(sim, boss);
            DrawStars(session, sim);
            DrawSmother(session, sim, boss);
        }

        private void DrawBoss(GameSim sim, SimBoss boss)
        {
            var root = _model.Hamster.Root.gameObject;
            if (root.activeSelf != boss.Here) root.SetActive(boss.Here);
            if (!boss.Here)
            {
                _here = false;
                return;
            }
            var turn = Quaternion.Euler(0f, boss.YawDeg, 0f);
            float pull = 1f - Mathf.Exp(-Time.deltaTime * 18f);
            _at = !_here || (_at - boss.Position).sqrMagnitude > 36f ? boss.Position : Vector3.Lerp(_at, boss.Position, pull);
            _turn = _here ? Quaternion.Slerp(_turn, turn, pull) : turn;
            _here = true;
            _solid.enabled = boss.Position.y < 0.02f;   // 뛰어드는 동안에는 막지 않는다
            _model.Draw(boss, sim.Bosses.Phase, _at, _turn, boss.Stage == BossStage.Windup ? Mathf.Clamp01(boss.Timer / sim.Tuning.BossWindupSeconds) : 0f);
        }

        // ---------- 연기, 고리, 꽁초 ----------

        private void DrawHazards(GameSim sim, SimBoss boss)
        {
            foreach (var shown in _hazards.Values) shown.Seen = false;
            foreach (var hazard in boss.Hazards)
            {
                if (!_hazards.TryGetValue(hazard.Id, out var shown))
                {
                    shown = hazard.Kind == BossAttack.Smoke ? Cloud() : hazard.Kind == BossAttack.Donut ? Ring() : Butt();
                    shown.Root.position = shown.Last = hazard.Position;
                    _hazards[hazard.Id] = shown;
                }
                shown.Seen = true;
                if (hazard.Kind == BossAttack.Smoke) DrawCloud(sim, hazard, shown);
                else if (hazard.Kind == BossAttack.Donut) DrawRing(hazard, shown);
                else DrawButt(sim, hazard, shown);
            }
            Sweep(_hazards);
        }

        private void Sweep(Dictionary<int, Shown> all)
        {
            _gone.Clear();
            foreach (var pair in all) if (!pair.Value.Seen) _gone.Add(pair.Key);
            foreach (int id in _gone)
            {
                Object.Destroy(all[id].Root.gameObject);
                all.Remove(id);
            }
        }

        private Shown Make(string name, int parts)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_parent, false);
            return new Shown { Root = root, Parts = new Transform[parts], Places = new Vector3[parts] };
        }

        private Shown Cloud()
        {
            const int count = 40;
            var cloud = Make("Smoke", count);
            for (int i = 0; i < count; i++)
            {
                float r = 2.25f * Mathf.Sqrt((i + 0.5f) / count), a = i * 2.39996f;
                cloud.Places[i] = new Vector3(Mathf.Sin(a) * r, 0.35f + (1f - r / 2.5f) * 0.9f + i % 3 * 0.42f, Mathf.Cos(a) * r);
                cloud.Parts[i] = GoodsModel.Part(cloud.Root, PrimitiveType.Sphere, cloud.Places[i], Vector3.one, Vector3.zero, i % 2 == 0 ? _pale : _grey);
            }
            return cloud;
        }

        private void DrawCloud(GameSim sim, BossHazard hazard, Shown cloud)
        {
            bool inside = Covers(sim, hazard, HamsterModel.Eye);
            if (cloud.Root.gameObject.activeSelf == inside) cloud.Root.gameObject.SetActive(!inside);
            if (inside) return;
            float grow = Mathf.SmoothStep(0f, 1f, hazard.Age / 0.35f) * Mathf.Clamp01((sim.Tuning.SmokeSeconds - hazard.Age) / 0.6f), t = Time.time;
            for (int i = 0; i < cloud.Parts.Length; i++)
            {
                cloud.Parts[i].localPosition = Vector3.Scale(cloud.Places[i], new Vector3(grow, 1f, grow)) + new Vector3(Mathf.Sin(t * 0.9f + i), Mathf.Sin(t * 1.3f + i * 1.7f), Mathf.Cos(t * 0.8f + i)) * 0.09f;
                cloud.Parts[i].localScale = Vector3.one * (grow * (1.15f + i % 4 * 0.14f + Mathf.Sin(t * 1.6f + i * 2.1f) * 0.06f));
            }
        }

        private static bool Covers(GameSim sim, BossHazard smoke, Vector3 eye) => eye.y < 2.6f && ThingSystem.Flat(eye, smoke.Position) < sim.Tuning.SmokeRadius;

        private Shown Ring()
        {
            const int count = 14;
            var ring = Make("Smoke ring", count);
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                ring.Places[i] = new Vector3(Mathf.Sin(a) * 0.4f, Mathf.Cos(a) * 0.4f, 0f);
                ring.Parts[i] = GoodsModel.Part(ring.Root, PrimitiveType.Sphere, ring.Places[i], Vector3.one * 0.2f, Vector3.zero, _ring);
            }
            return ring;
        }

        private static void DrawRing(BossHazard hazard, Shown ring)
        {
            ring.Last = Vector3.Lerp(ring.Last, hazard.Position, 1f - Mathf.Exp(-Time.deltaTime * 25f));
            float grow = Mathf.Lerp(0.35f, 1f, hazard.Age * 3f), wobble = Mathf.Sin(Time.time * 9f + hazard.Id) * 0.07f;
            ring.Root.SetPositionAndRotation(ring.Last, Quaternion.LookRotation(hazard.Way) * Quaternion.Euler(0f, 0f, hazard.Age * 200f));
            ring.Root.localScale = new Vector3(grow * (1f + wobble), grow * (1f - wobble), grow);
        }

        private Shown Butt()
        {
            var butt = Make("Cigarette butt", 3);
            butt.Parts[0] = new GameObject("Butt").transform;
            butt.Parts[0].SetParent(butt.Root, false);
            HamsterModel.Cigarette(butt.Parts[0], _paint);
            butt.Parts[1] = GoodsModel.Part(butt.Root, PrimitiveType.Cylinder, Vector3.up * 0.022f, new Vector3(0.76f, 0.006f, 0.76f), Vector3.zero, _hot);   // 밟히는 자리
            butt.Parts[2] = GoodsModel.Part(butt.Root, PrimitiveType.Sphere, Vector3.up * 0.08f, Vector3.one * 0.12f, Vector3.zero, _ember);
            return butt;
        }

        private static void DrawButt(GameSim sim, BossHazard hazard, Shown butt)
        {
            float k = Mathf.Clamp01(hazard.Age / sim.Tuning.ButtFlySeconds), left = sim.Tuning.ButtFlySeconds + sim.Tuning.ButtSeconds - hazard.Age;
            bool landed = k >= 1f;
            var at = Vector3.Lerp(hazard.Way, hazard.Position, k);
            if (!landed) at.y += 4f * k * (1f - k);
            butt.Root.position = landed ? hazard.Position : at;
            butt.Parts[0].localScale = Vector3.one * 2.2f;
            butt.Parts[0].localPosition = landed ? Vector3.up * 0.06f : Vector3.zero;
            butt.Parts[0].localRotation = landed ? Quaternion.Euler(-8f, hazard.Id * 97f, 0f) : Quaternion.Euler(hazard.Age * 1300f, hazard.Id * 97f, 0f);
            float glow = 0.75f + Mathf.Sin(Time.time * 11f + hazard.Id) * 0.25f, fade = Mathf.Clamp01(left);
            butt.Parts[1].gameObject.SetActive(landed);
            butt.Parts[1].localScale = new Vector3(0.76f * fade * (0.9f + glow * 0.1f), 0.006f, 0.76f * fade * (0.9f + glow * 0.1f));
            butt.Parts[2].gameObject.SetActive(landed);
            butt.Parts[2].localPosition = Quaternion.Euler(0f, hazard.Id * 97f, 0f) * new Vector3(0f, 0.09f, 0.2f);
            butt.Parts[2].localScale = Vector3.one * (0.15f * glow * fade);
        }

        // ---------- 기절한 사람 ----------

        // 누운 사람의 머리 위에 별이 돈다. 멀리서도 깨우러 갈 사람을 알아본다.
        private void DrawStars(GameSession session, GameSim sim)
        {
            foreach (var shown in _stars.Values) shown.Seen = false;
            foreach (var p in sim.State.Players)
            {
                if (!p.Present || !p.Out || p.Id == session.LocalPlayerId) continue;
                if (!_stars.TryGetValue(p.Id, out var shown))
                {
                    shown = Make("Stars", 5);
                    for (int i = 0; i < 5; i++) shown.Parts[i] = GoodsModel.Part(shown.Root, PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.12f, new Vector3(45f, 0f, 45f), _star);
                    _stars[p.Id] = shown;
                }
                shown.Seen = true;
                shown.Root.position = p.Position + Vector3.up * (1.05f + Mathf.Sin(Time.time * 3f) * 0.05f);
                for (int i = 0; i < 5; i++)
                {
                    float a = Time.time * 4f + i * Mathf.PI * 0.4f;
                    shown.Parts[i].localPosition = new Vector3(Mathf.Sin(a) * 0.42f, Mathf.Sin(a * 2f) * 0.06f, Mathf.Cos(a) * 0.42f);
                }
            }
            Sweep(_stars);
        }

        // ---------- 연기 속의 시야 ----------

        private void DrawSmother(GameSession session, GameSim sim, SimBoss boss)
        {
            float target = 0f;
            if (session.Mode == SessionMode.Playing)
                foreach (var hazard in boss.Hazards)
                    if (hazard.Kind == BossAttack.Smoke && Covers(sim, hazard, HamsterModel.Eye)) target = Mathf.Max(target, Mathf.Clamp01(hazard.Age / 0.35f) * Mathf.Clamp01((sim.Tuning.SmokeSeconds - hazard.Age) / 0.6f));
            Smother = Mathf.MoveTowards(Smother, target, Time.deltaTime * 6f);
            if (_look != null) _look.Smother = Smother;
        }
    }
}
