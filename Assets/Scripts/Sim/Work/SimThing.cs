using UnityEngine;

namespace Assets.Scripts
{
    // 집을 수 있는 것 하나. 모양이 달라도(물건, 상자, 송장) 같은 칸을 쓴다.
    public sealed class SimThing
    {
        public int Id;
        public ThingType Type;
        public GoodsKind Kind;            // 물건의 종류. 상자는 안에 든 것, 송장은 적힌 것
        public DrinkKind Drink;           // 캔의 속
        public LootKind Loot;             // 사물함에서 나온 것의 종류
        public bool Stolen;               // 이번 쉬는 시간에 훔쳤다. 손에 든 것을 AI가 보면 쫓아온다
        public ThingPlace Place;
        public Vector3 Position;          // 가운데의 자리. Toss면 도착할 자리
        public float YawDeg;
        public int Holder = -1;           // Held: 플레이어 번호
        public int Order = -1;            // 송장: 주문 번호. 상자: 붙은 송장의 주문(없으면 -1). 레일 위의 물건: 맞은 주문
        public int Slot = -1;             // Pile, Board의 자리
        public int Truck = -1;            // Truck: 트럭 번호(SimTruck.Serial)
        public float Timer;               // Rail: 남은 초. Truck: 멈춰 있던 초. Floor: 센터 밖에 있던 초
        public int Home = -1;             // 다른 센터 상자: 실려 온 트럭의 번호. 이 트럭 밖으로 나가지 않는다(P-216). 빠루: 처음 놓인 자리(WorkMap.CrowbarSpots). 나머지는 -1
        public bool Loaded;               // Truck: 실린 것으로 셌다
        public int RestTick;              // 바닥에 멈춘 틱. 오래된 것부터 치울 때 쓴다
        public Vector3 From;              // Toss: 떠난 자리
        public float Time, Duration, Arc; // Toss: 지난 초, 걸리는 초, 포물선 높이. Arc가 음수면 천장에서 떨어지듯 빨라진다
        public ThingPlace Next;           // Toss가 끝나면 놓이는 곳
        public Vector3 Velocity;          // Fly
        public float Size;                // 해바라기씨 자루의 높이(m)
        public bool Foreign => Type == ThingType.Box && Home >= 0;
        public int Thrower = -1;          // Fly: 던진 플레이어. 던지자마자 자기가 맞지 않게 한다
    }
}
