using UnityEngine;

namespace Assets.Scripts
{
    // 아주머니가 던진 식판이나 국자 하나
    public sealed class LadyShot
    {
        public int Id;
        public LadyAttack Kind;
        public Vector3 Position, Way;     // Way: 날아가는 방향(길이 1)
        public int Bounces;               // 벽에 부딪힌 횟수
        public float Age;
    }
}
