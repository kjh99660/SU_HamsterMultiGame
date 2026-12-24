using UnityEngine;

namespace Assets.Scripts
{
    // 메뉴의 소리 세 가지. Resources/Sounds의 Ui_Tick, Ui_Tap, Ui_Stamp를 쓴다. 파일이 없으면 계산해 만든 짧은 소리로 대신한다.
    // 크기는 설정의 효과음을 따른다.
    public sealed class UiSound
    {
        private const int _rate = 44100;

        private readonly AudioSource _source;
        private readonly AudioClip _tick, _tap, _stamp;

        public UiSound(GameObject owner)
        {
            _source = owner.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _tick = File("Ui_Tick") ?? Make("Ui tick", 0.03f, (t, k) => Mathf.Sin(t * 1900f * 6.283f) * (1f - k) * (1f - k) * 0.16f);
            _tap = File("Ui_Tap") ?? Make("Ui tap", 0.09f, (t, k) => (Mathf.Sin(t * Mathf.Lerp(620f, 380f, k) * 6.283f) * 0.4f + Noise(t) * 0.12f) * Mathf.Pow(1f - k, 3f));
            _stamp = File("Ui_Stamp") ?? Make("Ui stamp", 0.26f, (t, k) => (Mathf.Sin(t * Mathf.Lerp(150f, 55f, k) * 6.283f) * 0.8f + Noise(t) * 0.35f * Mathf.Exp(-t * 60f)) * Mathf.Pow(1f - k, 2.5f));
        }

        public void Tick() => Play(_tick, "Ui_Tick");
        public void Tap() => Play(_tap, "Ui_Tap");
        public void Stamp() => Play(_stamp, "Ui_Stamp");

        // 없으면 진짜 null을 돌려준다(Unity의 가짜 null은 ??에 걸리지 않는다).
        private static AudioClip File(string key)
        {
            var clips = SoundLibrary.Clips(key);
            return clips.Length > 0 ? clips[0] : null;
        }

        private void Play(AudioClip clip, string key)
        {
            if (_source != null) _source.PlayOneShot(clip, SoundLibrary.Def(key).Volume * GameSettings.Effects);
        }

        private static float Noise(float t)
        {
            float v = Mathf.Sin(t * 91234.7f) * 43758.5f;
            return (v - Mathf.Floor(v)) * 2f - 1f;
        }

        private static AudioClip Make(string name, float seconds, System.Func<float, float, float> wave)
        {
            int count = Mathf.CeilToInt(seconds * _rate);
            var data = new float[count];
            for (int i = 0; i < count; i++) data[i] = wave((float)i / _rate, (float)i / count);
            var clip = AudioClip.Create(name, count, 1, _rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
