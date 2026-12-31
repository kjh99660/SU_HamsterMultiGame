using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts
{
    // 송장을 붙인 상자, 다른 센터 상자, 트럭 안쪽의 더미(FreightPile)가 함께 쓴다.
    public sealed class CartonModel
    {
        public const int Foreign = 3;      // 다른 센터 상자의 색 번호. 0은 아트의 색 그대로다
        private static readonly Color[] _tones = { Color.white, new Color(0.88f, 0.84f, 0.8f), new Color(1f, 0.93f, 0.82f), new Color(0.72f, 0.66f, 0.62f), new Color(0.8f, 0.74f, 0.66f) };
        // 두 FBX의 바닥은 같고, 열린 쪽은 날개 끝까지 높이를 잰다. 원점은 바닥 가운데다.
        private const float Width = 0.7f, Depth = 0.524314f, ClosedHeight = 0.424941f, OpenHeight = 0.636413f;
        public static int Tones => _tones.Length;

        private readonly GoodsModel _paint;

        public CartonModel(GoodsModel paint)
        {
            _paint = paint;
        }

        public static void Open(Transform parent, GoodsModel paint)
        {
            var box = paint.PackingModel(parent, "OpenBox", Color.white);
            box.localPosition = Vector3.down * WorkMap.BoxHalf;
            box.localScale = new Vector3(WorkMap.BoxSize / Width, WorkMap.BoxSize / OpenHeight, WorkMap.BoxSize / Depth);
        }

        // at: 상자의 가운데. size: 가로, 높이, 깊이
        public Transform Build(Transform parent, Vector3 at, Vector3 size, float yaw, int tone)
        {
            var t = _paint.PackingModel(parent, "ClosedBox", _tones[tone]);
            t.localPosition = at + Vector3.down * (size.y * 0.5f);
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale = new Vector3(size.x / Width, size.y / ClosedHeight, size.z / Depth);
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

        public static void NoShadow(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
