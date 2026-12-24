using System.IO;
using System.Linq;
using Assets.Scripts;
using Sunflower;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 부팅 씬(0_Start)과 게임 씬(1_Game)을 만든다(DP StoreSceneBuilder의 자리).
// - 0_Start: 루트 Main 하나. Play하면 Main이 1_Game을 Additive로 연다.
// - 1_Game: 아트 담당의 맵 씬(ArtScene)을 열어 확인용 오브젝트를 빼고, 플레이어·게임 세션·배치도의 물건(HamsterMapLayout)을 더해 다른 이름으로 저장한다.
// 아트의 맵 씬은 고치지 않는다. 아트가 맵을 새로 주면 이 메뉴를 다시 실행한다. 1_Game에서 손으로 고친 내용은 사라지므로 고칠 것은 이 코드나 아트 씬에 한다.
// 두 씬을 Build Settings의 Scenes In Build에 0_Start, 1_Game 순서로 넣고, 지금 품질 단계의 렌더 파이프라인을 아트의 것으로 바꾼다(빌드에 셰이더가 들어가게).
public static class HamsterSceneBuilder
{
    public const string StartPath = "Assets/Scenes/0_Start.unity";
    public const string GamePath = Main.GameScene;
    public const string ArtScene = "Assets/Sunflower/Warehouse/Scenes/SC_ArtTest_Warehouse_Campus.unity";

    [MenuItem("Hamster/씬 만들기 (0_Start, 1_Game)")]
    private static void BuildFromMenu()
    {
        if (Application.isPlaying) return;
        if (!File.Exists(ArtScene))
        {
            EditorUtility.DisplayDialog("씬 만들기", $"아트의 맵 씬이 없습니다: {ArtScene}", "확인");
            return;
        }
        if ((File.Exists(StartPath) || File.Exists(GamePath)) &&
            !EditorUtility.DisplayDialog("씬 만들기", $"{StartPath}와 {GamePath}를 새로 만듭니다. 그 씬에서 손으로 고친 내용은 사라집니다. 아트의 맵 씬은 그대로 둡니다.", "만들기", "취소"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory("Assets/Scenes");

        if (!BuildGame()) return;
        BuildStart();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(StartPath, true),
            new EditorBuildSettingsScene(GamePath, true),
        };
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(StartPath, OpenSceneMode.Single);
        Debug.Log($"씬을 만들었습니다: {StartPath}, {GamePath}. 0_Start에서 Play합니다.");
    }

    private static bool BuildGame()
    {
        var scene = EditorSceneManager.OpenScene(ArtScene, OpenSceneMode.Single);
        var art = Object.FindFirstObjectByType<WarehouseLook>();
        var environment = Root(scene, "Environment");
        var campus = Root(scene, "Campus");
        if (art == null || art.lens == null || environment == null || campus == null)
        {
            Debug.LogError("아트의 맵 씬에서 WarehouseLook, Environment, Campus 가운데 하나를 찾지 못했습니다. 씬을 만들지 않았습니다.");
            return false;
        }

        // 카메라: 아트가 화면 설정을 해 둔 카메라를 그대로 게임 카메라로 쓴다. 타이틀에서는 이 자리(센터 안 구도)를 보여 준다.
        var camera = art.lens;
        camera.transform.SetParent(null, true);
        camera.gameObject.name = "Camera";
        camera.tag = "MainCamera";
        camera.nearClipPlane = 0.05f;
        camera.fieldOfView = 60f;                    // 세로 시야(DATA-04)

        var look = new GameObject("Look").AddComponent<GameLook>();
        look.Lens = camera;
        look.Pipeline = art.pipeline;
        look.ScreenMaterial = art.screenMaterial;
        look.Retro = art.preset == WarehouseLook.Look.D_RetroPSX;
        look.InternalHeight = (int)art.resolution;
        look.IndoorHaze = art.haze;
        look.OutdoorHaze = art.outdoorHaze;
        look.IndoorMist = art.indoorMist;
        look.OutdoorMist = art.outdoorMist;
        QualitySettings.renderPipeline = art.pipeline;

        // 아트가 고른 모양의 메시(A_Original이 아니면 다듬은 것)를 씬에 굳힌다. WarehouseLook이 Play할 때 바꾸던 것이다.
        foreach (var pair in art.variations)
        {
            if (pair.target == null) continue;
            var mesh = art.preset == WarehouseLook.Look.A_Original ? pair.original : pair.shaped;
            if (mesh == null) continue;
            pair.target.sharedMesh = mesh;
            if (PrefabUtility.IsPartOfPrefabInstance(pair.target)) PrefabUtility.RecordPrefabInstancePropertyModifications(pair.target);
        }

        // 확인용 오브젝트를 뺀다: 화면·시간을 바꾸는 키, 정해진 구도, 크기 견본.
        Object.DestroyImmediate(art.gameObject);
        foreach (var name in new[] { "Cameras", "TestObjects" })
        {
            var root = Root(scene, name);
            if (root != null) Object.DestroyImmediate(root.gameObject);
        }

        // 플레이어. 위치는 Play할 때 세션이 출발 자리로 옮긴다. 1인칭이라 내 몸은 그리지 않는다.
        var player = new GameObject("Player");
        player.transform.position = new Vector3(5.4f, 0f, 12.3f);
        var body = player.AddComponent<CharacterController>();
        body.height = PlayersView.BodyHeight;
        body.radius = PlayersView.BodyWidth * 0.5f;
        body.center = new Vector3(0f, PlayersView.BodyHeight * 0.5f, 0f);
        body.stepOffset = 0.25f;                     // 연석(0.2m)을 걸어 넘는다
        body.skinWidth = 0.035f;
        var controller = player.AddComponent<PlayerController>();
        controller.CameraPivot = camera.transform;

        var session = new GameObject("Game").AddComponent<GameSession>();
        session.Player = controller;

        AddDoors(environment, session);
        HamsterMapLayout.Build(campus);

        return EditorSceneManager.SaveScene(scene, GamePath);
    }

    // 큰 셔터와 직원 문을 움직이게 한다.
    private static void AddDoors(Transform environment, GameSession session)
    {
        var doors = environment.Find("Doors");
        var freight = doors != null ? doors.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Freight")) : null;
        var roll = freight != null ? freight.Find("Roll") : null;
        if (roll != null)
        {
            var shutter = freight.gameObject.AddComponent<ShutterView>();
            shutter.Session = session;
            shutter.Roll = roll;
        }
        else Debug.LogWarning("큰 셔터(Doors/Freight/Roll)를 찾지 못해 움직이지 않습니다.");

        var staff = doors != null ? doors.Find("Personnel") : null;
        var leaf = staff != null ? staff.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("SM_Door_Single")) : null;
        if (leaf != null)
        {
            var door = staff.gameObject.AddComponent<StaffDoorView>();
            door.Session = session;
            door.Leaf = leaf;
            door.Blocker = leaf.GetComponentInChildren<Collider>();
        }
        else Debug.LogWarning("직원 문(Doors/Personnel/SM_Door_Single)을 찾지 못해 열리지 않습니다.");
    }

    private static Transform Root(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == name) return root.transform;
        return null;
    }

    private static void BuildStart()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Main").AddComponent<Main>();
        EditorSceneManager.SaveScene(scene, StartPath);
    }
}
