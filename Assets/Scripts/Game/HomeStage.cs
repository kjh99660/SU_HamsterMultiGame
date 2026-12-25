using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    // 퇴근 시간의 무대: 맵을 노을로 바꾸고, 버스에 앉은 동안 카메라를 잡는다. 장면은 CommuteHome, 글은 DayRecordView, 규칙은 HomeSystem이다.
    public sealed class HomeStage : MonoBehaviour
    {
        private const int _sunset = 1086, _dusk = 1098, _night = 1215;   // 18:06, 18:18, 20:15

        public GameSession Session;
        public float RideTime { get; private set; } = -1f;   // 버스가 떠난 뒤 지난 초. 아니면 음수다
        public bool Waiting { get; private set; }            // 앉아서 친구를 기다린다
        public float Veil { get; private set; }

        private readonly List<SimPlayer> _seated = new List<SimPlayer>();
        private SkyClock _sky;
        private CommuteHome _bus;
        private bool _tried;
        private float _fov, _wait;

        private void LateUpdate()
        {
            var sim = Session != null && Session.Mode == SessionMode.Playing ? Session.Sim : null;
            var player = Session != null ? Session.Player : null;
            if (sim == null || player == null || player.CameraPivot == null) return;
            var shift = sim.State.Shift;
            bool ride = shift.Phase == ShiftPhase.Ride || shift.Phase == ShiftPhase.DayOver;
            var me = Session.Local;
            bool sit = ride || (me != null && me.Seated);
            Waiting = sit && !ride;
            if (shift.Leaving) Evening(ride);
            player.Riding = sit;
            Tick(shift, ride);
            var lens = player.CameraPivot.GetComponent<Camera>();
            if (!sit)
            {
                Leave(lens);
                return;
            }
            if (_bus == null && !_tried)
            {
                _tried = true;
                var work = GetComponent<WorkView>();
                var look = FindFirstObjectByType<GameLook>();
                if (work != null && work.Models != null) _bus = CommuteHome.Begin(transform, work.Models, look != null ? look.ScreenMaterial : null);
            }
            if (_bus == null || lens == null) return;
            if (_fov <= 0f) _fov = lens.fieldOfView;
            _seated.Clear();
            foreach (var p in sim.State.Players) if (p.Present && p.Seated) _seated.Add(p);
            _bus.Crew(_seated, ride, sim.Home.SackHeight);
            _wait += Time.deltaTime;
            if (ride) _bus.Draw(lens, RideTime);
            else _bus.Wait(lens, _wait);
            Veil = _bus.Veil;
        }

        // 판의 시간은 틱마다 뛰므로 화면의 시간은 프레임마다 흘리고 판에서 벗어나지 않게 잡는다.
        private void Tick(SimShift shift, bool ride)
        {
            if (!ride)
            {
                RideTime = -1f;
                return;
            }
            RideTime = Mathf.Clamp(Mathf.Max(0f, RideTime) + (Session.Paused ? 0f : Time.deltaTime), shift.Timer - 0.1f, shift.Timer + 0.1f);
        }

        private void Evening(bool ride)
        {
            if (gameObject.scene != SceneManager.GetActiveScene()) return;
            if (_sky == null) _sky = new SkyClock(gameObject.scene);
            _sky.Set(!ride ? _sunset : RideTime >= CommuteHome.RideAt ? _night : _dusk);
        }

        // 버스에서 다시 내렸다.
        private void Leave(Camera lens)
        {
            Veil = 0f;
            _tried = false;
            if (_bus == null) return;
            _bus.Remove();
            _bus = null;
            if (lens != null && _fov > 0f) lens.fieldOfView = _fov;
        }

        private void OnDestroy()
        {
            if (_bus != null) _bus.Remove();
            if (_sky != null) _sky.Restore();
        }
    }
}
