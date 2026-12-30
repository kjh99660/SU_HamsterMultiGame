using UnityEngine;

namespace Assets.Scripts
{
    // 위에서 본 네모. 지게차, 버스, 승용차, 마당의 벽이 부딪히는 것을 센다. Half: x가 폭의 절반, y가 길이의 절반
    public struct Slab
    {
        public Vector2 At, Ahead, Half;

        public Slab(Vector3 at, float yaw, float wide, float deep)
        {
            float a = yaw * Mathf.Deg2Rad;
            At = new Vector2(at.x, at.z);
            Ahead = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            Half = new Vector2(wide, deep);
        }

        private float Reach(Vector2 axis) => Half.y * Mathf.Abs(Vector2.Dot(Ahead, axis)) + Half.x * Mathf.Abs(Ahead.y * axis.x - Ahead.x * axis.y);

        // 두 네모가 겹친 깊이. 떨어져 있으면 0이다.
        public static float Depth(Slab a, Slab b)
        {
            float least = float.MaxValue;
            var way = b.At - a.At;
            for (int i = 0; i < 4; i++)
            {
                var ahead = i < 2 ? a.Ahead : b.Ahead;
                var axis = i % 2 == 0 ? ahead : new Vector2(ahead.y, -ahead.x);
                float over = a.Reach(axis) + b.Reach(axis) - Mathf.Abs(Vector2.Dot(way, axis));
                if (over <= 0f) return 0f;
                least = Mathf.Min(least, over);
            }
            return least;
        }

        // was에서 to로 움직이면 other에 더 깊이 파고드는지. 이미 겹쳐 있어도 빠져나오는 것은 막지 않아서 끼지 않는다.
        public static bool Deeper(Slab to, Slab was, Slab other)
        {
            float depth = Depth(to, other);
            return depth > 0f && depth > Depth(was, other) + 0.0005f;
        }
    }
}
