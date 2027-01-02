using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // AI가 걷는 길. 센터 안과 건물 둘레의 마당(자판기, 흡연장, 트럭 앞, 곡식창고)을 0.4m 칸으로 나눠 길을 찾는다. Unity NavMesh를 쓰지 않아 모두의 판에서 같은 길이 나온다.
    // 바닥의 상자는 막지 않는다(닿으면 밀린다).
    public static class WorkGrid
    {
        private const float _cell = 0.4f, _left = -29.4f, _bottom = -14.3f;
        private const int _wide = 181, _deep = 98;           // x -29.4~43, z -14.3~24.9
        private const int _straight = 10, _diagonal = 14;

        private static readonly bool[] _open = Build();
        // 길 찾기에 쓰는 칸. 판 상태가 아니다. 매번 처음부터 채운다.
        private static readonly int[] _cost = new int[_wide * _deep];
        private static readonly int[] _from = new int[_wide * _deep];
        private static readonly bool[] _done = new bool[_wide * _deep];
        private static readonly List<long> _heap = new List<long>();

        private static bool[] Build()
        {
            var open = new bool[_wide * _deep];
            for (int i = 0; i < open.Length; i++)
            {
                var p = Centre(i);
                bool free = p.x < 42.8f;
                if (Near(p, -20.4f, 14.86f, 8f, 15.4f) || Near(p, -20.4f, -15.4f, -18.96f, 15.4f)) free = false;         // 위쪽 벽의 왼쪽, 왼쪽 벽과 그 앞
                if (Near(p, WorkMap.DockLeft, 15f, WorkMap.DockRight, 23f)) free = false;                                // 트럭 자리. 쉬는 시간에도 돌아간다
                if (p.x < -20.4f || (p.z > 15.4f && p.x < 2.3f))                                                         // 왼쪽 마당과 트럭 앞의 큰 물건
                    foreach (var solid in WorkMap.YardSolids) if (solid != WorkMap.Barn && Near(p, solid.min.x, solid.min.z, solid.max.x, solid.max.z)) free = false;
                foreach (var part in WorkMap.BarnWalls) if (part.min.y < 1f && Near(p, part.min.x, part.min.z, part.max.x, part.max.z)) free = false;
                if (Near(p, WorkMap.BarnSacks.min.x, WorkMap.BarnSacks.min.z, WorkMap.BarnSacks.max.x, WorkMap.BarnSacks.max.z)) free = false;
                if (Near(p, 9.24f, 14.86f, 20.4f, 15.4f) || Near(p, 20f, -15f, 20.4f, 15.4f)) free = false;             // 직원 문의 오른쪽 벽, 오른쪽 벽
                if (Near(p, 19.1f, 3.7f, 20f, 13.7f)) free = false;                                                      // 사물함
                if (Near(p, WorkMap.LockerLeft - 0.25f, WorkMap.LockerBottom - 0.25f, WorkMap.LockerLeft, WorkMap.LockerDoorA) || Near(p, WorkMap.LockerLeft - 0.25f, WorkMap.LockerDoorB, WorkMap.LockerLeft, 15f) || Near(p, WorkMap.LockerLeft, WorkMap.LockerBottom - 0.25f, 20.4f, WorkMap.LockerBottom)) free = false;   // 사물함 방의 벽
                foreach (var part in new[] { WorkMap.Bench, WorkMap.ShoeRack, WorkMap.Laundry, WorkMap.HelperLockers }) if (Near(p, part.min.x, part.min.z, part.max.x, part.max.z)) free = false;   // 사물함 방의 가구
                if (Near(p, 12.65f, 7f, 14.15f, 8.5f) || Near(p, 27f, 14.3f, 28.5f, 15.8f)) free = false;                // 숨을 상자 더미
                if (Near(p, 20.4f, 10f, WorkMap.VendorFront, 12.6f)) free = false;                                       // 자판기
                if (Near(p, 12.3f, 18f, 22.7f, 21f)) free = false;                                                       // 버스(크기는 어림했다)
                if (Near(p, 3.9f, 18f, 5.3f, 21.2f)) free = false;                                                       // 지게차가 서 있는 자리
                if (Near(p, 7.1f, 16.8f, 7.3f, 17f) || Near(p, 10f, 16.8f, 10.2f, 17f)) free = false;                    // 직원 문 앞 말뚝
                if (Near(p, 28.85f, 10.45f, 29.15f, 10.75f)) free = false;                                               // 재떨이
                foreach (var fence in WorkMap.Fences) if (Near(p, fence.min.x, fence.min.z, fence.max.x, fence.max.z)) free = false;
                foreach (var mound in WorkMap.Mounds)
                {
                    float x = p.x - mound.x, z = p.z - mound.y;
                    if (x * x + z * z < 1.72f * 1.72f) free = false;
                }
                if (Near(p, WorkMap.Printer.min.x, WorkMap.Typewriter.min.z, WorkMap.Printer.max.x, WorkMap.Magazine.max.z)
                    || Near(p, WorkMap.PrinterFace.min.x, WorkMap.PrinterFace.min.z, WorkMap.PrinterFace.max.x, WorkMap.PrinterFace.max.z)
                    || Near(p, -18.95f, 6.95f, -18.25f, 7.65f)) free = false;         // 인쇄기, 쓰레기통
                if (Near(p, -10.7f, 0.9f, 1.8f, 2.5f) || Near(p, -6.6f, 0.7f, -3.4f, 2.7f)) free = false;                // 검수 레일과 검수기
                if (Near(p, -10.9f, 2.5f, -8.9f, 4.4f) || Near(p, -10.6f, 4.4f, -9.2f, 10.4f)) free = false;             // 받는 자리, 포장 테이블
                if (Near(p, 1.3f, 9.4f, 2.9f, 11f) || Near(p, 3.9f, 8.6f, 6.5f, 10.6f) || Near(p, -15.6f, 8.6f, -13.8f, 9.8f)) free = false;   // 인쇄 종이, 박스 더미, 뽁뽁이
                if (Near(p, 2.9f, 13.85f, 5.9f, 14.65f)) free = false;                                                  // 의자
                if (Near(p, WorkMap.Computer.min.x, WorkMap.Computer.min.z, WorkMap.Computer.max.x, 15f)) free = false;  // 강화 컴퓨터
                if (Near(p, -8.74f, 13.9f, -8.42f, 14.22f) || Near(p, 0.42f, 13.9f, 0.74f, 14.22f)) free = false;       // 셔터 옆 말뚝
                if (Near(p, WorkMap.DockLeft, WorkMap.RampFoot, WorkMap.DockRight, 15f)) free = false;                    // 트럭 앞 경사판
                if (Near(p, WorkMap.CafeLeft - 0.25f, -15f, WorkMap.CafeLeft, WorkMap.CafeTop + 0.25f) || Near(p, WorkMap.CafeLeft, WorkMap.CafeTop, WorkMap.CafeDoorA, WorkMap.CafeTop + 0.25f) || Near(p, WorkMap.CafeDoorB, WorkMap.CafeTop, 20.4f, WorkMap.CafeTop + 0.25f)) free = false;   // 식당 벽
                if (Near(p, WorkMap.CafeLeft, -15f, 20f, WorkMap.CounterFront) || Near(p, WorkMap.CafeLeft, -11.6f, WorkMap.TableLeft, -4.2f) || Near(p, WorkMap.TableRight, -11.6f, 20f, -4.2f)) free = false;   // 배식대와 그 안쪽, 식탁
                open[i] = free;
            }
            return open;
        }

        private static bool Near(Vector3 p, float x0, float z0, float x1, float z1)
        {
            const float body = 0.36f;
            return p.x > x0 - body && p.x < x1 + body && p.z > z0 - body && p.z < z1 + body;
        }

        private static Vector3 Centre(int i) => new Vector3(_left + (i % _wide + 0.5f) * _cell, 0f, _bottom + (i / _wide + 0.5f) * _cell);

        private static int Index(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - _left) / _cell), z = Mathf.FloorToInt((p.z - _bottom) / _cell);
            return x < 0 || z < 0 || x >= _wide || z >= _deep ? -1 : z * _wide + x;
        }

        public static bool Open(Vector3 p)
        {
            int i = Index(p);
            return i >= 0 && _open[i];
        }

        // 가장 가까운 걸을 수 있는 칸
        private static int Nearest(Vector3 p)
        {
            int i = Index(p);
            if (i >= 0 && _open[i]) return i;
            int best = -1;
            float least = float.MaxValue;
            for (int k = 0; k < _open.Length; k++)
            {
                if (!_open[k]) continue;
                float d = (Centre(k) - p).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = k;
            }
            return best;
        }

        // from에서 goal의 radius 안까지 가는 길. 닿을 수 없으면 false. path에는 꺾이는 곳과 끝만 넣는다.
        public static bool Find(Vector3 from, Vector3 goal, float radius, List<Vector3> path)
        {
            path.Clear();
            from.y = goal.y = 0f;
            int start = Nearest(from);
            if (start < 0) return false;
            for (int i = 0; i < _cost.Length; i++)
            {
                _cost[i] = int.MaxValue;
                _from[i] = -1;
                _done[i] = false;
            }
            _heap.Clear();
            _cost[start] = 0;
            Push(Guess(start, goal, radius), start);
            int end = -1;
            while (_heap.Count > 0)
            {
                int at = Pop();
                if (_done[at]) continue;
                _done[at] = true;
                if ((Centre(at) - goal).sqrMagnitude <= radius * radius)
                {
                    end = at;
                    break;
                }
                int x = at % _wide, z = at / _wide;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = x + dx, nz = z + dz;
                        if (nx < 0 || nz < 0 || nx >= _wide || nz >= _deep) continue;
                        int next = nz * _wide + nx;
                        if (!_open[next] || _done[next]) continue;
                        bool slant = dx != 0 && dz != 0;
                        if (slant && (!_open[z * _wide + nx] || !_open[nz * _wide + x])) continue;   // 모서리를 뚫지 않는다
                        int cost = _cost[at] + (slant ? _diagonal : _straight);
                        if (cost >= _cost[next]) continue;
                        _cost[next] = cost;
                        _from[next] = at;
                        Push(cost + Guess(next, goal, radius), next);
                    }
            }
            if (end < 0) return false;

            var cells = new List<Vector3>();
            for (int at = end; at >= 0; at = _from[at]) cells.Add(Centre(at));
            cells.Reverse();
            // 곧게 갈 수 있는 데까지 이어 붙인다.
            int here = 0;
            while (here < cells.Count - 1)
            {
                int far = here + 1;
                while (far + 1 < cells.Count && Straight(cells[here], cells[far + 1])) far++;
                path.Add(cells[far]);
                here = far;
            }
            if (path.Count == 0) path.Add(cells[0]);
            return true;
        }

        // 두 자리 사이를 곧게 걸어갈 수 있는지
        public static bool Direct(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Open(b) && Straight(a, b);
        }

        private static bool Straight(Vector3 a, Vector3 b)
        {
            int steps = Mathf.CeilToInt((b - a).magnitude / 0.15f);
            for (int i = 1; i < steps; i++) if (!Open(Vector3.Lerp(a, b, (float)i / steps))) return false;
            return true;
        }

        public static float Length(Vector3 from, List<Vector3> path)
        {
            float length = 0f;
            foreach (var p in path)
            {
                length += ThingSystem.Flat(from, p);
                from = p;
            }
            return length;
        }

        private static int Guess(int cell, Vector3 goal, float radius) => Mathf.Max(0, Mathf.FloorToInt((ThingSystem.Flat(Centre(cell), goal) - radius) / _cell * _straight));

        // 작은 값이 먼저 나오는 힙. 값과 칸을 한 수로 묶어 같은 값이면 칸 번호가 작은 것이 먼저다(늘 같은 길).
        private static void Push(int value, int cell)
        {
            _heap.Add(((long)value << 32) | (uint)cell);
            int i = _heap.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (_heap[parent] <= _heap[i]) break;
                (_heap[parent], _heap[i]) = (_heap[i], _heap[parent]);
                i = parent;
            }
        }

        private static int Pop()
        {
            long top = _heap[0];
            int last = _heap.Count - 1;
            _heap[0] = _heap[last];
            _heap.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int child = i * 2 + 1;
                if (child >= _heap.Count) break;
                if (child + 1 < _heap.Count && _heap[child + 1] < _heap[child]) child++;
                if (_heap[i] <= _heap[child]) break;
                (_heap[child], _heap[i]) = (_heap[i], _heap[child]);
                i = child;
            }
            return (int)(top & 0xffffffffL);
        }
    }
}
