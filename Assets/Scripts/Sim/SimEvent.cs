using UnityEngine;

namespace Assets.Scripts
{
    // 이번 틱에 생긴 일. 연출과 화면만 읽는다.
    public struct SimEvent
    {
        public SimEventType Type;
        public int PlayerId;      // 한 사람. 없으면 -1
        public int Id;            // 물건(SimThing.Id) 또는 트럭 자리(SimTruck.Lane)
        public string Key;
        public float Amount;
        public Vector3 To;
    }
}
