using UnityEngine;

namespace Assets.Scripts
{
    // 해바라기씨 자루의 임시 모양(P-200). 가운데가 원점이고 앞이 z-다. height는 전체 높이다.
    public static class SackModel
    {
        public static float Width(float height) => Mathf.Min(0.95f, 0.22f + height * 0.55f);

        public static void Build(Transform parent, GoodsModel paint, float height)
        {
            var cloth = paint.Paint(new Color32(204, 170, 116, 255));
            var fold = paint.Paint(new Color32(180, 146, 96, 255));
            var rope = paint.Paint(new Color32(196, 62, 54, 255));
            var petal = paint.Paint(new Color32(252, 200, 44, 255));
            var seed = paint.Paint(new Color32(84, 58, 40, 255));
            float wide = Width(height), body = height * 0.84f, low = -height * 0.5f;
            GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(0f, low + body * 0.36f, 0f), new Vector3(wide, body * 0.72f, wide), Vector3.zero, cloth);     // 불룩한 아래
            GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(0f, low + body * 0.6f, 0f), new Vector3(wide * 0.84f, body * 0.8f, wide * 0.84f), Vector3.zero, cloth);
            GoodsModel.Part(parent, PrimitiveType.Cylinder, new Vector3(0f, low + 0.02f, 0f), new Vector3(wide * 0.66f, 0.02f, wide * 0.66f), Vector3.zero, fold);
            GoodsModel.Part(parent, PrimitiveType.Cylinder, new Vector3(0f, low + body * 0.99f, 0f), new Vector3(wide * 0.3f, height * 0.025f, wide * 0.3f), Vector3.zero, rope);
            foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(s * wide * 0.1f, low + height * 0.92f, 0f), new Vector3(wide * 0.26f, height * 0.15f, wide * 0.22f), new Vector3(0f, 0f, s * -24f), fold);
            // 앞면의 해바라기
            var flower = new GameObject("Sunflower").transform;
            flower.SetParent(parent, false);
            flower.localPosition = new Vector3(0f, low + body * 0.42f, -wide * 0.49f);
            float size = Mathf.Min(wide, body) * 0.17f;
            for (int i = 0; i < 8; i++)
            {
                var turn = Quaternion.Euler(0f, 0f, i * 45f);
                GoodsModel.Part(flower, PrimitiveType.Sphere, turn * Vector3.up * size, new Vector3(size * 0.62f, size * 1.1f, size * 0.24f), new Vector3(0f, 0f, i * 45f), petal);
            }
            GoodsModel.Part(flower, PrimitiveType.Sphere, Vector3.back * size * 0.1f, new Vector3(size * 1.2f, size * 1.2f, size * 0.4f), Vector3.zero, seed);
        }
    }
}
