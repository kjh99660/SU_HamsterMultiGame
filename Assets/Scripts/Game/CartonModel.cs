using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts
{
    // 골판지 상자의 모습. 맵에 있는 아트의 상자를 베껴 크기와 색을 바꾼다. 우리 상자, 다른 센터 상자, 트럭 안쪽의 더미(FreightPile)가 함께 쓴다.
    public sealed class CartonModel
    {
        public const int Foreign = 3;      // 다른 센터 상자의 색 번호. 0은 아트의 색 그대로다
        private static readonly Color[] _tones = { Color.white, new Color(0.88f, 0.84f, 0.8f), new Color(1f, 0.93f, 0.82f), new Color(0.72f, 0.66f, 0.62f), new Color(0.8f, 0.74f, 0.66f) };
        private static readonly Color32[] _plain = { new Color32(190, 146, 92, 255), new Color32(172, 130, 82, 255), new Color32(204, 162, 108, 255), new Color32(146, 106, 68, 255), new Color32(160, 120, 76, 255) };
        private static readonly Vector3 _size = new Vector3(0.6f, 0.453f, 0.454f);   // 아트의 상자. 바닥 가운데가 원점이다
        public static int Tones => _tones.Length;

        private readonly Transform _source;
        private readonly GoodsModel _paint;
        private readonly Dictionary<Material, Material[]> _tinted = new Dictionary<Material, Material[]>();

        public CartonModel(Transform source, GoodsModel paint)
        {
            _source = source;
            _paint = paint;
        }

        // at: 상자의 가운데. size: 가로, 높이, 깊이
        public Transform Build(Transform parent, Vector3 at, Vector3 size, float yaw, int tone)
        {
            if (_source == null) return GoodsModel.Part(parent, PrimitiveType.Cube, at, size, new Vector3(0f, yaw, 0f), _paint.Paint(_plain[tone]));
            var box = Object.Instantiate(_source.gameObject, parent);
            foreach (var rigid in box.GetComponentsInChildren<Rigidbody>())
            {
                rigid.isKinematic = true;
                Object.Destroy(rigid);
            }
            foreach (var collider in box.GetComponentsInChildren<Collider>())
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            if (tone > 0)
                foreach (var renderer in box.GetComponentsInChildren<MeshRenderer>())
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = Tint(materials[i], tone);
                    renderer.sharedMaterials = materials;
                }
            var t = box.transform;
            t.localPosition = at + Vector3.down * (size.y * 0.5f);
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale = new Vector3(size.x / _size.x, size.y / _size.y, size.z / _size.z);
            return t;
        }

        // 다른 센터 상자의 파란 끈. 멀리서도 우리 상자와 구분된다.
        public void Straps(Transform parent, float size)
        {
            var blue = _paint.Paint(new Color32(48, 98, 196, 255));
            float over = size + 0.016f;
            GoodsModel.Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(0.09f, over, over), Vector3.zero, blue);
            GoodsModel.Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(over, over, 0.09f), Vector3.zero, blue);
            GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(0f, size * 0.5f + 0.012f, 0f), new Vector3(0.24f, 0.014f, 0.24f), Vector3.zero, _paint.Paint(new Color32(244, 240, 226, 255)));
        }

        private Material Tint(Material source, int tone)
        {
            if (source == null || !source.HasProperty("_BaseColor")) return source;
            if (!_tinted.TryGetValue(source, out var set)) _tinted[source] = set = new Material[_tones.Length];
            if (set[tone] != null) return set[tone];
            var copy = new Material(source) { name = source.name + " tone" };
            copy.SetColor("_BaseColor", source.GetColor("_BaseColor") * _tones[tone]);
            return set[tone] = copy;
        }

        public static void NoShadow(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Dispose()
        {
            foreach (var set in _tinted.Values) foreach (var material in set) if (material != null) Object.Destroy(material);
            _tinted.Clear();
        }
    }
}
