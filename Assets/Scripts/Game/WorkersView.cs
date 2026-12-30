using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 일을 돕는 AI 햄스터를 그린다. 판을 읽기만 한다. WorkView가 만든다.
    public sealed class WorkersView
    {
        private static readonly Color32[] _hats = { new Color32(250, 206, 48, 255), new Color32(58, 128, 220, 255), new Color32(222, 62, 52, 255) };
        private static readonly Color32[] _furs = { new Color32(226, 162, 92, 255), new Color32(196, 188, 178, 255), new Color32(172, 116, 70, 255), new Color32(240, 214, 170, 255) };

        private sealed class Body
        {
            public HamsterModel Model;
            public WorkerRole Role;
            public bool Helper;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        private readonly Transform _parent;
        private readonly GoodsModel _paint;
        private readonly List<Body> _bodies = new List<Body>();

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
                Object.Destroy(_bodies[_bodies.Count - 1].Model.Root.gameObject);
                _bodies.RemoveAt(_bodies.Count - 1);
            }
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.WorkerSlapped && Has(e.Id)) _bodies[e.Id].Model.Slap(e.Amount);
            // 쉬는 시간에는 모자를 벗는다(SYS-09 56번).
            bool hat = sim.State.Shift.Phase != ShiftPhase.Break, away = sim.State.Shift.Phase == ShiftPhase.Ride;   // 버스가 떠나면 CommuteHome이 그린다
            // 종이 울리고 치우는 동안 목표를 채웠으면 환호하고, 못 채웠으면 고개를 숙인다(P-220).
            int mood = sim.State.Shift.Phase != ShiftPhase.Clearing ? 0 : sim.State.Shift.Met ? 1 : -1;
            for (int i = 0; i < workers.Count; i++)
            {
                var w = workers[i];
                if (i >= _bodies.Count) _bodies.Add(new Body { Position = w.Position, Rotation = Quaternion.Euler(0f, w.YawDeg, 0f) });
                var body = _bodies[i];
                if (body.Model == null || body.Role != w.Role || body.Helper != w.Helper)
                {
                    if (body.Model != null) Object.Destroy(body.Model.Root.gameObject);
                    body.Helper = w.Helper;
                    body.Model = w.Helper ? new BossModel(_parent, _paint, true).Hamster : HamsterModel.Build(_parent, _paint, _furs[i % _furs.Length], WorkerSystem.Rests(w) ? (Color32?)null : _hats[(int)w.Role], null);   // 일하지 않는 AI는 보호모를 쓰지 않는다
                    body.Role = w.Role;
                }
                if (body.Model.Root.gameObject.activeSelf == away) body.Model.Root.gameObject.SetActive(!away);
                if (away) continue;
                float pull = 1f - Mathf.Exp(-Time.deltaTime * 14f);
                var to = session.Smooth(body.Position, w.Position);
                body.Position = (body.Position - to).sqrMagnitude > 16f ? to : Vector3.Lerp(body.Position, to, pull);
                body.Rotation = Quaternion.Slerp(body.Rotation, Quaternion.Euler(0f, w.YawDeg, 0f), pull);
                body.Model.Show(w.Smoking, w.Role == WorkerRole.Buyer && w.Mood == WorkerMood.Calm && w.Stun <= 0f && w.Down <= 0f, w.Mood != WorkerMood.Calm);
                if (body.Model.Hat != null && body.Model.Hat.activeSelf != hat) body.Model.Hat.SetActive(hat);
                // 노는 AI만 졸거나 춤춘다(P-209). 다음 일을 기다리는 AI는 일터를 둘러본다.
                body.Model.Idle(sim.State.Shift.Phase == ShiftPhase.Working && WorkerSystem.Loafing(w) && w.Mood == WorkerMood.Calm && w.Panic <= 0f && w.Stun <= 0f && w.Down <= 0f, w.Id % 2);
                bool crying = w.Meal == DinerState.Crying, clap = sim.State.Lady.Clap > 0f && w.Meal == DinerState.Eating, eating = CafeSystem.CanTouch(w) && !clap;
                body.Model.Feel(crying && w.Path.Count == 0 ? -1 : clap ? 1 : WorkerSystem.Rests(w) || w.Mood != WorkerMood.Calm || w.Stun > 0f || w.Down > 0f ? 0 : mood);
                body.Model.Move(body.Position, body.Rotation, eating || w.Held >= 0 || w.Stage == WorkerStage.AtSource || w.Stage == WorkerStage.AtGoal || (w.Busy > 0f && w.Path.Count == 0 && w.Stage == WorkerStage.Idle && sim.State.Shift.Phase == ShiftPhase.Working), w.Stun > 0f, w.Down > 0f,
                    sim.Workers.VelocityOf(w).magnitude, session.Tuning.RunningSpeed, worker: !w.Helper);
                if (w.Helper) continue;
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
