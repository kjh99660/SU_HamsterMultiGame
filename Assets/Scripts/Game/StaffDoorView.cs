using UnityEngine;

namespace Assets.Scripts
{
    // 직원용 작은 문. 플레이어나 AI가 다가가면 바깥으로 열리고 멀어지면 닫힌다. 근무 중에도 이 문으로 나간다(P-115, P-149).
    // 여는 방법은 기획에 없어서 저절로 열리게 했다(임시). 화면마다 판의 위치로 정하므로 따로 보내지 않는다.
    public sealed class StaffDoorView : MonoBehaviour
    {
        public GameSession Session;
        public Transform Leaf;                      // 문짝. 원점이 경첩이다
        public Collider Blocker;                    // 문짝의 부딪히는 판정. 닫혀 있을 때만 켠다
        public Vector3 Center = new Vector3(8.62f, 0f, 15f);
        public float OpenDistance = 2f, OpenAngle = 100f, Seconds = 0.35f;

        public static bool Guest;                   // 인트로의 햄스터가 문 앞에 있다(CommuteIntro)

        public bool IsOpen => _open > 0f;           // 조금이라도 열려 있다(StateSounds)

        private Quaternion _closed;
        private float _open;

        private void Awake()
        {
            if (Leaf != null) _closed = Leaf.localRotation;
        }

        private void Update()
        {
            if (Leaf == null || Session == null) return;
            float target = SomeoneNear() ? 1f : 0f;
            if (Mathf.Approximately(_open, target)) return;
            _open = Mathf.MoveTowards(_open, target, Time.deltaTime / Mathf.Max(0.05f, Seconds));
            Leaf.localRotation = _closed * Quaternion.Euler(0f, OpenAngle * Mathf.SmoothStep(0f, 1f, _open), 0f);
            if (Blocker != null) Blocker.enabled = _open <= 0f;
        }

        private bool SomeoneNear()
        {
            if (Guest) return true;
            var sim = Session.Shown;
            if (sim == null) return false;
            if (Session.Mode == SessionMode.Playing && Session.Player != null && Near(Session.Player.transform.position)) return true;   // 내 몸은 판보다 먼저 움직인다
            foreach (var p in sim.State.Players)
                if (p.Present && p.Id != Session.LocalPlayerId && Near(p.Position)) return true;
            foreach (var w in sim.State.Workers) if (Near(w.Position) && (w.Path.Count > 0 || w.Mood != WorkerMood.Calm)) return true;   // 드나드는 AI
            return false;
        }

        private bool Near(Vector3 position)
        {
            float x = position.x - Center.x, z = position.z - Center.z;
            return x * x + z * z <= OpenDistance * OpenDistance;
        }
    }
}
