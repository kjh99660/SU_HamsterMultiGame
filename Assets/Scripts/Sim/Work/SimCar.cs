using UnityEngine;

namespace Assets.Scripts
{
    // 주차장의 승용차 한 대. 번호는 WorkMap.CarSpots의 순서다.
    public sealed class SimCar
    {
        public Vector3 Position;
        public float YawDeg;
        public bool Stuck;            // 지게차에 박혀 함께 움직인다
        public Vector3 Local;         // 박힌 동안: 지게차에서 본 자리
        public float LocalYaw;        // 박힌 동안: 지게차에서 본 방향
        public float Hang;            // 박힐 때 포크의 높이(m). 포크가 여기서 더 오른 만큼 차가 들린다
        public float Slide;           // 포크가 더 파고들 거리(m)
        public Vector3 Slip;          // 털려 나왔거나 버스에 밀려 미끄러지는 속도(m/s)
    }
}
