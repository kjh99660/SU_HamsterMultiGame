using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 한 근무지의 모든 햄스터가 같은 FBX와 색상별 재질을 공유한다.
    internal sealed class ChorongAssets
    {
        private const string Folder = "Chorong/";
        private static readonly string[] Motions =
        {
            "Stand", "Stand_Walk", "Stand_Run",
            "Four", "Four_Walk", "Four_Run",
            "Carry", "Carry_Walk", "Carry_Run",
            "Pose_Thumb", "Pose_V", "Pose_Rock"
        };

        public readonly GameObject Model = Resources.Load<GameObject>(Folder + "Chorong");
        public readonly GameObject Paw = Resources.Load<GameObject>(Folder + "Paw");
        public readonly AnimationClip[] Clips = new AnimationClip[Motions.Length];
        private readonly Material _source;
        private readonly Texture2D _stand = Resources.Load<Texture2D>(Folder + "Coat");
        private readonly Texture2D _four = Resources.Load<Texture2D>(Folder + "FourCoat");
        private readonly Texture2D _vest = Resources.Load<Texture2D>(Folder + "Vest");
        private readonly Texture2D _helmet = Resources.Load<Texture2D>(Folder + "SafetyHelmet_BaseColor");
        private readonly Mesh _helmetMesh = Resources.Load<GameObject>(Folder + "SafetyHelmet").GetComponentInChildren<MeshFilter>().sharedMesh;
        private Texture2D _beanie, _beanieMask;
        private Mesh _standBeanie, _fourBeanie;
        private readonly Dictionary<(Texture2D, Color32), Material> _materials = new();
        private readonly List<Texture2D> _tints = new();

        public ChorongAssets(Material source)
        {
            _source = source;
            foreach (var clip in Resources.LoadAll<AnimationClip>(Folder + "Chorong"))
            {
                int index = System.Array.IndexOf(Motions, clip.name);
                if (index >= 0) Clips[index] = clip;
            }
        }

        private readonly Texture2D[,] _patterns = new Texture2D[HamsterStyle.Patterns, 2];

        public Material Coat(Color32 color, bool four, int pattern = 0)
        {
            var basic = four ? _four : _stand;
            if (pattern == 0) return Paint(basic, color);
            // 무늬는 얼굴과 귀, 발까지 완성된 UV 이미지이므로 색상 마스크를 거치지 않는다.
            var map = _patterns[pattern - 1, four ? 1 : 0] ??= Resources.Load<Texture2D>(
                Folder + "Coats/" + (four ? "Four" : "Stand") + pattern.ToString("D2"));
            return Paint(map != null ? map : basic, StyleCatalog.Furs[0]);
        }
        public Material Vest(Color32 color) => Paint(_vest, color);

        // 무채색 명암에 담당 색이나 꾸미기 색을 곱한다. 모자마다 픽셀 복사본을 만들지 않는다.
        public void Helmet(GameObject hat, Color32 color)
        {
            hat.AddComponent<MeshFilter>().sharedMesh = _helmetMesh;
            var renderer = hat.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Paint(_helmet, color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // 두 체형의 UV와 색상 마스크는 같다. 흰 단과 방울에는 색을 입히지 않는다.
        public MeshFilter Beanie(GameObject hat, Color32 color)
        {
            _beanie ??= Resources.Load<Texture2D>(Folder + "Beanie_Stand_BaseColor");
            _beanieMask ??= Resources.Load<Texture2D>(Folder + "Beanie_Stand_TintMask");
            _standBeanie ??= Resources.Load<GameObject>(Folder + "Beanie_Stand").GetComponentInChildren<MeshFilter>().sharedMesh;
            _fourBeanie ??= Resources.Load<GameObject>(Folder + "Beanie_Four").GetComponentInChildren<MeshFilter>().sharedMesh;
            var slot = hat.AddComponent<MeshFilter>();
            var renderer = hat.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Paint(_beanie, color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return slot;
        }

        public Mesh BeanieMesh(bool four) => four ? _fourBeanie : _standBeanie;

        public void SetFaceItem(MeshFilter slot, string item, bool four)
        {
            slot.gameObject.SetActive(item != null);
            if (item == null) return;
            string path = Folder + item;
            var model = Resources.Load<GameObject>(path + (four ? "_Four" : "_Stand"));
            slot.sharedMesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
            slot.GetComponent<MeshRenderer>().sharedMaterial =
                Paint(Resources.Load<Texture2D>(path + "_BaseColor"), StyleCatalog.Furs[0]);
        }

        // 햄저씨는 배색과 소품까지 한 장에 들어 있다. 근무 도우미도 같은 재질을 쓴다.
        public Material BossCoat(bool blowing) => Paint(
            Resources.Load<Texture2D>(Folder + (blowing ? "HamjeossiBlow" : "HamjeossiCoat")), StyleCatalog.Furs[0]);

        private Material Paint(Texture2D atlas, Color32 color)
        {
            var key = (atlas, color);
            if (_materials.TryGetValue(key, out var cached)) return cached;
            var material = new Material(_source) { name = "Chorong " + atlas.name };
            material.SetColor("_BaseColor", atlas == _helmet ? (Color)color : Color.white);
            material.mainTextureScale = Vector2.one;
            material.mainTextureOffset = Vector2.zero;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
            bool vest = atlas == _vest;
            var original = atlas == _beanie ? StyleCatalog.HatColors[4] : vest ? StyleCatalog.Vests[1] : StyleCatalog.Furs[0];
            material.mainTexture = atlas == _helmet || color.Equals(original) ? atlas : Tint(atlas, color, vest);
            _materials.Add(key, material);
            return material;
        }

        // 원화의 명암과 털결을 유지하며 황금색 털 또는 조끼 원단에만 기존 꾸미기 색을 입힌다.
        private Texture2D Tint(Texture2D atlas, Color32 tint, bool vest)
        {
            var pixels = atlas.GetPixels32();
            var knit = atlas == _beanie ? _beanieMask.GetPixels32() : null;
            for (int i = 0; i < pixels.Length; ++i)
            {
                var c = pixels[i];
                // 귀, 눈, 입, 발끝과 반사띠는 채도와 색상이 다르다.
                float mask = knit != null ? knit[i].r / 255f : vest ? Mathf.Clamp01((c.r - c.b - 48) / 65f) :
                    Mathf.Clamp01((c.g - c.b - 15) / 28f) * Mathf.Clamp01((c.r - c.b - 32) / 55f);
                if (mask == 0f) continue;
                float shade = knit != null ? c.b / 226f : vest ? c.r / 255f * (0.7f + 0.3f * c.g / 112f) : c.g / 176f;
                var target = new Color32(Channel(tint.r, shade), Channel(tint.g, shade), Channel(tint.b, shade), 255);
                pixels[i] = Color32.Lerp(c, target, mask);
            }
            var map = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, true)
            {
                name = "Chorong " + atlas.name, wrapMode = TextureWrapMode.Clamp, filterMode = atlas.filterMode
            };
            map.SetPixels32(pixels);
            map.Apply(true, true);
            _tints.Add(map);
            return map;
        }

        private static byte Channel(byte value, float shade) => (byte)Mathf.Min(255f, value * shade);

        public void Dispose()
        {
            foreach (var mat in _materials.Values) Object.Destroy(mat);
            foreach (var texture in _tints) Object.Destroy(texture);
        }
    }
}
