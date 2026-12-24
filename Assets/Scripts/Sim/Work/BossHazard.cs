using UnityEngine;

namespace Assets.Scripts
{
    // 싸움터에 있는 연기, 고리, 꽁초 하나. Kind에 따라 쓰는 칸이 다르다.
    public sealed class BossHazard
    {
        public int Id;
        public BossAttack Kind;
        public Vector3 Position;    // Smoke, Butt: 바닥의 자리. Donut: 고리의 가운데
        public Vector3 Way;         // Donut: 날아가는 방향. Butt: 던진 자리
        public float Age;           // 생긴 뒤 지난 초
    }
}
