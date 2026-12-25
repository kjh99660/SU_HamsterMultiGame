using UnityEngine;

namespace Assets.Scripts
{
    // 퇴근 버스(CommuteHome)의 소리: 우르르 달려오는 발소리 → 문 → 경적과 달리는 소리 → 기록에 도장이 찍히는 소리.
    public sealed class HomeSounds
    {
        private static readonly float[] _squeaks = { 0.8f, 2.6f, 4.1f };

        private readonly SoundPlayer _player;
        private float _last = -1f, _step;

        public HomeSounds(SoundPlayer player)
        {
            _player = player;
        }

        // t: 버스가 떠난 뒤 지난 초. 아니면 음수다.
        public void Tick(float t)
        {
            float from = _last;
            _last = t;
            if (t < 0f) return;
            foreach (float at in _squeaks) if (Passed(from, t, at)) _player.Play("Squeak", null, 0.5f);
            if (Passed(from, t, CommuteHome.DoorAt)) _player.Play("Bus_Door");
            if (Passed(from, t, CommuteHome.GoAt)) _player.Play("Bus_Horn", null, 0.6f);
            if (t >= CommuteHome.GoAt) _player.Loop("bus", "Bus_Ride");
            if (Passed(from, t, CommuteHome.RecordAt + 1.3f) || Passed(from, t, CommuteHome.RecordAt + 2f)) _player.Play("Ui_Stamp");
            if (t > CommuteHome.DoorAt - 0.6f) return;
            _step -= Time.deltaTime;
            if (_step > 0f) return;
            _step = Random.Range(0.04f, 0.09f);
            _player.Play("Step", null, Random.Range(0.4f, 0.8f));
        }

        private static bool Passed(float from, float to, float at) => from < at && to >= at;
    }
}
