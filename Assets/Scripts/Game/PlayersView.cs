using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 다른 사람의 몸을 그린다(DP PlayersView의 자리). 판 상태를 읽기만 한다. 각자 꾸민 모습(HamsterStyle)으로 초롱이를 입힌다. 형광 조끼 색은 사람마다 다르다(P-107).
    // 판의 위치는 틱마다 바뀌므로 그린 자리를 판의 자리로 부드럽게 끌어당긴다.
    public sealed class PlayersView : MonoBehaviour
    {
        public GameSession Session;

        private Dictionary<int, Transform> _bodies = new Dictionary<int, Transform>();
        private Dictionary<int, HamsterModel> _models = new Dictionary<int, HamsterModel>();
        private Dictionary<int, HamsterStyle> _styles = new Dictionary<int, HamsterStyle>();
        private List<int> _gone = new List<int>();

        private void LateUpdate()
        {
            var session = Session;
            var sim = session != null ? session.Sim : null;
            _gone.Clear();
            foreach (var pair in _bodies)
                if (sim == null || pair.Key >= sim.State.Players.Count || !sim.State.Players[pair.Key].Present || sim.State.Players[pair.Key].Seated || pair.Key == session.LocalPlayerId || !_styles[pair.Key].Same(sim.State.Players[pair.Key].Style)) _gone.Add(pair.Key);
            foreach (int id in _gone)
            {
                Destroy(_bodies[id].gameObject);
                _bodies.Remove(id);
                _models.Remove(id);
            }
            if (sim == null || session.Mode != SessionMode.Playing) return;
            foreach (var e in session.FrameEvents)
                if ((e.Type == SimEventType.Slapped || e.Type == SimEventType.CrowbarSwung) && _models.TryGetValue(e.PlayerId, out var slapper)) slapper.Slap(e.Type == SimEventType.Slapped ? e.Amount : 1f);
            foreach (var p in sim.State.Players)
            {
                if (!p.Present || p.Seated || p.Id == session.LocalPlayerId) continue;   // 버스에 앉은 사람은 CommuteHome이 그린다
                var target = p.Position;
                if (!_bodies.TryGetValue(p.Id, out var body))
                {
                    body = Create(p.Id, p.Style);
                    if (body == null) continue;   // 재질이 아직 준비되지 않았다
                    body.position = target;
                    _bodies[p.Id] = body;
                }
                float pull = 1f - Mathf.Exp(-Time.deltaTime * 15f);
                body.position = (body.position - target).sqrMagnitude > 64f ? target : Vector3.Lerp(body.position, session.Smooth(body.position, target), pull);
                var model = _models[p.Id];
                model.Dizzy = VendorSystem.Dizzy(p);
                model.Show(p.Cigar > 0f, false, false);
                model.Shod(p.Sneakers);
                model.Move(body.position, Quaternion.Slerp(body.rotation, Quaternion.Euler(0f, p.YawDeg, 0f), pull), p.Held >= 0, p.Stun > 0f || p.Cough > 0f, p.Down > 0f,
                    p.Velocity.magnitude, session.Tuning.RunningSpeed * (p.Coffee > 0f ? session.Tuning.CoffeeSpeed : 1f));
            }
        }

        public const float BodyHeight = 1f, BodyWidth = 0.7f;   // DATA-04. PlayerController의 CharacterController와 맞춘다(HamsterSceneBuilder)

        private Transform Create(int id, HamsterStyle style)
        {
            var work = GetComponent<WorkView>();
            if (work == null || work.Models == null) return null;
            var model = HamsterModel.Build(transform, work.Models, style);
            _styles[id] = style;
            model.Root.name = "Player " + (id + 1);
            _models[id] = model;
            return model.Root;
        }

        private void OnDestroy()
        {
            foreach (var body in _bodies.Values)
                if (body != null) Destroy(body.gameObject);
            _bodies.Clear();
        }
    }
}
