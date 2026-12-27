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

        // 막는 것. 조준이 그 너머에 닿지 않고, 던진 물건이 튕긴다. 높은 무더기는 물건이 얹혀 있어 넣지 않는다(Mounds).
        public static readonly Bounds[] Solids =
        {
            Box(-20.4f, 0f, 15f, -8f, 10f, 15.4f), Box(0f, 0f, 15f, 8f, 10f, 15.4f), Box(9.24f, 0f, 15f, 20.4f, 10f, 15.4f), Box(8f, 2.3f, 15f, 9.24f, 10f, 15.4f),
            Box(-20.4f, 0f, -15.4f, 20.4f, 10f, -15f), Box(-20.4f, 0f, -15f, -20f, 10f, 15f), Box(20f, 0f, -15f, 20.4f, 10f, 15f),
            Box(-13.6f, 0f, -0.45f, -12.4f, 1f, 0.45f),       // 인쇄기
            Box(-7.74f, 0.3f, -0.95f, -7.66f, 1.65f, 0.95f),  // 게시판
            Box(-11.3f, 0f, 0.2f, -9.7f, 0.6f, 6.9f), Box(-11.3f, 0f, 2.5f, -9.7f, 1.85f, 4.7f),   // 레일과 덮개
            Box(12.4f, 0f, 7f, 12.75f, 4f, 15f),              // 사물함 칸막이
            Box(19.1f, 0f, 3.7f, 19.8f, 1.5f, 7.9f), Box(19.1f, 0f, 9.5f, 19.8f, 1.5f, 13.7f),     // 사물함
            Box(12.65f, 0f, 7f, 14.15f, 1.5f, 8.5f), Box(27f, 0f, 14.3f, 28.5f, 1.5f, 15.8f),      // 숨을 상자 더미
            Box(20.4f, 0f, 11.5f, VendorFront, 1.7f, 12.6f), Box(20.4f, 0f, 10f, VendorFront, 1.7f, 11.1f),   // 자판기
        };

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

        // ---------- 사물함과 빠루(SYS-11) ----------

        // 사물함 12칸. 오른쪽 벽에 6칸씩 두 줄이고 앞이 왼쪽(x-)을 본다.
        public const int LockerCount = 12;
        public const float LockerFront = 19.06f;
        public static float LockerZ(int index) => (index < 6 ? 3.7f : 9.5f) + 0.35f + index % 6 * 0.7f;
        public static Bounds Locker(int index) => Box(LockerFront, 0f, LockerZ(index) - 0.34f, 19.8f, 1.5f, LockerZ(index) + 0.34f);
        public static Vector3 LockerInside(int index) => new Vector3(19.38f, 0.8f, LockerZ(index));
        public static readonly Vector3[] LockerStands = { new Vector3(18.2f, 0f, 5.8f), new Vector3(18.2f, 0f, 11.6f) };   // 쉬는 AI가 가끔 서 있는 자리

        public const float CrowbarHalf = 0.05f;
        // 앞의 CrowbarRooms개는 센터 안, 나머지는 밖이다. 쉬는 시간마다 안에 하나, 밖에 하나 놓인다(P-218).
        public const int CrowbarRooms = 5;
        public static readonly Vector3[] CrowbarSpots =
        {
            new Vector3(-18.7f, 0f, -13.6f), new Vector3(18.4f, 0f, -13.4f), new Vector3(-18.6f, 0f, 12.8f), new Vector3(18.6f, 0f, 0f), new Vector3(13.4f, 0f, 9.6f),
            new Vector3(-34f, 0f, 18.9f), new Vector3(-14.6f, 0f, 54f), new Vector3(39.3f, 0f, 48.7f), new Vector3(20.8f, 0f, -14.2f),
        };

        // 떨어진 것을 집을 수 없는 자리: 트럭 자리, 버스 밑, 막는 것 안
        private static readonly Bounds _bus = Box(12.5f, -1f, 18.1f, 22.4f, 3f, 20.8f);
        // trucks: 트럭이 와 있다. 쉬는 시간에는 트럭 자리가 빈 마당이라 걸어 다닌다.
        public static bool OutOfReach(Vector3 p, bool trucks)
        {
            if (_bus.Contains(p) || (trucks && p.x > DockLeft && p.x < DockRight && p.z > DockFront && p.z < 27f)) return true;
            foreach (var solid in Solids) if (solid.Contains(p)) return true;
            return false;
        }

        // ---------- 퇴근(SYS-16) ----------

        public static readonly Vector3 SackSpot = new Vector3(-4f, 0f, 19f);   // 큰 셔터 앞
        public static readonly Bounds BusDoor = Box(12.9f, 0.1f, 20.2f, 14.7f, 2.4f, 21.3f);   // 버스의 문. 건물 반대쪽에 있다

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

        // ---------- 인쇄기, 게시판, 카드 ----------

        public static readonly Bounds Printer = Box(-13.65f, 0f, -0.75f, -12.35f, 1.15f, 0.5f);
        public static readonly Vector3 PrinterSlot = new Vector3(-13f, 0.68f, -0.52f);
        public const float TerminalHeight = 0.68f;   // 이보다 위를 보면 송장 기계의 자판, 아래를 보면 매달린 송장
        public static readonly Vector3 PrinterStand = new Vector3(-13f, 0f, -1.4f);
        // 게시판은 레일과 나란히 서고 양쪽 면이 같다(P-203). 왼쪽 면은 레일에 물건을 올리는 사람이, 오른쪽 면은 상자를 나르는 사람이 본다.
        public static readonly Bounds Board = Box(-7.86f, 0.4f, -1.05f, -7.54f, 1.7f, 1.05f);
        public static readonly Vector3 BoardMiddle = new Vector3(-7.7f, 0f, 0f);
        public const int BoardSlots = 20;
        // 다섯 칸씩 네 줄. 한 장이 양쪽 면에 같이 보인다. 레일 쪽에서 보아 왼쪽 위부터 찬다.
        public static Vector3 BoardSlot(int slot) => new Vector3(-7.7f, 1.41f - (slot / 5) * 0.24f, 0.68f - (slot % 5) * 0.34f);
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

        // ---------- 레일 ----------

        public static readonly Bounds RailIn = Box(-11.4f, 0.3f, -0.05f, -9.6f, 1.6f, 2.3f);
        public static Vector3 RailPoint(float progress) => new Vector3(-10.5f, 0.95f, Mathf.Lerp(0.5f, 6.6f, progress));
        public static readonly Bounds RailBody = Box(-11.3f, 0f, 0.2f, -9.7f, 1.85f, 6.9f);   // 때려서 고치는 자리(P-226)
        public static readonly Vector3 Packer = new Vector3(-10.5f, 1.5f, 3.6f);              // 포장 기계의 덮개
        public static readonly Vector3 RailStand = new Vector3(-10.5f, 0f, -0.8f);
        public static readonly Vector3 RailSpit = new Vector3(-10.5f, GoodsHalf, -1.3f);
        public static readonly Vector3 RailOut = new Vector3(-10.5f, 0.95f, 6.9f);
        public const float SpillLeft = -12.8f, SpillRight = -8.2f, SpillBottom = 7.3f, SpillTop = 11.1f;
        public static bool InSpill(Vector3 p) => p.x > SpillLeft - 0.3f && p.x < SpillRight + 0.3f && p.z > SpillBottom - 0.3f && p.z < SpillTop + 0.3f;

        // ---------- 트럭 ----------

        public const int Lanes = 3;
        // 짐칸 안쪽: 폭 2.45m, 깊이 5.4m, 높이 2.5m. 맵에 세워 둔 트럭의 짐칸 크기다(P-205). 바닥 높이는 0.78m이고 경사판으로 올라간다.
        // 안쪽 PileDepth는 다른 센터에서 실은 더미가 막고 있다(P-215). BedEnd는 그 더미의 앞면이라, 우리가 쓰는 깊이는 1.6m다.
        public const float BedHalf = 1.225f, BedFloor = 0.78f, BedHeight = 2.5f, TruckBack = 15.4f, BedDepth = 5.4f, PileDepth = 3.8f, BedEnd = TruckBack + BedDepth - PileDepth;
        public const float RampFoot = 13.8f, RampHalf = 1.05f;
        public static float LaneX(int lane) => -6.7f + lane * 2.7f;
        public static Vector3 TruckStand(int lane) => new Vector3(LaneX(lane), 0f, 13.1f);
        public static Bounds Bed(int lane) => Box(LaneX(lane) - BedHalf, BedFloor - 0.15f, TruckBack - 0.05f, LaneX(lane) + BedHalf, BedFloor + BedHeight, BedEnd);

        private static Bounds Box(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }
    }
}
