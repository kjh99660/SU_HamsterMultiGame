using UnityEngine;

namespace Assets.Scripts
{
    // 빠루와 사물함에서 나오는 것의 임시 모양과 이름(P-200). 모델이 오면 이 파일만 바꾼다.
    public static class LootModel
    {
        public static string Name(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Sneakers: return "운동화";
                case LootKind.Sock: return "구멍 난 양말";
                case LootKind.Photo: return "가족사진";
                case LootKind.Resignation: return "사직서";
                case LootKind.Shampoo: return "탈모 샴푸";
                case LootKind.Seed: return "커다란 해바라기씨";
                default: return "말라비틀어진 당근";
            }
        }

        // 빠루. 길이 0.8m, 긴 쪽이 z다. 굽은 끝이 z+다.
        public static void Crowbar(Transform parent, GoodsModel paint)
        {
            var red = paint.Paint(new Color32(206, 44, 40, 255));
            var steel = paint.Paint(new Color32(188, 194, 200, 255));
            GoodsModel.Part(parent, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.02f), new Vector3(0.05f, 0.32f, 0.05f), new Vector3(90f, 0f, 0f), red);
            GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(0f, 0.012f, -0.37f), new Vector3(0.06f, 0.022f, 0.12f), new Vector3(-10f, 0f, 0f), steel);
            GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0f, 0.02f, 0.325f), new Vector3(0.052f, 0.055f, 0.052f), new Vector3(60f, 0f, 0f), red);
            GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0f, 0.07f, 0.355f), new Vector3(0.052f, 0.05f, 0.052f), new Vector3(8f, 0f, 0f), red);
            GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0f, 0.115f, 0.33f), new Vector3(0.05f, 0.045f, 0.05f), new Vector3(-55f, 0f, 0f), red);
            foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(s * 0.016f, 0.118f, 0.27f), new Vector3(0.022f, 0.02f, 0.09f), new Vector3(18f, s * 6f, 0f), steel);
        }

        // 가운데가 원점이고 앞이 z+다.
        public static void Build(LootKind kind, Transform parent, GoodsModel paint)
        {
            var cream = paint.Paint(new Color32(250, 246, 232, 255));
            var ink = paint.Paint(new Color32(52, 48, 50, 255));
            switch (kind)
            {
                case LootKind.Sneakers:
                    foreach (float s in new[] { -1f, 1f }) Shoe(parent, new Vector3(s * 0.1f, -0.03f, 0f), paint);
                    break;
                case LootKind.Sock:
                    var wool = paint.Paint(new Color32(150, 164, 178, 255));
                    GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0f, 0.05f, -0.07f), new Vector3(0.13f, 0.13f, 0.12f), Vector3.zero, wool);
                    GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0f, -0.055f, 0.03f), new Vector3(0.13f, 0.13f, 0.11f), new Vector3(84f, 0f, 0f), wool);
                    GoodsModel.Part(parent, PrimitiveType.Cylinder, new Vector3(0f, 0.15f, -0.07f), new Vector3(0.135f, 0.022f, 0.125f), Vector3.zero, paint.Paint(new Color32(214, 74, 70, 255)));
                    GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(0.03f, -0.035f, 0.135f), new Vector3(0.06f, 0.05f, 0.045f), Vector3.zero, ink);   // 구멍
                    GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(-0.03f, -0.005f, 0.05f), new Vector3(0.05f, 0.03f, 0.05f), Vector3.zero, ink);
                    break;
                case LootKind.Photo:
                    GoodsModel.Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(0.3f, 0.24f, 0.025f), Vector3.zero, paint.Paint(new Color32(150, 98, 54, 255)));
                    GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.25f, 0.19f, 0.012f), Vector3.zero, paint.Paint(new Color32(168, 214, 232, 255)));
                    // 햄스터 가족 셋
                    Face(parent, -0.07f, -0.02f, 0.085f, new Color32(226, 162, 92, 255), paint);
                    Face(parent, 0.065f, -0.02f, 0.08f, new Color32(240, 214, 170, 255), paint);
                    Face(parent, 0f, -0.055f, 0.055f, new Color32(196, 188, 178, 255), paint);
                    break;
                case LootKind.Resignation:
                    GoodsModel.Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(0.17f, 0.3f, 0.014f), Vector3.zero, cream);
                    GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(0f, 0.115f, 0.008f), new Vector3(0.17f, 0.012f, 0.004f), Vector3.zero, ink);
                    foreach (float y in new[] { 0.06f, 0.005f, -0.05f })   // 세로로 쓴 세 글자
                    {
                        GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(0.012f, y, 0.008f), new Vector3(0.012f, 0.042f, 0.004f), Vector3.zero, ink);
                        GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(-0.012f, y + 0.008f, 0.008f), new Vector3(0.036f, 0.01f, 0.004f), new Vector3(0f, 0f, 30f), ink);
                    }
                    GoodsModel.Part(parent, PrimitiveType.Cylinder, new Vector3(-0.045f, -0.11f, 0.008f), new Vector3(0.035f, 0.003f, 0.035f), new Vector3(90f, 0f, 0f), paint.Paint(new Color32(214, 52, 48, 255)));
                    break;
                case LootKind.Shampoo:
                    var green = paint.Paint(new Color32(60, 146, 112, 255));
                    GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0f, -0.03f, 0f), new Vector3(0.17f, 0.14f, 0.12f), Vector3.zero, green);
                    GoodsModel.Part(parent, PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.05f, 0.03f, 0.05f), Vector3.zero, cream);
                    GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(0f, 0.155f, 0.025f), new Vector3(0.05f, 0.022f, 0.1f), Vector3.zero, cream);
                    GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(0f, -0.03f, 0.045f), new Vector3(0.11f, 0.13f, 0.04f), Vector3.zero, cream);
                    GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(0f, -0.035f, 0.06f), new Vector3(0.07f, 0.07f, 0.03f), Vector3.zero, paint.Paint(new Color32(240, 196, 160, 255)));   // 맨머리 그림
                    break;
                case LootKind.Seed:   // 높이 0.3m. 뾰족한 끝이 위다
                    var shell = paint.Paint(new Color32(58, 50, 52, 255));
                    GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(0f, -0.035f, 0f), new Vector3(0.2f, 0.23f, 0.12f), Vector3.zero, shell);
                    GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(0f, 0.045f, 0f), new Vector3(0.12f, 0.21f, 0.085f), Vector3.zero, shell);
                    foreach (float s in new[] { -1f, 0f, 1f })   // 앞뒤의 흰 줄무늬
                        foreach (float z in new[] { -1f, 1f })
                            GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(s * 0.045f, -0.015f, z * (s == 0f ? 0.045f : 0.038f)), new Vector3(0.018f, s == 0f ? 0.22f : 0.17f, 0.036f), new Vector3(0f, 0f, s * 12f), cream);
                    break;
                default:
                    var dry = paint.Paint(new Color32(150, 84, 44, 255));
                    GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(-0.05f, 0f, 0f), new Vector3(0.075f, 0.11f, 0.07f), new Vector3(0f, 0f, 76f), dry);
                    GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0.09f, 0.01f, 0f), new Vector3(0.06f, 0.08f, 0.055f), new Vector3(0f, 0f, 112f), dry);
                    GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(-0.17f, -0.035f, 0f), new Vector3(0.035f, 0.05f, 0.035f), new Vector3(0f, 0f, 62f), dry);
                    var stem = paint.Paint(new Color32(120, 112, 62, 255));
                    GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0.18f, 0.02f, 0f), new Vector3(0.025f, 0.05f, 0.025f), new Vector3(0f, 0f, 60f), stem);
                    GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(0.18f, -0.03f, 0.02f), new Vector3(0.022f, 0.045f, 0.022f), new Vector3(0f, 0f, 130f), stem);
                    break;
            }
        }

        // 바닥에 떨어져 있을 때 눕는 방향과 가운데의 높이
        public static Quaternion Lie(LootKind kind, float yaw, out float height)
        {
            switch (kind)
            {
                case LootKind.Photo:
                case LootKind.Resignation:
                    height = 0.02f;
                    return Quaternion.Euler(-90f, yaw, 0f);
                case LootKind.Shampoo:
                    height = 0.07f;
                    return Quaternion.Euler(0f, yaw, 90f);
                case LootKind.Seed:
                    height = 0.06f;
                    return Quaternion.Euler(90f, yaw, 0f);
                case LootKind.DryCarrot:
                    height = 0.06f;
                    return Quaternion.Euler(0f, yaw, 0f);
                default:
                    height = 0.12f;
                    return Quaternion.Euler(0f, yaw, 0f);
            }
        }

        // 운동화 한 짝. 앞이 z+다. 신은 햄스터의 발에도 쓴다.
        public static void Shoe(Transform parent, Vector3 at, GoodsModel paint)
        {
            var red = paint.Paint(new Color32(236, 58, 64, 255));
            var white = paint.Paint(new Color32(252, 252, 250, 255));
            GoodsModel.Part(parent, PrimitiveType.Cube, at + new Vector3(0f, -0.045f, 0.01f), new Vector3(0.15f, 0.035f, 0.29f), Vector3.zero, white);
            GoodsModel.Part(parent, PrimitiveType.Sphere, at + new Vector3(0f, -0.01f, 0.06f), new Vector3(0.155f, 0.11f, 0.2f), Vector3.zero, red);
            GoodsModel.Part(parent, PrimitiveType.Sphere, at + new Vector3(0f, 0.02f, -0.06f), new Vector3(0.15f, 0.16f, 0.17f), Vector3.zero, red);
            foreach (float z in new[] { 0.03f, 0.07f }) GoodsModel.Part(parent, PrimitiveType.Cube, at + new Vector3(0f, 0.04f, z), new Vector3(0.085f, 0.014f, 0.02f), new Vector3(16f, 0f, 0f), white);
            foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(parent, PrimitiveType.Cube, at + new Vector3(s * 0.076f, 0.005f, 0.01f), new Vector3(0.012f, 0.024f, 0.13f), new Vector3(-24f, 0f, 0f), white);
        }

        private static void Face(Transform parent, float x, float y, float size, Color32 fur, GoodsModel paint)
        {
            var coat = paint.Paint(fur);
            var ink = paint.Paint(new Color32(52, 48, 50, 255));
            GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(x, y, 0.02f), new Vector3(size, size, 0.02f), Vector3.zero, coat);
            foreach (float s in new[] { -1f, 1f })
            {
                GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(x + s * size * 0.38f, y + size * 0.42f, 0.02f), new Vector3(size * 0.34f, size * 0.34f, 0.014f), Vector3.zero, coat);
                GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(x + s * size * 0.2f, y + size * 0.08f, 0.03f), new Vector3(size * 0.13f, size * 0.16f, 0.01f), Vector3.zero, ink);
            }
        }
    }
}
