using UnityEngine;

namespace Assets.Scripts
{
    // 집을 수 있는 것 하나. 모양이 달라도(물건, 상자, 송장) 같은 칸을 쓴다.
    public sealed class SimThing
    {
        public int Id;
        public ThingType Type;
        public GoodsKind Kind;            // 물건의 종류. 상자는 안에 든 것, 송장은 붙인 그림
        public DrinkKind Drink;
        public bool IsSojuBottle => Type == ThingType.Can && (Drink == DrinkKind.Soju || Drink == DrinkKind.EmptySoju);
        public bool IsCoffeeCan => Type == ThingType.Can && (Drink == DrinkKind.Coffee || Drink == DrinkKind.EmptyCoffee);
        public bool EmptyDrink => Drink == DrinkKind.Empty || Drink == DrinkKind.EmptySoju || Drink == DrinkKind.EmptyCoffee;
        public LootKind Loot;             // 사물함에서 나온 것의 종류
        public MealState Meal;            // 식판에 담긴 것
        public bool Stolen;               // 이번 쉬는 시간에 훔쳤다. 손에 든 것을 AI가 보면 쫓아온다
        public ThingPlace Place;
        public Vector3 Position;          // 가운데의 자리. Toss면 도착할 자리
        public float YawDeg;
        public int Holder = -1;           // Held: 플레이어 번호
        public int Order = -1;            // 상자: 붙은 송장의 주문(없으면 -1)
        public bool Checked;              // 물건: 검수기를 통과했다. 더미로 돌아가면 풀린다
        public bool Wrapped;              // 상자: 뽁뽁이가 들어 있다
        public bool Smash;                // Fly: 사람이 던졌다. 고장 난 검수기에 맞으면 고칠 수 있다. 맞아서 떨어뜨린 것은 아니다
        public bool Brittle;              // Fly: 이번에 던진 것은 닿으면 깨진다(P-235). 던질 때 WorkTuning.SmashChance로 정한다
        public int Count;                 // 접힌 박스의 장수
        public bool Loose;                // 접힌 박스: 끈을 풀어 낱장이 됐다. 풀어야 테이블에 한 장씩 놓는다(P-244)
        // 상자는 Number만 쓴다: 붙은 송장의 트럭 번호. 트럭이 먼저 떠나도 남는다(P-262).
        // 송장(P-229): 친 번호(없으면 0), 친 이름, 그림을 안 붙였는지, 제대로 썼는지. 주문 번호가 아니라 '몇 번 트럭의 무엇'이라 나중 주문에도 쓴다.
        public int Number;
        public string Text;
        public bool NoPicture, Good;
        public int Slot = -1;             // Pile, Tray, Table의 자리
        public float Cover;               // 덮인 톱밥의 남은 양. 다 파내면 0, 깊게 묻히면 1
        public bool Buried => Place == ThingPlace.Pile && Cover > 0f;
        public int Truck = -1;            // Truck: 트럭 번호(SimTruck.Serial)
        public float Timer;               // Rail: 남은 초. Truck: 멈춰 있던 초. Floor: 센터 밖에 있던 초
        public int Home = -1;             // 다른 센터 상자: 실려 온 트럭의 번호. 이 트럭 밖으로 나가지 않는다(P-216). 빠루: 처음 놓인 자리(WorkMap.CrowbarSpots). 나머지는 -1
        public bool Loaded;               // Truck: 실린 것으로 셌다
        public int RestTick;              // 바닥에 멈춘 틱. 오래된 것부터 치울 때 쓴다
        public Vector3 From;              // Toss: 떠난 자리
        public float Time, Duration, Arc; // Toss와 Printing: 지난 초와 걸리는 초. Arc는 Toss 포물선 높이, 음수면 천장에서 떨어지듯 빨라진다
        public ThingPlace Next;           // Toss가 끝나면 놓이는 곳
        public Vector3 Velocity;          // Fly
        public float Size;                // 해바라기씨 자루의 높이(m)
        public bool Foreign => Type == ThingType.Box && Home >= 0;
        public int Thrower = -1;          // Fly: 던진 플레이어. 던지자마자 자기가 맞지 않게 한다
    }
}
