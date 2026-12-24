using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 효과음을 튼다. AudioSource를 미리 만들어 돌려 쓴다. 맵의 소리는 2m까지 그대로 들리고 SoundDef.Reach에서 사라진다.
    // 되풀이하는 소리(Loop)는 프레임마다 다시 불러야 이어진다. 부르지 않으면 잦아들다 멈춘다.
    public sealed class SoundPlayer
    {
        private const int _voices = 28;
        private const float _near = 2f, _fadePerSecond = 6f;

        private sealed class Looping
        {
            public AudioSource Source;
            public float Volume;
            public int Frame;
        }

        private readonly Transform _root;
        private readonly AudioSource[] _pool = new AudioSource[_voices];
        private readonly float[] _volumes = new float[_voices];
        private readonly Dictionary<string, Looping> _loops = new Dictionary<string, Looping>();
        private readonly List<string> _done = new List<string>();
        private int _next;

        public float World = 1f;     // 맵의 소리의 크기. 시작 화면에서는 작게 들린다

        public SoundPlayer(Transform parent)
        {
            _root = new GameObject("Sounds").transform;
            _root.SetParent(parent, false);
            for (int i = 0; i < _voices; i++) _pool[i] = Source("Voice " + i);
        }

        private AudioSource Source(string name)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(_root, false);
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = _near;
            return source;
        }

        private static void Place(AudioSource source, Vector3? at, float reach)
        {
            source.spatialBlend = at.HasValue ? 1f : 0f;
            source.maxDistance = Mathf.Max(_near + 0.5f, reach);
            if (at.HasValue) source.transform.position = at.Value;
        }

        // at이 없으면 어디서나 똑같이 들린다(내 소리, 종, 화면의 소리).
        public AudioSource Play(string key, Vector3? at = null, float volume = 1f, float pitch = 1f)
        {
            var def = SoundLibrary.Def(key);
            float loud = def.Volume * volume * (at.HasValue ? World : 1f);
            if (loud <= 0.001f || Time.unscaledTime - def.Last < def.Gap) return null;
            if (at.HasValue && !Heard(at.Value, def.Reach)) return null;
            var clip = SoundLibrary.Pick(def);
            if (clip == null) return null;
            def.Last = Time.unscaledTime;
            int slot = Free();
            var source = _pool[slot];
            source.Stop();
            source.clip = clip;
            source.pitch = def.Pitch * pitch * (1f + Random.Range(-def.Jitter, def.Jitter));
            _volumes[slot] = loud;
            source.volume = loud * GameSettings.Effects;
            Place(source, at, def.Reach);
            source.Play();
            return source;
        }

        // 듣는 사람에게 닿지 않는 소리는 틀지 않는다.
        public Vector3 Ear;
        private bool Heard(Vector3 at, float reach) => (at - Ear).sqrMagnitude < reach * reach;

        // 노는 자리를 찾는다. 없으면 가장 오래전에 고른 자리를 쓴다.
        private int Free()
        {
            for (int i = 0; i < _voices; i++)
            {
                int slot = (_next + i) % _voices;
                if (_pool[slot].isPlaying) continue;
                _next = (slot + 1) % _voices;
                return slot;
            }
            int oldest = _next;
            _next = (_next + 1) % _voices;
            return oldest;
        }

        // 튼 소리를 끝나기 전에 멈춘다. 그 자리가 이미 다른 소리를 내고 있으면 두고 간다.
        public void Stop(AudioSource source, string key)
        {
            if (source == null || !source.isPlaying) return;
            if (System.Array.IndexOf(SoundLibrary.Clips(key), source.clip) >= 0) source.Stop();
        }

        // id: 같은 소리가 여러 곳에서 날 때 구분하는 이름
        public void Loop(string id, string key, Vector3? at = null, float volume = 1f, float pitch = 1f)
        {
            var def = SoundLibrary.Def(key);
            if (!_loops.TryGetValue(id, out var loop))
            {
                if (at.HasValue && !Heard(at.Value, def.Reach)) return;
                var clip = SoundLibrary.Pick(def);
                if (clip == null) return;
                loop = new Looping { Source = Source("Loop " + id) };
                loop.Source.clip = clip;
                loop.Source.loop = true;
                loop.Source.volume = 0f;
                loop.Source.time = Random.Range(0f, clip.length * 0.9f);
                loop.Source.Play();
                _loops[id] = loop;
            }
            Place(loop.Source, at, def.Reach);
            loop.Source.pitch = def.Pitch * pitch;
            loop.Volume = def.Volume * volume * (at.HasValue ? World : 1f);
            loop.Frame = Time.frameCount;
        }

        // 프레임의 끝에 한 번 부른다. 설정의 효과음 크기가 바로 듣는다.
        public void Tick()
        {
            for (int i = 0; i < _voices; i++) if (_pool[i].isPlaying) _pool[i].volume = _volumes[i] * GameSettings.Effects;
            _done.Clear();
            foreach (var pair in _loops)
            {
                var loop = pair.Value;
                bool wanted = loop.Frame == Time.frameCount;
                float target = wanted ? loop.Volume * GameSettings.Effects : 0f;
                loop.Source.volume = Mathf.MoveTowards(loop.Source.volume, target, Time.unscaledDeltaTime * _fadePerSecond);
                if (!wanted && loop.Source.volume <= 0f) _done.Add(pair.Key);
            }
            foreach (string id in _done)
            {
                Object.Destroy(_loops[id].Source.gameObject);
                _loops.Remove(id);
            }
        }
    }
}
