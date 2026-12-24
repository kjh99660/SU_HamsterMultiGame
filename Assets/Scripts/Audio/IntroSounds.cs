using UnityEngine;

namespace Assets.Scripts
{
    // 인트로(CommuteIntro)의 소리: 달리는 버스 → 멈추며 치익 → 문 → 줄지어 걷는 발소리. 시간은 CommuteIntro의 장면과 맞춘다.
    public sealed class IntroSounds
    {
        private const float _stop = 3.5f, _door = 6.7f, _walk = 7.5f, _in = 14.4f;
        private static readonly float[] _squeaks = { 7.3f, 9.1f, 11.8f };

        private readonly SoundPlayer _player;
        private float _last = -1f, _step;
        private AudioSource _brake;

        public IntroSounds(SoundPlayer player)
        {
            _player = player;
        }

        // t: 인트로의 초. 인트로가 아니면 음수다.
        public void Tick(float t)
        {
            float from = _last;
            _last = t;
            bool skipped = from >= 0f && (t < 0f || t - from > 1f);
            if (skipped) _player.Stop(_brake, "Bus_Stop");
            if (t < 0f || skipped || t >= CommuteIntro.Length) return;
            if (t < _stop) _player.Loop("bus", "Bus_Ride");
            if (Passed(from, t, _stop)) _brake = _player.Play("Bus_Stop");
            if (Passed(from, t, _door)) _player.Play("Bus_Door");
            foreach (float at in _squeaks) if (Passed(from, t, at)) _player.Play("Squeak", null, 0.5f);
            if (t < _walk || t > _in) return;
            _step -= Time.deltaTime;
            if (_step > 0f) return;
            _step = Random.Range(0.06f, 0.13f);   // 여덟 마리의 발소리가 겹친다
            _player.Play("Step", null, Random.Range(0.4f, 0.8f));
        }

        private static bool Passed(float from, float to, float at) => from < at && to >= at;
    }
}
