using UnityEngine;

namespace Assets.Scripts
{
    // 쉬는 시간에 마당에 서 있는 지게차
    public sealed class SimForklift
    {
        public bool Here;             // 쉬는 시간이라 나와 있다
        public Vector3 Position;
        public float YawDeg;
        public float Speed;           // 앞으로 가는 빠르기(m/s). 뒤로 가면 음수
        public int Driver = -1;       // 타고 있는 플레이어. 비었으면 -1
        public float Shake;           // 포크를 흔들고 있던 초. 안 흔들면 0
        public float Height;          // 포크를 올린 높이(m). 바닥이면 0
        public float Rise;            // 포크가 오르내리는 빠르기(m/s). 내려가면 음수, 멈춰 있으면 0
    }
}
