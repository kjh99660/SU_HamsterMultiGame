using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 1_Game에 맵 배치도(노션 LV-01, P-195)의 물건을 놓는다. HamsterSceneBuilder가 부른다.
// 좌표는 유니티와 같고 건물 한가운데가 (0, 0)이다. 여기에는 중간 발표(2026-12-28)까지의 것만 있다. 식당·곡식창고·지게차 자리는 1차에 더한다.
// 쓰는 것: 아트가 준 상자·벽판·팔레트(LowPolyWarehouseKit), 맵에 세워 둔 트럭, 맵의 재질.
// "Temp"가 붙은 것은 아직 모델이 없어 재질만 입힌 임시 모양이다. 모델이 오면 그 함수만 바꾼다.
// 규칙(집기, 붙이기, 싣기)이 쓸 자리 표시는 Spots 아래의 빈 오브젝트다.
public static class HamsterMapLayout
{
    private const string Kit = "Assets/TWELF_CreativeStudio/LowPolyWarehouseKit/Prefabs/";
    private const string Hall = "Assets/Sunflower/Warehouse/Materials/";
    private const string Yard = "Assets/Sunflower/Warehouse/Campus/";
    private const float BlockHeight = 2.5f;          // 점프로 못 넘게 막는 투명한 벽의 높이(LV-01 §7)
    private const int BlockLayer = 2;                // Ignore Raycast. 조준과 집기를 막지 않는다

    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static Transform _root, _blocks, _spots;

    public static void Build(Transform campus)
    {
        Materials.Clear();
        _root = new GameObject("Layout (LV-01)").transform;
        _blocks = Group("Blockers", _root);
        _spots = Group("Spots", _root);

        Printer();
        Board();
        Pile();
        Rail();
        Trucks(campus);
        WallThings();
        Lockers();
        HidingStack("Hiding stack - lockers", new Vector3(13.4f, 0f, 7.75f), 0f);
        HidingStack("Hiding stack - smoking", new Vector3(27.75f, 0f, 15.05f), 12f);
        VendingMachines();
        SmokingArea();
        Crowbars();
        Boundary();
    }

    // ---------- 일하는 곳 ----------

    private static void Printer()
    {
        var p = Group("Printer (Temp)", _root, new Vector3(-13f, 0f, 0f));
        Box("Body", p, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 0.9f), Mat("Lagoon"));
        Box("Head", p, new Vector3(0f, 0.92f, 0.1f), new Vector3(1f, 0.24f, 0.6f), Mat("Graphite"));
        Box("Slot", p, new Vector3(0f, 0.72f, -0.46f), new Vector3(0.6f, 0.06f, 0.04f), Mat("Graphite"), false);
        Box("Lamp", p, new Vector3(0.38f, 1.08f, 0.1f), new Vector3(0.1f, 0.08f, 0.1f), Mat("Safety"), false);
        Spot("Printer slot", new Vector3(-13f, 0.7f, -0.5f), 180f);
    }

    private static void Board()
    {
        // 레일과 나란히 세우고 양쪽 면을 같게 한다(P-203). 레일에 올리는 사람과 상자를 나르는 사람이 모두 본다.
        var p = Group("Board (Temp)", _root, new Vector3(-7.7f, 0f, 0f));
        p.localRotation = Quaternion.Euler(0f, 90f, 0f);
        foreach (float x in new[] { -0.95f, 0.95f }) Box("Post", p, new Vector3(x, 0.85f, 0f), new Vector3(0.1f, 1.7f, 0.1f), Mat("Steel"));
        Box("Panel", p, new Vector3(0f, 1.05f, 0f), new Vector3(1.9f, 1.1f, 0.08f), Mat("Oxide"));
        Box("Face", p, new Vector3(0f, 1.05f, -0.05f), new Vector3(1.78f, 0.98f, 0.02f), Mat("Ivory"), false);
        Box("Face back", p, new Vector3(0f, 1.05f, 0.05f), new Vector3(1.78f, 0.98f, 0.02f), Mat("Ivory"), false);
        Spot("Board rail side", new Vector3(-7.77f, 1.05f, 0f), 270f);
        Spot("Board truck side", new Vector3(-7.63f, 1.05f, 0f), 90f);
    }

    // 물건 더미의 바닥과 높은 무더기 8개. 집을 물건 70개는 근무 규칙이 만든다.
    private static void Pile()
    {
        var p = Group("Pile (Temp)", _root);
        Box("Sawdust floor", p, new Vector3(-4f, 0.012f, -8.15f), new Vector3(16f, 0.024f, 9.7f), Mat("Wheat"), false);
        var mounds = new[]
        {
            new Vector2(-10.5f, -5f), new Vector2(-4.5f, -5f), new Vector2(2.5f, -5f),
            new Vector2(-7.5f, -8.2f), new Vector2(-1f, -8.2f),
            new Vector2(-10.5f, -11.4f), new Vector2(-4.5f, -11.4f), new Vector2(2.5f, -11.4f),
        };
        for (int i = 0; i < mounds.Length; i++)
        {
            var at = new Vector3(mounds[i].x, 0f, mounds[i].y);
            float wide = 2.8f + 0.1f * (i % 3), deep = 2.8f + 0.1f * ((i + 1) % 3), high = 1.1f + 0.05f * (i * 3 % 5);   // 크기와 방향을 조금씩 다르게
            var mound = Shape("Mound " + (i + 1), PrimitiveType.Sphere, p, at, new Vector3(wide, high * 2f, deep), Mat(i % 2 == 0 ? "Wheat" : "Ivory"), false);
            mound.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
            // 올라가거나 지나갈 수 없다(P-197). 둥근 벽: 위쪽 둥근 끝이 BlockHeight에서 시작한다.
            var block = new GameObject("Mound " + (i + 1)) { layer = BlockLayer };
            block.transform.SetParent(_blocks, false);
            block.transform.localPosition = at;
            var capsule = block.AddComponent<CapsuleCollider>();
            capsule.radius = 1.4f;
            capsule.height = 6.3f;
            capsule.center = new Vector3(0f, BlockHeight + 1.4f - 3.15f, 0f);
            Spot("Mound " + (i + 1), at, 0f);
        }
    }

    private static void Rail()
    {
        var p = Group("Rail (Temp)", _root, new Vector3(-10.5f, 0f, 0f));
        const float start = 0.2f, end = 6.9f, middle = (start + end) * 0.5f, length = end - start;
        Box("Belt", p, new Vector3(0f, 0.56f, middle), new Vector3(1.4f, 0.08f, length), Mat("Rubber"), false);
        foreach (float x in new[] { -0.75f, 0.75f })
        {
            Box("Side", p, new Vector3(x, 0.55f, middle), new Vector3(0.1f, 0.22f, length), Mat("Gold"), false);
            for (int i = 0; i < 5; i++) Box("Leg", p, new Vector3(x, 0.22f, Mathf.Lerp(start + 0.2f, end - 0.2f, i / 4f)), new Vector3(0.1f, 0.44f, 0.1f), Mat("Steel"), false);
        }
        // 검수와 포장을 하는 덮개. 앞뒤로 벨트가 지나가는 구멍을 남긴다.
        foreach (float x in new[] { -0.75f, 0.75f }) Box("Packer side", p, new Vector3(x, 1.1f, 3.6f), new Vector3(0.12f, 1.2f, 2.2f), Mat("Lagoon"), false);
        Box("Packer roof", p, new Vector3(0f, 1.75f, 3.6f), new Vector3(1.62f, 0.14f, 2.2f), Mat("Lagoon"), false);
        Box("Packer lamp", p, new Vector3(0f, 1.88f, 2.7f), new Vector3(0.18f, 0.12f, 0.18f), Mat("Safety"), false);
        Block("Rail", new Vector3(-10.5f, 0f, middle), new Vector3(1.6f, BlockHeight, length));
        Spot("Rail in", new Vector3(-10.5f, 0.6f, 0.6f), 0f);
        Spot("Rail out", new Vector3(-10.5f, 0.6f, 6.9f), 0f);

        // 상자가 쏟아지는 자리. 바닥 선만 긋고 비워 둔다(P-193).
        var zone = Group("Spill zone", _root, new Vector3(-10.5f, 0f, 9.2f));
        foreach (float z in new[] { -1.9f, 1.9f }) Box("Line", zone, new Vector3(0f, 0.008f, z), new Vector3(4.6f, 0.016f, 0.1f), Mat("Gold"), false);
        foreach (float x in new[] { -2.3f, 2.3f }) Box("Line", zone, new Vector3(x, 0.008f, 0f), new Vector3(0.1f, 0.016f, 3.9f), Mat("Gold"), false);
        Spot("Spill centre", new Vector3(-10.5f, 0f, 9.2f), 0f);
    }

    // 트럭 3대. 맵에 세워 둔 트럭을 베껴 뒤로 댄다. 속이 빈 짐칸과 문, 경사판은 실행할 때 TruckModel이 만든다(P-205).
    private const float TruckBack = 15.4f;

    private static void Trucks(Transform campus)
    {
        var source = campus.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Box truck");
        if (source == null) Debug.LogWarning("맵에서 Box truck을 찾지 못해 트럭은 짐칸만 보입니다.");
        float[] lanes = { -6.7f, -4f, -1.3f };
        for (int i = 0; i < lanes.Length; i++)
        {
            var p = Group("Truck " + (i + 1), _root, new Vector3(lanes[i], 0f, TruckBack));
            Plate(p, i + 1);
            Spot("Truck bed " + (i + 1), new Vector3(lanes[i], 0.78f, TruckBack + 0.5f), 0f);
            if (source == null) continue;
            var truck = Object.Instantiate(source.gameObject, p);
            truck.name = "Box truck";
            truck.transform.localPosition = new Vector3(0f, 0f, 3.77f);
            truck.transform.localRotation = Quaternion.identity;
            truck.transform.localScale = Vector3.one;
        }
    }

    // 트럭 위의 번호판(높이 3.7~4.7m). 숫자는 막대 일곱 개로 만든다.
    private static void Plate(Transform truck, int number)
    {
        var p = Group("Number " + number, truck, new Vector3(0f, 4.2f, 0.25f));
        foreach (float x in new[] { -0.4f, 0.4f }) Box("Post", p, new Vector3(x, -0.62f, 0.1f), new Vector3(0.08f, 0.3f, 0.08f), Mat("Graphite"), false);
        Box("Plate", p, Vector3.zero, new Vector3(1.1f, 1f, 0.08f), Mat("Gold"), false);
        // 막대: 위, 오른쪽 위, 오른쪽 아래, 아래, 왼쪽 아래, 왼쪽 위, 가운데
        string[] on = { "", "0110000", "1101101", "1111001" };
        var at = new[] { new Vector2(0f, 0.34f), new Vector2(0.2f, 0.17f), new Vector2(0.2f, -0.17f), new Vector2(0f, -0.34f), new Vector2(-0.2f, -0.17f), new Vector2(-0.2f, 0.17f), Vector2.zero };
        for (int i = 0; i < at.Length; i++)
        {
            if (on[number][i] != '1') continue;
            bool flat = i == 0 || i == 3 || i == 6;
            float shift = number == 1 ? -0.2f : 0f;   // 1은 가운데로
            Box("Bar", p, new Vector3(at[i].x + shift, at[i].y, -0.05f), flat ? new Vector3(0.5f, 0.11f, 0.03f) : new Vector3(0.11f, 0.42f, 0.03f), Mat("Graphite"), false);
        }
    }

    // 위쪽 벽(안쪽 면 z 15)에 거는 것과 의자
    private static void WallThings()
    {
        var goal = Group("Truck goal pictures (Temp)", _root);   // 보낼 트럭 수. 한 대 보낼 때마다 불이 켜진다(P-129)
        for (int i = 0; i < 7; i++)
        {
            var p = Group("Picture " + (i + 1), goal, new Vector3(-15.1f + i * 0.7f, 2.55f, 14.93f));
            Box("Frame", p, Vector3.zero, new Vector3(0.62f, 0.7f, 0.05f), Mat("Graphite"), false);
            Box("Cargo", p, new Vector3(-0.08f, 0.04f, -0.04f), new Vector3(0.32f, 0.26f, 0.03f), Mat("Steel"), false);
            Box("Cab", p, new Vector3(0.17f, -0.01f, -0.04f), new Vector3(0.14f, 0.16f, 0.03f), Mat("Steel"), false);
            foreach (float x in new[] { -0.14f, 0.14f }) Box("Wheel", p, new Vector3(x, -0.13f, -0.04f), new Vector3(0.09f, 0.09f, 0.03f), Mat("Steel"), false);
        }

        var bell = Group("Bell (Temp)", _root, new Vector3(-9.2f, 2.8f, 14.88f));
        Shape("Dome", PrimitiveType.Sphere, bell, new Vector3(0f, 0f, -0.05f), new Vector3(0.42f, 0.42f, 0.24f), Mat("Gold"), false);
        Box("Mount", bell, new Vector3(0f, 0f, 0.07f), new Vector3(0.18f, 0.5f, 0.08f), Mat("Graphite"), false);

        var clock = Group("Time card machine (Temp)", _root, new Vector3(7.2f, 0f, 14.86f));
        Box("Body", clock, new Vector3(0f, 0.95f, 0f), new Vector3(0.44f, 0.6f, 0.24f), Mat("Lagoon"));
        Box("Dial", clock, new Vector3(0f, 1.08f, -0.13f), new Vector3(0.26f, 0.2f, 0.02f), Mat("Ivory"), false);
        Box("Slot", clock, new Vector3(0f, 0.82f, -0.13f), new Vector3(0.24f, 0.04f, 0.02f), Mat("Graphite"), false);
        Spot("Time card", new Vector3(7.2f, 0.95f, 14.7f), 180f);

        var chairs = Group("Chairs (Temp)", _root);
        foreach (float x in new[] { 3.3f, 4.4f, 5.5f })
        {
            var p = Group("Chair", chairs, new Vector3(x, 0f, 14.25f));
            Box("Seat", p, new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.1f, 0.8f), Mat("Oxide"));
            Box("Back", p, new Vector3(0f, 0.65f, 0.36f), new Vector3(0.8f, 0.6f, 0.08f), Mat("Oxide"));
            foreach (float s in new[] { -0.32f, 0.32f }) Box("Leg", p, new Vector3(s, 0.13f, 0f), new Vector3(0.08f, 0.26f, 0.66f), Mat("Steel"), false);
            Spot("Chair", new Vector3(x, 0.35f, 14.1f), 180f);
        }
    }

    // ---------- 쉬는 곳 ----------

    private static void Lockers()
    {
        var p = Group("Lockers (Temp)", _root);
        for (int i = 0; i < 12; i++)
        {
            float z = (i < 6 ? 3.7f : 9.5f) + 0.35f + (i % 6) * 0.7f;
            var one = Group("Locker " + (i + 1), p, new Vector3(19.45f, 0f, z));
            Box("Body", one, new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 1.5f, 0.68f), Mat("CloudBlue"));
            Box("Door", one, new Vector3(-0.36f, 0.76f, 0f), new Vector3(0.03f, 1.38f, 0.6f), Mat("Lagoon"), false);
            Box("Handle", one, new Vector3(-0.39f, 0.75f, 0.2f), new Vector3(0.04f, 0.16f, 0.05f), Mat("Gold"), false);
            Spot("Locker " + (i + 1), new Vector3(19.05f, 0.75f, z), 270f);
        }
        // 칸막이: 아트의 4m 벽판 2장. 아래쪽(z 7)이 트여 있다.
        foreach (float z in new[] { 9f, 13f })
        {
            var wall = Prefab("Modular/SM_Wall_4m", _root, new Vector3(12.5f, 0f, z), 90f);
            if (wall != null) wall.name = "Locker partition";
        }
    }

    // 숨을 상자 더미(1.5 × 1.5 × 1.5m). 아트의 상자를 0.75m로 키워 2 × 2 × 2로 쌓는다.
    private static void HidingStack(string name, Vector3 at, float yaw)
    {
        var p = Group(name, _root, at);
        p.localRotation = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i < 8; i++)
        {
            var box = Prefab("Props/SM_Box_Cardboard_Medium", p, new Vector3((i % 2) * 0.75f - 0.375f, (i / 4) * 0.75f, (i / 2 % 2) * 0.75f - 0.375f), 0f);
            if (box == null) return;
            box.localScale = new Vector3(0.74f / 0.6f, 0.75f / 0.453f, 0.74f / 0.454f);
            var rigid = box.GetComponent<Rigidbody>();
            if (rigid != null) rigid.isKinematic = true;   // 무너지지 않는 장식이다
        }
    }

    private static void VendingMachines()
    {
        foreach (float z in new[] { 12.05f, 10.55f })
        {
            var p = Group("Vending machine (Temp)", _root, new Vector3(20.95f, 0f, z));   // 앞이 오른쪽(x+)을 본다
            Box("Body", p, new Vector3(0f, 0.85f, 0f), new Vector3(0.86f, 1.7f, 1.1f), Mat("Berry"));
            Box("Window", p, new Vector3(0.44f, 1.1f, -0.12f), new Vector3(0.03f, 0.9f, 0.72f), Mat("CloudBlue"), false);
            Box("Button", p, new Vector3(0.44f, 1f, 0.38f), new Vector3(0.05f, 0.14f, 0.12f), Mat("Gold"), false);
            Box("Tray", p, new Vector3(0.44f, 0.32f, -0.12f), new Vector3(0.04f, 0.24f, 0.62f), Mat("Graphite"), false);
            Spot("Vending button", new Vector3(21.43f, 1f, z + 0.38f), 90f);
            Spot("Vending tray", new Vector3(21.6f, 0.1f, z - 0.12f), 90f);
        }
    }

    // 흡연장 울타리(x 26~36, z 3~13). 입구는 왼쪽 z 7.0~9.5
    private static void SmokingArea()
    {
        var p = Group("Smoking area (Temp)", _root);
        Fence(p, new Vector3(26f, 0f, 3f), new Vector3(36f, 0f, 3f));
        Fence(p, new Vector3(36f, 0f, 3f), new Vector3(36f, 0f, 13f));
        Fence(p, new Vector3(36f, 0f, 13f), new Vector3(26f, 0f, 13f));
        Fence(p, new Vector3(26f, 0f, 13f), new Vector3(26f, 0f, 9.5f));
        Fence(p, new Vector3(26f, 0f, 7f), new Vector3(26f, 0f, 3f));
        Box("Ground", p, new Vector3(31f, 0f, 8f), new Vector3(10f, 0.03f, 10f), Mat("Kerb"), false);
        Shape("Ashtray", PrimitiveType.Cylinder, p, new Vector3(29f, 0.35f, 10.6f), new Vector3(0.34f, 0.35f, 0.34f), Mat("Steel"), true);
        Spot("Smoking boss", new Vector3(34f, 0f, 8f), 270f);
        Spot("Smoker 1", new Vector3(28.2f, 0f, 11.4f), 130f);
        Spot("Smoker 2", new Vector3(29.6f, 0f, 11.8f), 200f);
        Spot("Smoker 3", new Vector3(28.4f, 0f, 4.6f), 20f);
        Spot("Smoking respawn", new Vector3(24.9f, 0f, 8.25f), 270f);
    }

    private static void Fence(Transform parent, Vector3 a, Vector3 b)
    {
        var way = b - a;
        float length = way.magnitude;
        var p = Group("Fence", parent, (a + b) * 0.5f);
        p.localRotation = Quaternion.LookRotation(way);
        int posts = Mathf.Max(1, Mathf.CeilToInt(length / 2.5f));
        for (int i = 0; i <= posts; i++) Box("Post", p, new Vector3(0f, 0.6f, Mathf.Lerp(-length * 0.5f, length * 0.5f, (float)i / posts)), new Vector3(0.1f, 1.2f, 0.1f), Mat("Graphite"), false);
        foreach (float y in new[] { 0.35f, 0.72f, 1.09f }) Box("Rail", p, new Vector3(0f, y, 0f), new Vector3(0.05f, 0.14f, length), Mat("Steel"), false);
        var size = Mathf.Abs(way.x) > Mathf.Abs(way.z) ? new Vector3(length + 0.2f, BlockHeight, 0.2f) : new Vector3(0.2f, BlockHeight, length + 0.2f);
        Block("Smoking fence", (a + b) * 0.5f, size);
    }

    // 쉬는 시간마다 빠루가 센터 안의 다섯 곳 가운데 하나, 밖의 네 곳 가운데 하나에 놓인다(P-119, P-218). 자리 표시만 한다.
    private static void Crowbars()
    {
        Vector3[] at = { new Vector3(-18.7f, 0f, -13.6f), new Vector3(18.4f, 0f, -13.4f), new Vector3(-18.6f, 0f, 12.8f), new Vector3(18.6f, 0f, 0f), new Vector3(13.4f, 0f, 9.6f), new Vector3(-34f, 0f, 18.9f), new Vector3(-14.6f, 0f, 54f), new Vector3(39.3f, 0f, 48.7f), new Vector3(20.8f, 0f, -14.2f) };
        for (int i = 0; i < at.Length; i++) Spot("Crowbar " + (i + 1), at[i], 0f);
    }

    // 맵 둘레. 울타리와 정문에는 부딪히는 판정이 없어서 투명한 벽을 세운다. 울타리는 x ±44, z 57.7에 있고(메시에서 잰 값) 마당은 z -30에서 끝난다.
    private static void Boundary()
    {
        const float left = -43.6f, right = 43.6f, bottom = -28.8f, top = 57.2f;
        float width = right - left, depth = top - bottom, middle = (bottom + top) * 0.5f;
        Block("Map left", new Vector3(left - 0.5f, 0f, middle), new Vector3(1f, BlockHeight, depth + 2f));
        Block("Map right", new Vector3(right + 0.5f, 0f, middle), new Vector3(1f, BlockHeight, depth + 2f));
        Block("Map bottom", new Vector3(0f, 0f, bottom - 0.5f), new Vector3(width + 2f, BlockHeight, 1f));
        Block("Map top", new Vector3(0f, 0f, top + 0.5f), new Vector3(width + 2f, BlockHeight, 1f));
    }

    // ---------- 만드는 도구 ----------

    private static Transform Group(string name, Transform parent, Vector3 at = default)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        return t;
    }

    private static Transform Box(string name, Transform parent, Vector3 at, Vector3 size, Material material, bool solid = true) => Shape(name, PrimitiveType.Cube, parent, at, size, material, solid);

    private static Transform Shape(string name, PrimitiveType type, Transform parent, Vector3 at, Vector3 size, Material material, bool solid)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        go.transform.localScale = size;
        if (material != null) go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go.transform;
    }

    // 플레이어를 막는 보이지 않는 벽. at은 바닥 가운데다. 울타리처럼 땅에서 시작해 size.y까지 막는다.
    private static void Block(string name, Vector3 at, Vector3 size)
    {
        var go = new GameObject(name) { layer = BlockLayer };
        go.transform.SetParent(_blocks, false);
        go.transform.localPosition = at + Vector3.up * size.y * 0.5f;
        go.AddComponent<BoxCollider>().size = size;
    }

    private static void Spot(string name, Vector3 at, float yaw)
    {
        var t = Group(name, _spots, at);
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private static Transform Prefab(string path, Transform parent, Vector3 at, float yaw)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + path + ".prefab");
        if (asset == null)
        {
            Debug.LogWarning("아트 프리팹이 없습니다: " + Kit + path);
            return null;
        }
        var t = ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    private static Material Mat(string name)
    {
        if (Materials.TryGetValue(name, out var material)) return material;
        material = AssetDatabase.LoadAssetAtPath<Material>(Hall + name + ".mat");
        if (material == null) material = AssetDatabase.LoadAssetAtPath<Material>(Yard + name + ".mat");
        if (material == null) Debug.LogWarning("아트 재질이 없습니다: " + name);
        Materials[name] = material;
        return material;
    }
}
