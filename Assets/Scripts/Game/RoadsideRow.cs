using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 정류장 옆 길가의 나무와 덤불 한 줄. 가지가 버스 길 안까지 뻗어 있어서, 인트로의 버스가 지나가는 동안 길 바깥으로 밀어 둔다.
    // 아트의 풍경은 나무가 큰 메시 하나로 합쳐져 있다. 그래서 메시를 복사해 그 줄의 점만 옮긴 것으로 잠깐 바꿔 끼우고, Restore가 원래 메시로 돌린다. 아트 파일은 바뀌지 않는다.
    public sealed class RoadsideRow
    {
        private const float _from = 5.2f, _to = 22f;          // 버스가 서는 곳에서 이 거리(x, m) 사이의 줄
        private const float _near = -1f, _far = 4.5f;         // 버스 가운데에서 이 거리(z, m) 사이에 있는 점
        private const float _edge = 1.9f;                     // 버스 가운데에서 거울 끝까지 1.8m다. 그 바깥으로 민다
        private const float _slim = 0.55f;                    // 화단 밖으로 많이 나가지 않게 두께를 줄인다
        private static readonly string[] _names = { "Hedges and verges", "Northeast" };

        private sealed class Swap
        {
            public MeshFilter Filter;
            public Mesh Original, Moved;
        }

        private readonly List<Swap> _swaps = new List<Swap>();

        // stop: 버스가 서는 자리
        public RoadsideRow(Vector3 stop)
        {
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (System.Array.IndexOf(_names, filter.name) < 0) continue;
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var place = filter.transform;
                var points = mesh.vertices;
                float least = float.MaxValue;
                var row = new List<int>();
                for (int i = 0; i < points.Length; i++)
                {
                    var at = place.TransformPoint(points[i]) - stop;
                    if (at.x < _from || at.x > _to || at.z < _near || at.z > _far) continue;
                    row.Add(i);
                    least = Mathf.Min(least, at.z);
                }
                if (row.Count == 0 || least >= _edge) continue;   // 이미 길 밖에 있다
                foreach (int i in row)
                {
                    var at = place.TransformPoint(points[i]);
                    at.z = stop.z + _edge + (at.z - stop.z - least) * _slim;
                    points[i] = place.InverseTransformPoint(at);
                }
                var moved = Object.Instantiate(mesh);
                moved.name = mesh.name + " (intro)";
                moved.vertices = points;
                moved.RecalculateBounds();
                filter.sharedMesh = moved;
                _swaps.Add(new Swap { Filter = filter, Original = mesh, Moved = moved });
            }
        }

        public void Restore()
        {
            foreach (var swap in _swaps)
            {
                if (swap.Filter != null) swap.Filter.sharedMesh = swap.Original;
                Object.Destroy(swap.Moved);
            }
            _swaps.Clear();
        }
    }
}
