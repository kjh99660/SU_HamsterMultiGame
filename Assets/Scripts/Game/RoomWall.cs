using UnityEngine;

namespace Assets.Scripts
{
    // 식당과 사물함 방의 벽 한 장. 높이 4m이고, 아래 1.3m에는 타일을 붙이고 그 위에 나무 띠를 두른다.
    public static class RoomWall
    {
        public const float High = 4f, Tile = 1.3f;

        // bottom: 벽의 아래쪽 높이. 0보다 크면 문 위의 벽이다.
        public static void Build(Transform root, float x0, float z0, float x1, float z1, float bottom, Material upper, Material tile, Material line, Material trim)
        {
            Vector3 at = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), size = new Vector3(x1 - x0, 0f, z1 - z0);
            var go = new GameObject("Wall");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at + Vector3.up * (bottom + High) * 0.5f;
            go.AddComponent<BoxCollider>().size = size + Vector3.up * (High - bottom);
            float from = Mathf.Max(bottom, Tile);
            Part(root, at + Vector3.up * (from + High) * 0.5f, size + Vector3.up * (High - from), upper);
            if (bottom >= Tile) return;
            bool along = size.x > size.z;
            Part(root, at + Vector3.up * Tile * 0.5f, size + Vector3.up * Tile, tile);
            Part(root, at + Vector3.up * Tile, along ? new Vector3(size.x, 0.06f, size.z + 0.04f) : new Vector3(size.x + 0.04f, 0.06f, size.z), trim);
            // 타일의 줄눈
            var row = along ? new Vector3(size.x, 0.018f, size.z + 0.012f) : new Vector3(size.x + 0.012f, 0.018f, size.z);
            for (int i = 1; i < 4; i++) Part(root, at + Vector3.up * (i * Tile / 4f), row, line);
            float length = along ? size.x : size.z;
            int count = Mathf.FloorToInt(length / 0.5f);
            for (int i = 1; i < count; i++)
            {
                float off = -length * 0.5f + i * length / count;
                Part(root, at + (along ? new Vector3(off, 0f, 0f) : new Vector3(0f, 0f, off)) + Vector3.up * Tile * 0.5f, along ? new Vector3(0.018f, Tile, size.z + 0.012f) : new Vector3(size.x + 0.012f, Tile, 0.018f), line);
            }
        }

        private static void Part(Transform root, Vector3 at, Vector3 size, Material material) => GoodsModel.Part(root, PrimitiveType.Cube, at, size, Vector3.zero, material);
    }
}
