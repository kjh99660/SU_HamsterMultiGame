using UnityEngine;

namespace Assets.Scripts
{
    // 정류장의 통근 버스. 누가 어디 앉았는지는 SimPlayer.BusSeat에 있다.
    public sealed class SimBus
    {
        public bool Here;             // 몰 수 있다(쉬는 시간이고 퇴근 시간이 아니다). 아니면 늘 정류장에 서 있다
        public Vector3 Position;
        public float YawDeg;
        public float Speed;           // 앞으로 가는 빠르기(m/s). 뒤로 가면 음수
    }
}
