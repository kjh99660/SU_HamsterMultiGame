using UnityEngine;

namespace Assets.Scripts
{
    // 점심 식판의 임시 모양(P-200). 폭 0.44m. 바닥이 y 0이다. 밥, 국, 반찬 세 가지와 숟가락.
    public static class TrayModel
    {
        public static void Build(Transform root, GoodsModel paint, MealState meal)
        {
            var steel = paint.Paint(new Color32(188, 198, 204, 255));
            var rim = paint.Paint(new Color32(222, 230, 234, 255));
            GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.012f, 0f), new Vector3(0.44f, 0.024f, 0.32f), Vector3.zero, steel);
            foreach (float s in new[] { -1f, 1f })
            {
                GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(s * 0.215f, 0.028f, 0f), new Vector3(0.016f, 0.03f, 0.32f), Vector3.zero, rim);
                GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.028f, s * 0.152f), new Vector3(0.44f, 0.03f, 0.016f), Vector3.zero, rim);
            }
            GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.028f, 0.01f), new Vector3(0.42f, 0.022f, 0.012f), Vector3.zero, rim);
            foreach (float x in new[] { -0.07f, 0.07f }) GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(x, 0.028f, 0.08f), new Vector3(0.012f, 0.022f, 0.14f), Vector3.zero, rim);
            if (meal == MealState.Empty) return;
            var rice = paint.Paint(new Color32(252, 249, 238, 255));
            var soup = paint.Paint(new Color32(206, 128, 56, 255));
            var red = paint.Paint(new Color32(214, 66, 44, 255));
            var green = paint.Paint(new Color32(86, 158, 72, 255));
            var yellow = paint.Paint(new Color32(250, 206, 84, 255));
            if (meal == MealState.Spilled)
            {
                // 둘레로 흩어진 음식
                Material[] mess = { rice, soup, red, green, yellow };
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 2.4f, r = 0.12f + Mathf.Sqrt(i) * 0.09f, size = 0.05f + i % 3 * 0.025f;
                    GoodsModel.Part(root, PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * r, 0.012f, Mathf.Cos(a) * r), new Vector3(size * 1.6f, size * 0.4f, size * 1.4f), new Vector3(0f, i * 50f, 0f), mess[i % mess.Length]);
                }
                GoodsModel.Part(root, PrimitiveType.Cylinder, new Vector3(0.16f, 0.004f, -0.2f), new Vector3(0.42f, 0.004f, 0.3f), Vector3.zero, soup);
                return;
            }
            GoodsModel.Part(root, PrimitiveType.Sphere, new Vector3(-0.11f, 0.045f, -0.07f), new Vector3(0.17f, 0.12f, 0.13f), Vector3.zero, rice);
            GoodsModel.Part(root, PrimitiveType.Cylinder, new Vector3(0.11f, 0.05f, -0.07f), new Vector3(0.15f, 0.03f, 0.13f), Vector3.zero, rim);
            GoodsModel.Part(root, PrimitiveType.Cylinder, new Vector3(0.11f, 0.074f, -0.07f), new Vector3(0.13f, 0.008f, 0.11f), Vector3.zero, soup);
            for (int i = 0; i < 3; i++) GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0.09f + i * 0.03f, 0.084f, -0.09f + i % 2 * 0.04f), new Vector3(0.026f, 0.014f, 0.026f), new Vector3(0f, i * 30f, 0f), rice);
            for (int i = 0; i < 4; i++) GoodsModel.Part(root, PrimitiveType.Sphere, new Vector3(-0.17f + i % 2 * 0.055f, 0.045f, 0.055f + i / 2 * 0.05f), new Vector3(0.065f, 0.05f, 0.055f), Vector3.zero, red);
            for (int i = 0; i < 3; i++) GoodsModel.Part(root, PrimitiveType.Capsule, new Vector3(-0.03f + i * 0.03f, 0.042f, 0.08f), new Vector3(0.025f, 0.045f, 0.025f), new Vector3(80f, i * 25f, 0f), green);
            GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0.14f, 0.045f, 0.08f), new Vector3(0.1f, 0.045f, 0.07f), new Vector3(0f, 12f, 0f), yellow);
        }
    }
}
