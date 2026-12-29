using UnityEngine;

namespace Assets.Scripts
{
    // 물건 일곱 가지의 평면 그림. 송장 입력 창에서 끌어다 놓는다(P-229). UiKit의 동그라미와 둥근 네모로 그린다.
    public static class GoodsIcon
    {
        // parent의 가운데에 size 크기로 그린다.
        public static RectTransform Build(Transform parent, GoodsKind kind, float size)
        {
            var root = UiKit.Box(parent, "Goods " + kind, Vector2.one * 0.5f, Vector2.zero, Vector2.one * size);
            float u = size / 100f;
            var main = (Color)GoodsModel.Tint(kind);
            var green = (Color)new Color32(74, 150, 62, 255);
            var dark = Color.Lerp(main, Color.black, 0.22f);
            switch (kind)
            {
                case GoodsKind.Carrot:
                    for (int i = -1; i <= 1; i++) Dot(root, u, 27f + i * 4f, 30f + i * 9f - Mathf.Abs(i) * 2f, 11f, 32f, green, UiKit.Circle, -45f + i * 32f);
                    for (int i = 0; i < 6; i++) Dot(root, u, 17f - i * 9.5f, 16f - i * 10.5f, 36f - i * 5f, 36f - i * 5f, main, UiKit.Circle);
                    foreach (float x in new[] { 12f, -6f, -20f }) Dot(root, u, x + 4f, x - 1f, 15f, 3f, dark, null, -40f);
                    break;
                case GoodsKind.Cheese:
                    Dot(root, u, 0f, -6f, 88f, 48f, main, UiKit.Round);
                    Dot(root, u, 0f, 20f, 88f, 12f, Color.Lerp(main, Color.white, 0.45f), UiKit.Round);
                    Dot(root, u, -20f, -4f, 20f, 20f, dark, UiKit.Circle);
                    Dot(root, u, 16f, -14f, 15f, 15f, dark, UiKit.Circle);
                    Dot(root, u, 30f, 4f, 10f, 10f, dark, UiKit.Circle);
                    break;
                case GoodsKind.Acorn:
                    Dot(root, u, 0f, -10f, 54f, 66f, main, UiKit.Circle);
                    Dot(root, u, 0f, 20f, 68f, 34f, new Color32(92, 58, 34, 255), UiKit.Circle);
                    Dot(root, u, 0f, 40f, 8f, 16f, new Color32(92, 58, 34, 255), UiKit.Round);
                    Dot(root, u, -12f, -10f, 8f, 22f, new Color(1f, 1f, 1f, 0.35f), UiKit.Circle);
                    break;
                case GoodsKind.Grape:
                    Dot(root, u, 0f, 40f, 6f, 18f, green, null);
                    Dot(root, u, 14f, 38f, 26f, 14f, green, UiKit.Circle, 20f);
                    for (int row = 0; row < 4; row++)
                        for (int i = 0; i < 4 - row; i++)
                        {
                            float x = (i - (3 - row) * 0.5f) * 20f, y = 20f - row * 17f;
                            Dot(root, u, x, y, 24f, 24f, row % 2 == i % 2 ? main : dark, UiKit.Circle);
                            Dot(root, u, x - 4f, y + 4f, 6f, 6f, new Color(1f, 1f, 1f, 0.45f), UiKit.Circle);
                        }
                    break;
                case GoodsKind.Milk:
                    Dot(root, u, 0f, 26f, 38f, 38f, new Color32(52, 104, 190, 255), null, 45f);
                    Dot(root, u, 0f, 42f, 52f, 9f, new Color32(38, 80, 156, 255), null);
                    Dot(root, u, 0f, -12f, 54f, 66f, new Color32(214, 222, 230, 255), null);
                    Dot(root, u, 0f, -12f, 50f, 62f, main, null);
                    Dot(root, u, 0f, -14f, 50f, 20f, new Color32(52, 104, 190, 255), null);
                    break;
                case GoodsKind.WaterBottle:
                    Dot(root, u, 0f, 40f, 24f, 12f, new Color32(150, 160, 168, 255), UiKit.Round);
                    Dot(root, u, 0f, 28f, 16f, 14f, new Color32(196, 204, 210, 255), null);
                    Dot(root, u, 0f, -10f, 44f, 72f, main, UiKit.Round);
                    Dot(root, u, 0f, -22f, 44f, 14f, Color.white, null);
                    Dot(root, u, -13f, -6f, 6f, 46f, new Color(1f, 1f, 1f, 0.5f), UiKit.Round);
                    break;
                default:   // 톱밥
                    Dot(root, u, 0f, -12f, 78f, 62f, main, UiKit.Round);
                    Dot(root, u, 0f, 24f, 34f, 22f, main, UiKit.Round);
                    Dot(root, u, 0f, 18f, 42f, 9f, new Color32(176, 60, 52, 255), UiKit.Round);
                    for (int i = 0; i < 9; i++) Dot(root, u, -26f + i % 3 * 26f, -30f + i / 3 * 16f, 13f, 5f, dark, UiKit.Round, i * 47f);
                    break;
            }
            return root;
        }

        private static void Dot(Transform parent, float u, float x, float y, float wide, float high, Color color, Sprite sprite, float turn = 0f)
        {
            var rect = UiKit.Box(parent, "Part", Vector2.one * 0.5f, new Vector2(x, y) * u, new Vector2(wide, high) * u);
            rect.localRotation = Quaternion.Euler(0f, 0f, turn);
            var image = UiKit.Paint(rect, color, sprite);
            image.pixelsPerUnitMultiplier = 1.6f;   // 작은 그림에서도 모서리가 뭉개지지 않는다
        }
    }
}
