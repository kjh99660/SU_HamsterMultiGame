using UnityEngine;

namespace Assets.Scripts
{
    // 막대 일곱 개로 만든 숫자(0~9). 저해상도 화면에서도 읽히고 벽 뒤에서 비치지 않는다. 앞면은 z-를 본다.
    public static class SegmentDigit
    {
        // 위, 오른쪽 위, 오른쪽 아래, 아래, 왼쪽 아래, 왼쪽 위, 가운데
        private static readonly string[] _on = { "1111110", "0110000", "1101101", "1111001", "0110011", "1011011", "1011111", "1110000", "1111111", "1111011" };
        private static readonly Vector2[] _at = { new Vector2(0f, 0.42f), new Vector2(0.25f, 0.21f), new Vector2(0.25f, -0.21f), new Vector2(0f, -0.42f), new Vector2(-0.25f, -0.21f), new Vector2(-0.25f, 0.21f), Vector2.zero };

        public static void Build(Transform parent, int number, Vector3 at, float height, Material material)
        {
            if (number < 0 || number > 9) return;
            var root = new GameObject("Digit " + number).transform;
            root.SetParent(parent, false);
            root.localPosition = at;
            root.localScale = Vector3.one * height;
            float shift = number == 1 ? -0.25f : 0f;
            for (int i = 0; i < _at.Length; i++)
            {
                if (_on[number][i] != '1') continue;
                bool flat = i == 0 || i == 3 || i == 6;
                GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(_at[i].x + shift, _at[i].y, 0f), flat ? new Vector3(0.64f, 0.16f, 0.04f) : new Vector3(0.16f, 0.52f, 0.04f), Vector3.zero, material);
            }
        }
    }
}
