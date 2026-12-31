using UnityEngine;

namespace Assets.Scripts
{
    // 규칙이 쓰는 맵의 자리(노션 LV-01, P-195). 물건을 놓는 HamsterMapLayout과 같은 좌표다. 한쪽을 옮기면 다른 쪽도 옮긴다.
    public static class WorkMap
    {
        public const float BoxSize = 0.7f, BoxHalf = 0.35f, GoodsHalf = 0.2f, CanHalf = 0.11f, EyeHeight = 0.85f, BodyRadius = 0.35f;

        // 센터 안(벽 안쪽)
        public const float HallX = 20f, HallZ = 15f;
        public static bool InHall(Vector3 p) => Mathf.Abs(p.x) < HallX && Mathf.Abs(p.z) < HallZ;

        // 사물함 방의 가구(Solids보다 먼저 만들어져야 해서 여기 둔다): 긴 의자, 신발장, 빨래 바구니
        public static readonly Bounds Bench = Box(15.9f, 0f, 9.4f, 16.4f, 0.36f, 12.4f), ShoeRack = Box(14.2f, 0f, 2.55f, 17.2f, 0.75f, 2.95f), Laundry = Box(12.8f, 0f, 14.2f, 13.5f, 0.62f, 14.85f);

        // 곡식창고(SYS-14). 건물 왼쪽 마당에 있고 문은 위쪽 벽에 있다. 지게차는 문 앞 말뚝 사이로 못 들어간다. 벽의 두께는 BarnThick이다.
        public const float BarnLeft = -28f, BarnRight = -22f, BarnBottom = 8f, BarnTop = 13f, BarnDoorA = -25.8f, BarnDoorB = -24.2f, BarnThick = 0.25f, BarnHigh = 3f, BarnDoorHigh = 2.2f, SeedHalf = 0.15f;
        public static readonly Bounds Barn = Box(BarnLeft, 0f, BarnBottom, BarnRight, BarnHigh, BarnTop), BarnDoor = Box(BarnDoorA, 0f, BarnTop - BarnThick, BarnDoorB, BarnDoorHigh, BarnTop);
        public static readonly Bounds BarnSacks = Box(-27.6f, 0f, BarnBottom + BarnThick, -22.4f, 0.5f, 8.95f);   // 문 맞은편 벽의 자루
        // 왼쪽, 오른쪽, 아래쪽 벽, 문의 양옆, 문 위, 지붕
        public static readonly Bounds[] BarnWalls =
        {
            Box(BarnLeft, 0f, BarnBottom, BarnLeft + BarnThick, BarnHigh, BarnTop), Box(BarnRight - BarnThick, 0f, BarnBottom, BarnRight, BarnHigh, BarnTop), Box(BarnLeft, 0f, BarnBottom, BarnRight, BarnHigh, BarnBottom + BarnThick),
            Box(BarnLeft, 0f, BarnTop - BarnThick, BarnDoorA, BarnHigh, BarnTop), Box(BarnDoorB, 0f, BarnTop - BarnThick, BarnRight, BarnHigh, BarnTop), Box(BarnDoorA, BarnDoorHigh, BarnTop - BarnThick, BarnDoorB, BarnHigh, BarnTop), Box(BarnLeft, BarnHigh, BarnBottom, BarnRight, BarnHigh + 0.2f, BarnTop),
        };
        public static readonly Bounds[] BarnPosts = { Box(-25.82f, 0f, 14.18f, -25.58f, 1f, 14.42f), Box(-24.42f, 0f, 14.18f, -24.18f, 1f, 14.42f) };
        public static readonly Vector3[] BarnSeeds = { new Vector3(-26.2f, 0.5f + SeedHalf, 8.6f), new Vector3(-25.4f, 0.5f + SeedHalf, 8.6f), new Vector3(-24.6f, 0.5f + SeedHalf, 8.6f), new Vector3(-23.8f, 0.5f + SeedHalf, 8.6f) };
        public static readonly Vector3 BarnGuard = new Vector3(-27f, 0f, 15.2f), BarnFront = new Vector3(-25f, 0f, 15.3f);   // 쉬는 AI가 가끔 서는 자리, 문이 닫힐 때 안에 있던 사람이 나오는 자리
        public static bool InBarn(Vector3 p) => p.x > BarnLeft && p.x < BarnRight && p.z > BarnBottom && p.z < BarnTop;

        // 막는 것. 조준이 그 너머에 닿지 않고, 던진 물건이 튕긴다. 높은 무더기는 물건이 얹혀 있어 넣지 않는다(Mounds).
        public static readonly Bounds[] Solids = Join(BarnWalls, new[]
        {
            BarnSacks,
            Box(-20.4f, 0f, 15f, -8f, 10f, 15.4f), Box(0f, 0f, 15f, 8f, 10f, 15.4f), Box(9.24f, 0f, 15f, 20.4f, 10f, 15.4f), Box(8f, 2.3f, 15f, 9.24f, 10f, 15.4f),
            Box(-20.4f, 0f, -15.4f, 20.4f, 10f, -15f), Box(-20.4f, 0f, -15f, -20f, 10f, 15f), Box(20f, 0f, -15f, 20.4f, 10f, 15f),
            Box(-19f, 0f, 5.2f, -18.1f, 1f, 6.4f), Box(-18.95f, 0f, 6.95f, -18.25f, 0.7f, 7.65f),   // 인쇄기, 쓰레기통
            Box(-10.7f, 0f, 0.9f, 1.8f, 0.6f, 2.5f), Box(-6.6f, 0f, 0.7f, -3.4f, 1.85f, 2.7f),     // 검수 레일, 검수기
            Box(-10.9f, 0f, 2.5f, -8.9f, TrayTop, 4.4f), Box(-10.6f, 0f, 4.4f, -9.2f, TableTop, 10.4f),   // 받는 자리, 포장 테이블
            Box(1.3f, 0f, 9.4f, 2.9f, 0.6f, 11f), Box(3.9f, 0f, 8.6f, 6.5f, 0.75f, 10.6f), Box(-15.6f, 0f, 8.6f, -13.8f, 0.85f, 9.8f),   // 인쇄 종이, 박스 더미, 뽁뽁이
            Box(LockerLeft - 0.25f, 0f, LockerBottom - 0.25f, LockerLeft, 4f, LockerDoorA), Box(LockerLeft - 0.25f, 0f, LockerDoorB, LockerLeft, 4f, 15f), Box(LockerLeft - 0.25f, 2.3f, LockerDoorA, LockerLeft, 4f, LockerDoorB), Box(LockerLeft, 0f, LockerBottom - 0.25f, 20f, 4f, LockerBottom),   // 사물함 방의 벽
            Bench, ShoeRack, Laundry,
            Box(19.1f, 0f, 3.7f, 19.8f, 1.5f, 7.9f), Box(19.1f, 0f, 9.5f, 19.8f, 1.5f, 13.7f),     // 사물함
            Box(12.65f, 0f, 7f, 14.15f, 1.5f, 8.5f), Box(27f, 0f, 14.3f, 28.5f, 1.5f, 15.8f),      // 숨을 상자 더미
            Box(20.4f, 0f, 11.5f, VendorFront, 1.7f, 12.6f), Box(20.4f, 0f, 10f, VendorFront, 1.7f, 11.1f),   // 자판기
            Box(CafeLeft - 0.25f, 0f, -15f, CafeLeft, 4f, CafeTop + 0.25f), Box(CafeLeft, 0f, CafeTop, CafeDoorA, 4f, CafeTop + 0.25f), Box(CafeDoorB, 0f, CafeTop, 20f, 4f, CafeTop + 0.25f), Box(CafeDoorA, 2.3f, CafeTop, CafeDoorB, 4f, CafeTop + 0.25f),   // 식당 벽
            Box(CafeLeft, 0f, CounterBack, 20f, CounterTop, CounterFront), Box(CafeLeft, 0f, -11.6f, TableLeft, MealTop, -4.2f), Box(TableRight, 0f, -11.6f, 20f, MealTop, -4.2f),   // 배식대, 식탁
        });

        private static Bounds[] Join(Bounds[] a, Bounds[] b)
        {
            var all = new Bounds[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        // 흡연장 울타리. 던진 것은 튕기지만 비쳐 보이고, 손도 닿는다.
        public static readonly Bounds[] Fences =
        {
            Box(26f, 0f, 2.95f, 36f, 1.2f, 3.05f), Box(35.95f, 0f, 3f, 36.05f, 1.2f, 13f), Box(26f, 0f, 12.95f, 36f, 1.2f, 13.05f),
            Box(25.95f, 0f, 9.5f, 26.05f, 1.2f, 13f), Box(25.95f, 0f, 3f, 26.05f, 1.2f, 7f),
        };

        // ---------- 쉬는 곳 ----------

        // 건물 오른쪽 바깥벽의 자판기 2대. 앞이 오른쪽(x+)을 본다.
        public const float VendorFront = 21.4f;
        public static readonly float[] VendorZ = { 12.05f, 10.55f };
        public static Bounds Vendor(int index) => Box(VendorFront - 0.1f, 0.45f, VendorZ[index] - 0.5f, VendorFront + 0.06f, 1.65f, VendorZ[index] + 0.5f);
        public static readonly Vector3 BuyerSpot = new Vector3(22.05f, 0f, 10.55f);
        public const float BuyerYaw = 270f;

        // 흡연장에서 담배를 피우는 AI 세 마리의 자리와 바라보는 쪽
        public static readonly Vector3[] SmokerSpots = { new Vector3(28.2f, 0f, 11.4f), new Vector3(29.6f, 0f, 11.8f), new Vector3(28.4f, 0f, 4.6f) };
        public static readonly float[] SmokerYaws = { 130f, 200f, 20f };

        // ---------- 식당(SYS-13) ----------

        // 센터 오른쪽 아래 구석. 문은 위쪽 벽에 있고, 안쪽 벽 앞이 배식대, 왼쪽과 오른쪽 벽이 식탁이다.
        public const float CafeLeft = 5.95f, CafeTop = -2.4f, CafeDoorA = 8f, CafeDoorB = 9.2f, CounterBack = -12.95f, CounterFront = -12.35f, CounterTop = 0.8f, TableLeft = 6.9f, TableRight = 19.2f, MealTop = 0.62f;
        public const int Seats = 10;   // 왼쪽 벽 0~4, 오른쪽 벽 5~9
        private static float SeatZ(int seat) => -10.9f + seat % 5 * 1.5f;
        public static Vector3 SeatSpot(int seat) => new Vector3(seat < 5 ? 7.4f : 18.7f, 0f, SeatZ(seat));
        public static float SeatYaw(int seat) => seat < 5 ? 270f : 90f;
        public static Vector3 PlateSpot(int seat) => new Vector3(seat < 5 ? 6.68f : 19.42f, MealTop + 0.03f, SeatZ(seat));
        public static Vector3 HideSpot(int seat) => new Vector3(seat < 5 ? 6.5f : 19.6f, 0f, SeatZ(seat));
        public static readonly Bounds CounterArea = Box(7.5f, 0.45f, CounterBack - 0.05f, 17.5f, 1.15f, CounterFront + 0.07f);   // 여기를 보고 식판을 받는다
        public static readonly Bounds CafeArena = Box(TableLeft, -1f, CounterFront, TableRight, 4f, CafeTop);                     // 싸우는 자리. 식판이 이 안에서 튕긴다
        public static readonly Bounds CafeDoor = Box(CafeDoorA, 0f, CafeTop, CafeDoorB, 2.3f, CafeTop + 0.25f);
        public static readonly Vector3 LadySpot = new Vector3(12.5f, 0f, -13.4f), LadyLanding = new Vector3(12.5f, 0f, -10.8f), CafeGate = new Vector3(8.6f, 0f, -1.4f);
        public static bool InCafe(Vector3 p) => p.x > CafeLeft && p.x < 20f && p.z > -15f && p.z < CafeTop;
        public static Vector3 KeepInCafe(Vector3 p, float margin) => new Vector3(Mathf.Clamp(p.x, TableLeft + margin, TableRight - margin), 0f, Mathf.Clamp(p.z, CounterFront + margin, CafeTop - margin));

        // ---------- 사물함과 빠루(SYS-11) ----------

        // 사물함 방. 왼쪽 벽 아래쪽에 문이 있다. 위쪽과 오른쪽은 건물 벽이다.
        public const float LockerLeft = 12.65f, LockerBottom = 2.55f, LockerDoorA = 3.5f, LockerDoorB = 4.9f;
        public static readonly Bounds LockerDoor = Box(LockerLeft - 0.25f, 0f, LockerDoorA, LockerLeft, 2.3f, LockerDoorB);

        // 사물함 12칸. 오른쪽 벽에 6칸씩 두 줄이고 앞이 왼쪽(x-)을 본다.
        public const int LockerCount = 12;
        public const float LockerFront = 19.06f;
        public static float LockerZ(int index) => (index < 6 ? 3.7f : 9.5f) + 0.35f + index % 6 * 0.7f;
        public static Bounds Locker(int index) => Box(LockerFront, 0f, LockerZ(index) - 0.34f, 19.8f, 1.5f, LockerZ(index) + 0.34f);
        public static Vector3 LockerInside(int index) => new Vector3(19.38f, 0.8f, LockerZ(index));
        public static Vector3 LockerStand(int index) => new Vector3(18.4f, 0f, LockerZ(index));   // 주인이 서서 뒤적이는 자리
        public static readonly Vector3[] LockerStands = { new Vector3(18.2f, 0f, 5.8f), new Vector3(18.2f, 0f, 11.6f) };   // 쉬는 AI가 가끔 서 있는 자리

        public const float CrowbarHalf = 0.05f;
        // 앞의 CrowbarRooms개는 센터 안, 나머지는 밖이다. 쉬는 시간마다 안에 하나, 밖에 하나 놓인다(P-218).
        public const int CrowbarRooms = 5;
        public static readonly Vector3[] CrowbarSpots =
        {
            new Vector3(-18.7f, 0f, -13.6f), new Vector3(4.9f, 0f, -14.2f), new Vector3(-18.6f, 0f, 12.8f), new Vector3(18.6f, 0f, 0f), new Vector3(13.4f, 0f, 9.6f),
            new Vector3(-34f, 0f, 18.9f), new Vector3(-14.6f, 0f, 54f), new Vector3(39.3f, 0f, 48.7f), new Vector3(20.8f, 0f, -14.2f),
        };

        // 떨어진 것을 집을 수 없는 자리: 트럭 자리, 버스 밑, 막는 것 안
        private static readonly Bounds _bus = Box(12.5f, -1f, 18.1f, 22.4f, 3f, 20.8f);
        // trucks: 트럭이 와 있다. 쉬는 시간에는 트럭 자리가 빈 마당이라 걸어 다닌다.
        public static bool OutOfReach(Vector3 p, bool trucks)
        {
            if (_bus.Contains(p) || (trucks && p.x > DockLeft && p.x < DockRight && p.z > DockFront && p.z < 27f)) return true;
            if (p.x > CafeLeft && p.x < 20f && p.z > -15f && p.z < CounterFront) return true;   // 배식대 안쪽
            foreach (var solid in Solids) if (solid.Contains(p)) return true;
            return false;
        }

        // ---------- 퇴근(SYS-16) ----------

        public static readonly Vector3 SackSpot = new Vector3(-4f, 0f, 19f);   // 큰 셔터 앞
        public static readonly Bounds BusDoor = Box(12.9f, 0.1f, 20.2f, 14.7f, 2.4f, 21.3f);   // 버스의 문. 건물 반대쪽에 있다

        // ---------- 지게차와 주차장 ----------

        // 지게차가 서 있는 마당. 직원 문과 큰 셔터 사이에서 주차장을 본다.
        public static readonly Vector3 ForkliftSpot = new Vector3(4.6f, 0f, 19.2f), ForkliftExit = new Vector3(4.6f, 0f, 16.6f);
        public const float ForkliftYaw = 0f;

        // 맵에 주차된 승용차(Campus > 05 Fleet > Sedan). 앞줄 6대는 위(z+)를, 뒷줄 4대는 아래를 본다. 맵에서 차를 옮기면 여기도 고친다.
        public static readonly Vector3[] CarSpots =
        {
            new Vector3(12.09f, 0f, 28.28f), new Vector3(17.63f, 0f, 28.28f), new Vector3(20.4f, 0f, 28.28f), new Vector3(28.71f, 0f, 28.28f), new Vector3(34.25f, 0f, 28.28f), new Vector3(37.02f, 0f, 28.28f),
            new Vector3(14.86f, 0f, 40.73f), new Vector3(23.17f, 0f, 40.73f), new Vector3(25.94f, 0f, 40.73f), new Vector3(31.48f, 0f, 40.73f),
        };
        public static float CarYaw(int index) => index < 6 ? 0f : 180f;

        // 정류장에 선 버스(Campus > Staff Shuttle). 앞이 왼쪽(x-), 문이 위쪽(z+)이다. BusExit: 버스가 돌아올 때 비켜서는 길
        public static readonly Vector3 BusSpot = new Vector3(17.5f, 0f, 19.47f), BusExit = new Vector3(14.2f, 0f, 23f);
        public const float BusYaw = 270f;

        // 지게차와 버스가 지나가지 못하는 것. 위에서 본 네모만 쓴다. 버스는 움직이므로 여기 없다(BusSystem).
        public static readonly Bounds[] YardSolids =
        {
            Box(-20.5f, 0f, -15.5f, 20.5f, 3f, 15.5f), Box(20.4f, 0f, 10f, VendorFront, 3f, 12.6f),                              // 센터, 자판기
            Barn, BarnPosts[0], BarnPosts[1],   // 곡식창고와 문 앞 말뚝
            Box(25.9f, 0f, 2.9f, 36.1f, 3f, 13.1f), Box(26.85f, 0f, 14.15f, 28.65f, 3f, 15.95f),                                // 흡연장, 숨을 상자 더미
            Box(-23.24f, 0f, 19.22f, -20.76f, 3f, 26.79f), Box(-35.24f, 0f, 19.22f, -32.76f, 3f, 26.79f),                        // 세워 둔 트럭
            Box(-13.7f, 0f, 52.05f, -10.3f, 3f, 55.95f), Box(-12.6f, 0f, 16.9f, -11.4f, 3f, 17.9f),   // 경비실, 팔레트
            Box(21.5f, 0f, 22.5f, 22.4f, 3f, 23.5f), Box(16.1f, 0f, 23.6f, 16.4f, 1f, 23.9f), Box(18.1f, 0f, 23.6f, 18.4f, 1f, 23.9f), Box(20.1f, 0f, 23.6f, 20.4f, 1f, 23.9f),   // 정류장 표지와 말뚝
            Box(-8.9f, 0f, 16.77f, -8.58f, 3f, 17.09f), Box(0.62f, 0f, 16.77f, 0.94f, 3f, 17.09f), Box(7f, 0f, 16.77f, 7.32f, 3f, 17.09f), Box(9.9f, 0f, 16.77f, 10.22f, 3f, 17.09f),   // 말뚝
            Box(-9.78f, 0f, 18.02f, -9.42f, 3f, 18.38f), Box(-9.78f, 0f, 20.14f, -9.42f, 3f, 20.5f), Box(-9.78f, 0f, 22.26f, -9.42f, 3f, 22.62f),   // 고깔
            Box(1.5f, 0f, 18.02f, 1.86f, 3f, 18.38f), Box(1.5f, 0f, 20.14f, 1.86f, 3f, 20.5f), Box(1.5f, 0f, 22.26f, 1.86f, 3f, 22.62f),
            Box(-60f, 0f, -45f, -43.6f, 3f, 75f), Box(43.6f, 0f, -45f, 60f, 3f, 75f), Box(-60f, 0f, -45f, 60f, 3f, -28.8f), Box(-60f, 0f, 57.2f, 60f, 3f, 75f),   // 맵 둘레
        };

        // ---------- 흡연장의 싸움터(SYS-12) ----------

        public static readonly Bounds Den = Box(26f, -1f, 3f, 36f, 3f, 13f);
        public const float BossRadius = 0.45f, BossYaw = 270f, DenGateYaw = 90f;
        public static readonly Vector3 BossSpot = new Vector3(34f, 0f, 8f), DenGate = new Vector3(24.9f, 0f, 8.25f), Ashtray = new Vector3(29f, 0f, 10.6f);
        public static readonly Vector3[] FleeSpots = { new Vector3(23f, 0f, 14.4f), new Vector3(24.2f, 0f, 15.6f), new Vector3(23.2f, 0f, 2.6f) };   // 싸우는 동안 담배 피는 AI가 가 있는 곳
        public static bool InDen(Vector3 p) => p.x > 26f && p.x < 36f && p.z > 3f && p.z < 13f;
        public static Vector3 KeepInDen(Vector3 p, float margin) => new Vector3(Mathf.Clamp(p.x, 26f + margin, 36f - margin), 0f, Mathf.Clamp(p.z, 3f + margin, 13f - margin));

        // 큰 셔터와 그 앞의 경사판 자리. 바닥에 물건을 놓지 않는다. 던진 것은 열린 짐칸으로만 들어간다(ThingSystem.Dock).
        public static readonly Bounds Dock = Box(-8f, 0f, 13.7f, 0f, 6f, 16f);
        public const float DockLeft = -8f, DockRight = 0f, DockFront = 15f;
        public const float MapX = 43.3f, MapBottom = -28.5f, MapTop = 56.9f;

        // ---------- 인쇄기, 쓰레기통, 카드 ----------

        // 왼쪽 벽 앞에 있고 앞이 오른쪽(x+)을 본다(P-228).
        public static readonly Bounds Printer = Box(-19f, 0f, 5.15f, -17.95f, 1.2f, 6.45f);
        public static readonly Vector3 PrinterFoot = new Vector3(-18.55f, 0f, 5.8f);
        public const float PrinterYaw = 270f;        // 모양의 앞(z-)이 x+를 보게 돌린다
        public static readonly Vector3 PrinterSlot = new Vector3(-18.02f, 0.68f, 5.8f);
        public const float TerminalHeight = 0.68f;   // 이보다 위를 보면 송장 기계의 자판, 아래를 보면 매달린 송장
        public static readonly Vector3 PrinterStand = new Vector3(-17.6f, 0f, 5.8f);
        // 밀려난 송장과 돌아온 송장이 떨어지는 바닥. 쓰는 사람의 발밑을 비켜 옆으로 떨어진다.
        public static readonly Vector3 PaperFloor = new Vector3(-17.7f, 0.02f, 4.3f);
        public static readonly Bounds Trash = Box(-19f, 0f, 6.9f, -18.15f, 1f, 7.7f);
        public static readonly Bounds TrashMouth = Box(-19f, 0.45f, 6.9f, -18.2f, 1.15f, 7.7f);   // 던진 송장이 여기 들어가면 버려진다
        public static readonly Bounds Card = Box(6.85f, 0.55f, 14.55f, 7.55f, 1.4f, 15f);

        // ---------- 더미 ----------

        public static readonly Vector2[] Mounds =
        {
            new Vector2(-10.5f, -5f), new Vector2(-4.5f, -5f), new Vector2(2.5f, -5f), new Vector2(-7.5f, -8.2f),
            new Vector2(-1f, -8.2f), new Vector2(-10.5f, -11.4f), new Vector2(-4.5f, -11.4f), new Vector2(2.5f, -11.4f),
        };

        private static readonly Vector2[] _loose =
        {
            new Vector2(-7.5f, -4.2f), new Vector2(-7.2f, -5.6f), new Vector2(-1.5f, -4.3f), new Vector2(-0.9f, -5.6f), new Vector2(-11.4f, -7.9f), new Vector2(-10.2f, -8.4f), new Vector2(-4.3f, -8f),
            new Vector2(-4f, -8.9f), new Vector2(2.2f, -7.7f), new Vector2(3.2f, -8.6f), new Vector2(-7.6f, -11f), new Vector2(-7.3f, -12.3f), new Vector2(-1.2f, -11.2f), new Vector2(-0.8f, -12.4f),
        };

        // 무더기마다 위쪽 3자리, 아래쪽 4자리. 나머지 14자리는 무더기 사이의 바닥이다. 모두 70자리(P-195).
        public const int PerMound = 7, UpperPerMound = 3, PileSlots = 70;
        public const int MoundSlots = 56;

        public static Vector3 PileSlot(int slot)
        {
            if (slot >= MoundSlots)
            {
                var at = _loose[slot - MoundSlots];
                return new Vector3(at.x, GoodsHalf, at.y);
            }
            int mound = slot / PerMound, k = slot % PerMound;
            bool upper = k < UpperPerMound;
            float angle = (mound * 37f + (upper ? k * 120f : 45f + (k - UpperPerMound) * 90f)) * Mathf.Deg2Rad;
            float radius = upper ? 0.8f : 1.25f;
            var centre = Mounds[mound];
            return new Vector3(centre.x + Mathf.Sin(angle) * radius, upper ? 1.12f : 0.74f, centre.y + Mathf.Cos(angle) * radius);
        }

        // ---------- 검수 레일(P-228) ----------

        // 오른쪽 끝에서 넣으면 왼쪽으로 흐르고, 왼쪽 끝에서 위로 꺾여 받는 자리로 간다.
        public static readonly Bounds RailIn = Box(0.1f, 0.3f, 0.7f, 2.05f, 1.6f, 2.7f);
        private const float _railRight = 1.1f, _railLeft = -9.9f, _railZ = 1.7f, _railEnd = 3.1f;
        public static Vector3 RailPoint(float progress)
        {
            const float across = _railRight - _railLeft, up = _railEnd - _railZ;
            float far = Mathf.Clamp01(progress) * (across + up);
            return far < across ? new Vector3(_railRight - far, 0.95f, _railZ) : new Vector3(_railLeft, 0.95f, _railZ + far - across);
        }
        public static readonly Bounds Scanner = Box(-6.6f, 0f, 0.7f, -3.4f, 1.85f, 2.7f);      // 때리거나 물건을 던져서 고치는 자리(P-233)
        public static readonly Vector3 ScannerTop = new Vector3(-5f, 1.5f, 1.7f);
        public static readonly Vector3 RailStand = new Vector3(2.4f, 0f, 1.7f);
        public static readonly Vector3 RailSpit = new Vector3(2.7f, GoodsHalf, 1.7f);

        // 레일 위에 선 사람을 싣고 가는 방향. 벨트 위가 아니면 0이다(SYS-09 91번).
        public static Vector3 BeltAt(Vector3 feet)
        {
            if (feet.y < 0.45f || feet.y > 0.95f) return Vector3.zero;
            if (feet.x > -10.7f && feet.x < 1.8f && feet.z > 0.85f && feet.z < 2.5f) return feet.x > _railLeft + 0.35f ? Vector3.left : Vector3.forward;
            return Vector3.zero;
        }

        // ---------- 받는 자리와 포장 테이블(P-228, P-234) ----------

        public const float TrayTop = 0.55f, TableTop = 0.3f, TableX = -9.9f;
        public const int TraySlots = 4, TableSlots = 4;
        public static Vector3 TraySlot(int slot) => new Vector3(slot % 2 == 0 ? -10.35f : -9.45f, TrayTop + GoodsHalf, slot < 2 ? 3.9f : 3.1f);
        public static readonly Vector3 TrayStand = new Vector3(-11.5f, 0f, 3.5f);
        public static readonly Vector3 TraySide = new Vector3(-11.7f, GoodsHalf, 3f);   // 꽉 찼을 때 떨어지는 바닥
        public static float TableZ(int slot) => 5.2f + slot * 1.5f;
        public static Vector3 TableSlot(int slot) => new Vector3(TableX, TableTop + BoxHalf, TableZ(slot));
        public static Bounds TableArea(int slot) => Box(-10.62f, TableTop - 0.05f, TableZ(slot) - 0.7f, -9.18f, 1.1f, TableZ(slot) + 0.7f);
        public static Vector3 TableStand(int slot) => new Vector3(-11.3f, 0f, TableZ(slot));   // 왼쪽에 서서 포장한다
        public static Vector3 TableBack(int slot) => new Vector3(-8.5f, 0f, TableZ(slot));     // 오른쪽에서 상자를 받고 빈 박스를 채운다

        public static readonly Vector3 SheetsLeft = new Vector3(-9.9f, 0f, 10.95f);            // 파랑 AI가 남은 접힌 박스를 두는 바닥

        // ---------- 채울 것 ----------

        public static readonly Bounds PaperPile = Box(1.25f, 0f, 9.35f, 2.95f, 0.85f, 11.05f), CartonPile = Box(3.85f, 0f, 8.55f, 6.55f, 0.95f, 10.65f), WrapPile = Box(-15.65f, 0f, 8.55f, -13.75f, 1f, 9.85f);
        public static readonly Vector3 CartonStand = new Vector3(3.3f, 0f, 9f);

        // ---------- 트럭 ----------

        public const int Lanes = 3;
        // 짐칸 안쪽: 폭 2.45m, 깊이 5.4m, 높이 2.5m. 맵에 세워 둔 트럭의 짐칸 크기다(P-205). 바닥 높이는 0.78m이고 경사판으로 올라간다.
        // 안쪽 PileDepth는 다른 센터에서 실은 더미가 막고 있다(P-215). BedEnd는 그 더미의 앞면이라, 우리가 쓰는 깊이는 1.6m다.
        public const float BedHalf = 1.225f, BedFloor = 0.78f, BedHeight = 2.5f, TruckBack = 15.4f, BedDepth = 5.4f, PileDepth = 3.8f, BedEnd = TruckBack + BedDepth - PileDepth;
        public const float RampFoot = 13.8f, RampHalf = 1.05f;
        public static float LaneX(int lane) => -6.7f + lane * 2.7f;
        public static Vector3 TruckStand(int lane) => new Vector3(LaneX(lane), 0f, 13.1f);
        public static readonly Vector3 OnTheRoad = new Vector3(0f, 30f, 40f);   // 실려 간 사람의 판 위치. 아무것도 닿지 않는 곳이다(P-262)
        public static Vector3 RampTop(int lane) => new Vector3(LaneX(lane), BedFloor, TruckBack - 0.35f);
        // 문이 닫힌 짐칸 안에 있는지. 발 위치로 본다.
        public static bool Inside(int lane, Vector3 p) => p.y > BedFloor - 0.2f && p.y < BedFloor + BedHeight && p.z >= TruckBack && p.z < TruckBack + BedDepth && Mathf.Abs(p.x - LaneX(lane)) <= BedHalf;
        public static Bounds Bed(int lane) => Box(LaneX(lane) - BedHalf, BedFloor - 0.15f, TruckBack - 0.05f, LaneX(lane) + BedHalf, BedFloor + BedHeight, BedEnd);

        private static Bounds Box(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }
    }
}
