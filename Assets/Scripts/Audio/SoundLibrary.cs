using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Assets.Scripts
{
    // 소리 파일과 값을 찾아 준다. 파일은 Resources/Sounds/<이름> 또는 <이름>_1, _2…이고, 값은 Resources/Sounds/Sounds.csv다.
    // 같은 이름의 파일로 덮어쓰면 코드를 고치지 않고 소리가 바뀐다. 파일이 없으면 그 소리만 나지 않는다.
    public static class SoundLibrary
    {
        private const string _folder = "Sounds/";
        private const int _maxVariants = 8;

        private static readonly Dictionary<string, AudioClip[]> _clips = new Dictionary<string, AudioClip[]>();
        private static Dictionary<string, SoundDef> _defs;

        public static SoundDef Def(string key)
        {
            if (_defs == null) _defs = Read();
            if (_defs.TryGetValue(key, out var def)) return def;
            def = new SoundDef { Key = key };
            _defs[key] = def;
            return def;
        }

        public static AudioClip[] Clips(string key)
        {
            if (_clips.TryGetValue(key, out var clips)) return clips;
            var found = new List<AudioClip>();
            var one = Resources.Load<AudioClip>(_folder + key);
            if (one != null) found.Add(one);
            for (int i = 1; i <= _maxVariants; i++)
            {
                var clip = Resources.Load<AudioClip>(_folder + key + "_" + i);
                if (clip == null) break;
                found.Add(clip);
            }
            clips = found.ToArray();
            if (clips.Length == 0) Debug.LogWarning("소리 파일이 없다: " + key);
            _clips[key] = clips;
            return clips;
        }

        // 여러 개면 바로 앞에 튼 것을 피해 고른다.
        public static AudioClip Pick(SoundDef def)
        {
            var clips = Clips(def.Key);
            if (clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            int next = Random.Range(0, clips.Length - 1);
            if (next >= def.Variant && def.Variant >= 0) next++;
            def.Variant = next;
            return clips[next];
        }

        // 판을 새로 시작할 때 부른다. 다시 틀 때까지의 시간을 지운다.
        public static void Reset()
        {
            if (_defs == null) return;
            foreach (var def in _defs.Values) def.Last = -100f;
        }

        private static Dictionary<string, SoundDef> Read()
        {
            var defs = new Dictionary<string, SoundDef>();
            var sheet = Resources.Load<TextAsset>(_folder + "Sounds");
            if (sheet == null) return defs;
            var lines = sheet.text.Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                var cells = lines[i].Trim().Split(',');
                if (cells.Length < 6 || cells[0].Length == 0) continue;
                defs[cells[0]] = new SoundDef { Key = cells[0], Volume = Number(cells[1], 0.7f), Reach = Number(cells[2], 20f), Pitch = Number(cells[3], 1f), Jitter = Number(cells[4], 0.05f), Gap = Number(cells[5], 0.04f) };
            }
            return defs;
        }

        private static float Number(string text, float other) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : other;
    }
}
