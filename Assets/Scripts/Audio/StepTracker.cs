using UnityEngine;

namespace Assets.Scripts
{
    // 한 마리가 걸은 거리를 재서 발을 디딜 때를 알려 준다.
    public sealed class StepTracker
    {
        private Vector3 _last;
        private bool _known;
        private float _walked;

        public float Rise { get; private set; }     // 이번에 솟은 높이(m)

        // 이번 프레임에 발을 디뎠으면 true. 순간이동은 세지 않는다.
        public bool Move(Vector3 at, float stride)
        {
            var way = at - _last;
            bool known = _known;
            _last = at;
            _known = true;
            Rise = 0f;
            if (!known) return false;
            float up = way.y;
            way.y = 0f;
            float far = way.magnitude;
            if (far > 1.5f || Mathf.Abs(up) > 1.5f) return false;
            Rise = up > far ? up : 0f;      // 경사를 걷는 것은 솟은 것이 아니다
            if (far < 0.0005f) return false;
            _walked += far;
            if (_walked < stride) return false;
            _walked = Mathf.Repeat(_walked, stride);
            return true;
        }
    }
}
