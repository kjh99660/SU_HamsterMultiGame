using UnityEngine;

namespace Assets.Scripts
{
    // 송장 기계의 화면과 자판(P-225). 임시 모양의 인쇄기 위에 덧붙인다(P-200). 원점은 인쇄기의 바닥 가운데이고 앞이 z-다.
    public static class TerminalModel
    {
        public static void Build(Transform printer, GoodsModel paint)
        {
            if (printer == null || printer.Find("Terminal") != null) return;
            var root = new GameObject("Terminal").transform;
            root.SetParent(printer, false);
            var shell = paint.Paint(new Color32(226, 216, 194, 255));
            var glass = paint.Paint(new Color32(28, 58, 46, 255));
            var glow = paint.Paint(new Color32(126, 236, 160, 255));
            var key = paint.Paint(new Color32(250, 246, 234, 255));
            var enter = paint.Paint(new Color32(244, 130, 40, 255));
            GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0f, 1.0f, -0.16f), new Vector3(0.78f, 0.4f, 0.12f), new Vector3(-10f, 0f, 0f), shell);
            var screen = new GameObject("Screen").transform;
            screen.SetParent(root, false);
            screen.localPosition = new Vector3(0f, 1.0f, -0.225f);
            screen.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            GoodsModel.Part(screen, PrimitiveType.Cube, Vector3.zero, new Vector3(0.68f, 0.31f, 0.012f), Vector3.zero, glass);
            float[] wide = { 0.5f, 0.38f, 0.44f, 0.26f };
            for (int i = 0; i < wide.Length; i++) GoodsModel.Part(screen, PrimitiveType.Cube, new Vector3(-0.29f + wide[i] * 0.5f, 0.1f - i * 0.065f, -0.008f), new Vector3(wide[i], 0.022f, 0.004f), Vector3.zero, glow);
            GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.815f, -0.345f), new Vector3(0.74f, 0.03f, 0.2f), new Vector3(-6f, 0f, 0f), shell);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 10; i++)
                    GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(-0.31f + i * 0.066f + row * 0.01f, 0.838f, -0.285f - row * 0.056f), new Vector3(0.05f, 0.016f, 0.042f), Vector3.zero, row == 1 && i == 9 ? enter : key);
        }
    }
}
