using UnityEngine;

namespace Assets.Scripts
{
    // 짐칸에 놓일 자리. 규칙(TruckSystem.Put)과 미리보기(StackGhost)가 같은 계산을 쓴다.
    public struct StackPlan
    {
        public StackOutcome Outcome;
        public Vector3 Position;   // 상자의 가운데
        public float YawDeg;
        public bool Jams;          // 비뚤어져서 문에 걸린다
    }
}
