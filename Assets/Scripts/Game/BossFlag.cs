using UnityEngine;

namespace Assets.Scripts
{
    // 깃대는 손에 고정한다. 천은 깃대 쪽부터 순차적으로 방향을 바꾼다.
    internal sealed class BossFlag : MonoBehaviour
    {
        private const int Panels = 6;
        private const int Vertices = 2 * (Panels + 1);
        private readonly Vector3[] _points = new Vector3[2 * Vertices];
        private Mesh _cloth;

        public void Build(GoodsModel paint)
        {
            GoodsModel.Part(transform, PrimitiveType.Cylinder, new Vector3(0f, 0.135f, 0f),
                new Vector3(0.019f, 0.19f, 0.019f), Vector3.zero, paint.Paint(new Color32(72, 46, 36, 255)));
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint.Paint(new Color32(255, 249, 233, 255));
        }

        private void MakeCloth()
        {
            _cloth = new Mesh { name = "Surrender flag" };
            _cloth.MarkDynamic();
            var triangles = new int[12 * Panels];
            for (int i = 0; i < Panels; i++)
            {
                int j = 2 * i, k = 6 * i;
                triangles[k] = j;
                triangles[k + 1] = triangles[k + 3] = j + 2;
                triangles[k + 2] = triangles[k + 5] = j + 1;
                triangles[k + 4] = j + 3;
            }
            for (int i = 0; i < 6 * Panels; i++)
                triangles[triangles.Length - 1 - i] = triangles[i] + Vertices;
            _cloth.vertices = _points;
            _cloth.triangles = triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _cloth;
        }

        public void Wave(Vector3 hand, float lift, float phase)
        {
            bool visible = lift > 0.01f;
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (!visible) return;
            if (_cloth == null) MakeCloth();
            float angle = -6f + 17f * Mathf.Sin(phase - 0.32f);
            transform.SetLocalPositionAndRotation(hand, Quaternion.Euler(6f, 0f, Mathf.Lerp(-52f, angle, lift)));
            transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, lift * 2.5f);
            for (int i = 0; i <= Panels; i++)
            {
                float u = i / (float)Panels;
                float lag = phase - u * 2.5f;
                float y = 0.14f - u * (0.044f + 0.043f * Mathf.Sin(lag + 0.1f));
                var low = new Vector3(0.254f * u, y, u * 0.034f * Mathf.Cos(lag));
                var high = low + new Vector3(0f, 0.17f, 0.012f * u * Mathf.Sin(lag));
                _points[2 * i] = _points[2 * i + Vertices] = low;
                _points[2 * i + 1] = _points[2 * i + 1 + Vertices] = high;
            }
            _cloth.vertices = _points;
            _cloth.RecalculateNormals();
            _cloth.RecalculateBounds();
        }

        private void OnDestroy() => Destroy(_cloth);
    }
}
