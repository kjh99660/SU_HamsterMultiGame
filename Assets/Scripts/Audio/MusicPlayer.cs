using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 배경 음악(P-188). 때가 바뀌면 1초에 걸쳐 다음 곡으로 넘어간다. 크기는 설정의 배경 음악을 따른다.
    // 한 때에 곡이 여러 개면(Music_Work_1, _2) 45초쯤 되풀이한 뒤 곡의 끝에서 다음 곡으로 넘어간다.
    public sealed class MusicPlayer
    {
        private const float _fade = 1f, _stay = 45f;

        private sealed class Track
        {
            public AudioSource Source;
            public float Level;       // 0~1
        }

        private readonly Transform _root;
        private readonly Dictionary<AudioClip, Track> _tracks = new Dictionary<AudioClip, Track>();
        private string _key;
        private int _index;
        private float _left;          // 이 곡을 더 틀 초
        private Track _now;

        public MusicPlayer(Transform parent)
        {
            _root = new GameObject("Music").transform;
            _root.SetParent(parent, false);
        }

        // key가 null이면 조용해진다.
        public void Want(string key)
        {
            if (key == _key) return;
            _key = key;
            _index = 0;
            Begin();
        }

        private void Begin()
        {
            _now = null;
            var clips = _key != null ? SoundLibrary.Clips(_key) : null;
            if (clips == null || clips.Length == 0) return;
            var clip = clips[_index % clips.Length];
            if (!_tracks.TryGetValue(clip, out var track))
            {
                var source = new GameObject(clip.name).AddComponent<AudioSource>();
                source.transform.SetParent(_root, false);
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.priority = 0;
                source.clip = clip;
                track = new Track { Source = source };
                _tracks[clip] = track;
            }
            if (!track.Source.isPlaying)
            {
                track.Level = 0f;
                track.Source.volume = 0f;
                track.Source.Play();
            }
            _now = track;
            float length = Mathf.Max(1f, clip.length);
            _left = clips.Length > 1 ? Mathf.Ceil(_stay / length) * length - _fade : float.PositiveInfinity;
        }

        public void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            _left -= dt;
            if (_now != null && _left <= 0f)
            {
                _index++;
                Begin();
            }
            float loud = _key != null ? SoundLibrary.Def(_key).Volume : 1f;
            foreach (var track in _tracks.Values)
            {
                if (!track.Source.isPlaying) continue;
                track.Level = Mathf.MoveTowards(track.Level, track == _now ? 1f : 0f, dt / _fade);
                track.Source.volume = track.Level * loud * GameSettings.Music;
                if (track != _now && track.Level <= 0f) track.Source.Stop();
            }
        }
    }
}
