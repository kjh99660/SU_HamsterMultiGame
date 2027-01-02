using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 일을 돕는 AI 햄스터를 그린다. 판을 읽기만 한다. WorkView가 만든다.
    public sealed class WorkersView
    {
        private static readonly Color32[] _hats = { new Color32(250, 206, 48, 255), new Color32(58, 128, 220, 255), new Color32(222, 62, 52, 255) };
        private static readonly Color32[] _furs = { new Color32(226, 162, 92, 255), new Color32(196, 188, 178, 255), new Color32(172, 116, 70, 255), new Color32(240, 214, 170, 255) };

        public static Color32 Fur(int id) => _furs[id % _furs.Length];
        // 직원의 털색은 이름을 따른다. 번호가 밀려도 바뀌지 않는다.
        public static Color32 Fur(SimWorker w) => w.Helper == HelperKind.Lady ? new Color32(232, 190, 142, 255) : w.Helper == HelperKind.Uncle ? new Color32(172, 116, 70, 255) : Fur(StaffSystem.Hired(w) ? w.Name : w.Id);

        private sealed class Body
        {
            public HamsterModel Model;
            public WorkerRole Role;
            public HelperKind Helper;
            public Color32 Fur;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Puff, Refuse, Yawn;                 // 볼이 부푼 정도, 고개를 젓는, 하품하는 남은 초
            public Transform[] Dust;                         // 빨라진 AI의 발밑 먼지
            public float[] DustAge;
            public Vector3 DustFrom;
            public int DustNext;
        }

        private const float _dustSeconds = 0.5f, _refuseSeconds = 0.9f, _yawnSeconds = 1.4f;

        private readonly Transform _parent;
        private readonly GoodsModel _paint;
        private readonly List<Body> _bodies = new List<Body>();

        public IEnumerable<Transform> Roots
        {
            get
            {
                foreach (var body in _bodies) if (body.Model != null) yield return body.Model.Root;
            }
        }

        public WorkersView(Transform parent, GoodsModel paint)
        {
            _parent = parent;
            _paint = paint;
        }

        public void Draw(GameSession session, GameSim sim)
        {
            var workers = sim.State.Workers;
            while (_bodies.Count > workers.Count)
            {
                ClearDust(_bodies[_bodies.Count - 1]);
                Object.Destroy(_bodies[_bodies.Count - 1].Model.Root.gameObject);
                _bodies.RemoveAt(_bodies.Count - 1);
            }
            foreach (var e in session.FrameEvents)
            {
                if (!Has(e.Id)) continue;
                if (e.Type == SimEventType.WorkerSlapped) _bodies[e.Id].Model.Slap(e.Amount);
                else if (e.Type == SimEventType.WorkerHit) _bodies[e.Id].Model.Impact(e.To, e.Amount > 0f);
                else if (e.Type == SimEventType.WorkerRefused) _bodies[e.Id].Refuse = _refuseSeconds;
                else if (e.Type == SimEventType.WorkerSlowed) _bodies[e.Id].Yawn = _yawnSeconds;
            }
            // 쉬는 시간에는 모자를 벗는다(SYS-09 56번).
            bool hat = sim.State.Shift.Phase != ShiftPhase.Break, away = sim.State.Shift.Phase == ShiftPhase.Ride;   // 버스가 떠나면 CommuteHome이 그린다
            // 종이 울리고 치우는 동안 온 트럭의 4분의 3 이상을 보냈으면 환호하고, 아니면 고개를 숙인다(P-220, P-263).
            int mood = sim.State.Shift.Phase != ShiftPhase.Clearing ? 0 : sim.State.Shift.Met ? 1 : -1;
            for (int i = 0; i < workers.Count; i++)
            {
                var w = workers[i];
                if (i >= _bodies.Count) _bodies.Add(new Body { Position = w.Position, Rotation = Quaternion.Euler(0f, w.YawDeg, 0f) });
                var body = _bodies[i];
                var fur = Fur(w);
                if (body.Model == null || body.Role != w.Role || body.Helper != w.Helper || !body.Fur.Equals(fur))
                {
                    if (body.Model != null) Object.Destroy(body.Model.Root.gameObject);
                    body.Helper = w.Helper;
                    body.Fur = fur;
                    body.Model = w.Helper == HelperKind.Uncle ? new BossModel(_parent, _paint, true).Hamster : w.Helper == HelperKind.Lady ? new LadyModel(_parent, _paint, true).Hamster : HamsterModel.Build(_parent, _paint, fur, WorkerSystem.Rests(w) ? (Color32?)null : _hats[(int)w.Role], null);   // 일하지 않는 AI는 보호모를 쓰지 않는다
                    body.Role = w.Role;
                }
                bool gone = away || w.Away;   // 배식하러 갔거나 아직 나오지 않은 도우미
                if (body.Model.Root.gameObject.activeSelf == gone) body.Model.Root.gameObject.SetActive(!gone);
                DrawDust(body, !gone && BarnSystem.Boosted(w) && w.Down <= 0f);
                if (gone) continue;
                float pull = 1f - Mathf.Exp(-Time.deltaTime * 14f);
                var feet = w.Position;
                feet.y = Mathf.Max(feet.y, SawdustLayout.Height(feet.x, feet.z));
                var to = session.Smooth(body.Position, feet);
                body.Position = (body.Position - to).sqrMagnitude > 16f ? to : Vector3.Lerp(body.Position, to, pull);
                body.Rotation = Quaternion.Slerp(body.Rotation, Quaternion.Euler(0f, w.YawDeg, 0f), pull);
                body.Model.Show(w.Smoking, w.Role == WorkerRole.Buyer && w.Mood == WorkerMood.Calm && w.Stun <= 0f && w.Down <= 0f, w.Mood != WorkerMood.Calm);
                if (body.Model.Hat != null && body.Model.Hat.activeSelf != hat) body.Model.SetHat(hat);
                // 노는 AI만 졸거나 춤춘다(P-209). 다음 일을 기다리는 AI는 일터를 둘러본다.
                body.Model.Idle(sim.State.Shift.Phase == ShiftPhase.Working && WorkerSystem.Loafing(w) && w.Mood == WorkerMood.Calm && w.Panic <= 0f && w.Stun <= 0f && w.Down <= 0f, w.Id % 2);
                bool crying = w.Meal == DinerState.Crying, clap = sim.State.Lady.Clap > 0f && w.Meal == DinerState.Eating, eating = CafeSystem.CanTouch(w) && !clap;
                body.Model.Feel(crying && w.Path.Count == 0 ? -1 : clap ? 1 : WorkerSystem.Rests(w) || w.Mood != WorkerMood.Calm || w.Stun > 0f || w.Down > 0f ? 0 : mood);
                body.Model.Move(body.Position, body.Rotation, eating || w.Chew > 0f || w.Held >= 0 || w.Stage == WorkerStage.AtSource || w.Stage == WorkerStage.AtGoal || sim.Workers.Checking(w.Locker) || (w.Busy > 0f && w.Path.Count == 0 && w.Stage == WorkerStage.Idle && sim.State.Shift.Phase == ShiftPhase.Working), w.Stun > 0f, w.Down > 0f,
                    sim.Workers.VelocityOf(w).magnitude, session.Tuning.RunningSpeed, worker: !StaffSystem.Helps(w));
                if (StaffSystem.Helps(w)) continue;
                Fed(body, w);
                // 먹을 때는 고개를 까딱이며 볼을 부풀리고, 싸우는 동안에는 식탁 밑에 납작 엎드려 떤다(SYS-13 21번).
                bool hidden = CafeSystem.Hidden(w);
                float beat = Time.time * 7f + i * 1.7f;
                if (eating)
                {
                    body.Model.Body.localRotation *= Quaternion.Euler(6f + Mathf.Abs(Mathf.Sin(beat * 0.5f)) * 14f, 0f, 0f);
                    body.Model.Body.localScale = new Vector3(1f + Mathf.Abs(Mathf.Sin(beat)) * 0.05f, 1f, 1f);
                }
                else if (hidden) body.Model.Body.localRotation *= Quaternion.Euler(0f, Mathf.Sin(Time.time * 50f + i) * 3f, 0f);
                body.Model.Root.localScale = hidden ? new Vector3(1f, 0.55f, 0.95f) : Vector3.one;
            }
        }

        // 해바라기씨(SYS-14): 볼에 넣으면 오물거리고, 빠른 동안 볼이 불룩하고, 끝나면 홀쭉해지며 하품한다. 이미 먹었으면 고개를 젓는다.
        private static void Fed(Body body, SimWorker w)
        {
            float dt = Time.deltaTime;
            body.Puff = Mathf.MoveTowards(body.Puff, BarnSystem.Boosted(w) ? 1f : 0f, dt * 2.5f);
            body.Refuse = Mathf.Max(0f, body.Refuse - dt);
            body.Yawn = Mathf.Max(0f, body.Yawn - dt);
            bool chew = w.Chew > 0f;
            body.Model.Puff(body.Puff * (chew ? 0.8f + 0.2f * Mathf.Sin(Time.time * 30f) : 1f), chew);
            if (chew) body.Model.Body.localRotation *= Quaternion.Euler(Mathf.Abs(Mathf.Sin(Time.time * 15f)) * 8f, 0f, 0f);
            if (body.Refuse > 0f) body.Model.Body.localRotation *= Quaternion.Euler(0f, Mathf.Sin(body.Refuse * 21f) * 26f * Mathf.Clamp01(body.Refuse * 4f), 0f);
            if (body.Yawn > 0f) body.Model.Body.localRotation *= Quaternion.Euler(-22f * Mathf.Sin(body.Yawn / _yawnSeconds * Mathf.PI), 0f, 0f);
        }

        // 걸은 자리마다 먼지가 하나씩 피어올랐다 사라진다. 사라지는 중이던 것은 효과가 끝나도 마저 그린다.
        private void DrawDust(Body body, bool on)
        {
            if (body.Dust == null)
            {
                if (!on) return;
                body.Dust = new Transform[6];
                body.DustAge = new float[6];
                var tan = _paint.Paint(new Color32(214, 200, 174, 255));
                for (int i = 0; i < body.Dust.Length; i++)
                {
                    body.Dust[i] = GoodsModel.Part(_parent, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.zero, tan);
                    body.DustAge[i] = _dustSeconds;
                }
            }
            if (on && (body.Position - body.DustFrom).sqrMagnitude > 0.16f)
            {
                body.DustFrom = body.Position;
                body.DustAge[body.DustNext] = 0f;
                body.Dust[body.DustNext].position = body.Position + body.Rotation * new Vector3(body.DustNext % 2 == 0 ? -0.18f : 0.18f, 0.08f, -0.3f);
                body.DustNext = (body.DustNext + 1) % body.Dust.Length;
            }
            for (int i = 0; i < body.Dust.Length; i++)
            {
                if (body.DustAge[i] >= _dustSeconds) continue;
                body.DustAge[i] = Mathf.Min(_dustSeconds, body.DustAge[i] + Time.deltaTime);
                float k = body.DustAge[i] / _dustSeconds;
                body.Dust[i].position += Vector3.up * (Time.deltaTime * 0.5f);
                body.Dust[i].localScale = Vector3.one * (0.3f * Mathf.Sin(k * Mathf.PI));
            }
        }

        private static void ClearDust(Body body)
        {
            if (body.Dust == null) return;
            foreach (var puff in body.Dust) Object.Destroy(puff.gameObject);
            body.Dust = null;
        }

        // 든 것이 있을 자리
        public void Hand(int worker, ThingType type, out Vector3 at, out Quaternion turn)
        {
            var body = _bodies[worker];
            turn = body.Rotation;
            at = body.Position + turn * new Vector3(0f, type == ThingType.Box ? 0.5f : 0.46f, type == ThingType.Box ? 0.68f : 0.5f);
        }

        public bool Has(int worker) => worker >= 0 && worker < _bodies.Count;
    }
}
