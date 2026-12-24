using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    // 게임 화면의 모양. 아트 담당의 테스트 씬(WarehouseLook)이 보여 주던 저해상도 화면을 게임 카메라에 그대로 쓴다.
    // 게임 카메라가 세로 InternalHeight 픽셀의 작은 그림에 그리고, 두 번째 카메라가 그 그림을 점 그대로 키워 화면에 낸다.
    // WarehouseLook을 쓰지 않는 까닭: 카메라를 정해진 구도로 옮기고 숫자·T·P·B·V·R 키로 화면과 시간을 바꾸는 확인용이라 게임 조작과 부딪힌다.
    // 값(파이프라인, 안개)은 씬을 만들 때 WarehouseLook에서 옮겨 적는다(HamsterSceneBuilder). 해상도와 레트로 여부는 Q-14에서 정한다.
    public sealed class GameLook : MonoBehaviour
    {
        public const int ScreenLayer = 2;           // Ignore Raycast. 화면에 내는 판만 이 레이어로 그린다. 게임 카메라는 이 레이어를 그리지 않는다

        public Camera Lens;                         // 게임 카메라
        public UniversalRenderPipelineAsset Pipeline;
        public Material ScreenMaterial;
        public bool Retro = true;                   // 켜면 Warehouse_Retro, 끄면 Warehouse_Standard 렌더러
        [Tooltip("게임 화면의 세로 픽셀. 0이면 화면 그대로")]
        public int InternalHeight = 360;
        public float IndoorHaze = 0.0047f, OutdoorHaze = 0.0029f;
        public Color IndoorMist = new Color(0.8941f, 0.7961f, 0.6627f);
        public Color OutdoorMist = new Color(0.67f, 0.8f, 0.9f);
        public Bounds Building = new Bounds(new Vector3(0f, 5f, 0f), new Vector3(40f, 10.5f, 30f));   // 센터 안. 안과 밖의 안개가 다르다

        [System.NonSerialized] public System.Func<Color, Color> Haze;   // 안개색을 바꾼다(인트로의 새벽). 없으면 그대로

        [System.NonSerialized] public float Smother;   // 담배 연기에 묻힌 정도 0~1. 1이면 1m 앞까지만 보인다(BossView)
        private const float _smotherHaze = 1.5f;
        private static readonly Color _smotherMist = new Color(0.72f, 0.72f, 0.75f);

        private RenderPipelineAsset _previous;
        private bool _swapped;
        private Camera _output;
        private Transform _surface;
        private Material _display;
        private RenderTexture _frame;
        private float _outdoor = -1f;               // 0 안, 1 밖. 문을 지날 때 부드럽게 바뀐다

        private void OnEnable()
        {
            if (Lens == null || Pipeline == null || ScreenMaterial == null)
            {
                Debug.LogError("GameLook에 카메라나 아트 파이프라인이 없습니다. 메뉴 Hamster > 씬 만들기로 씬을 다시 만드세요.", this);
                enabled = false;
                return;
            }
            if (QualitySettings.renderPipeline != Pipeline)
            {
                _previous = QualitySettings.renderPipeline;
                QualitySettings.renderPipeline = Pipeline;
                _swapped = true;
            }
            Lens.GetUniversalAdditionalCameraData().SetRenderer(Retro ? 1 : 0);
            CreateOutput();
        }

        private void CreateOutput()
        {
            var go = new GameObject("Screen output");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, -200f, 0f);
            _output = go.AddComponent<Camera>();
            _output.orthographic = true;
            _output.orthographicSize = 1f;
            _output.nearClipPlane = 0.01f;
            _output.farClipPlane = 0.5f;
            _output.clearFlags = CameraClearFlags.SolidColor;
            _output.backgroundColor = Color.black;
            _output.allowHDR = false;
            _output.allowMSAA = false;
            _output.cullingMask = 1 << ScreenLayer;
            _output.depth = 5f;
            var data = _output.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.SetRenderer(2);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Screen";
            quad.layer = ScreenLayer;
            Destroy(quad.GetComponent<Collider>());
            _surface = quad.transform;
            _surface.SetParent(go.transform, false);
            _surface.localPosition = Vector3.forward * 0.1f;
            _display = new Material(ScreenMaterial);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = _display;
        }

        private void LateUpdate()
        {
            if (Lens == null) return;
            UpdateFrame(Screen.width, Screen.height);
            UpdateMist();
        }

        private void UpdateFrame(int width, int height)
        {
            if (width < 1 || height < 1) return;
            float aspect = (float)width / height;
            int h = InternalHeight > 0 ? InternalHeight : height;
            int w = Mathf.Max(1, Mathf.RoundToInt(h * aspect));
            if (_frame == null || _frame.width != w || _frame.height != h)
            {
                ReleaseFrame();
                _frame = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = "Game frame", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                };
                _frame.Create();
                Lens.targetTexture = _frame;
                _display.SetTexture("_BaseMap", _frame);
            }
            Lens.aspect = aspect;
            _output.aspect = aspect;
            _surface.localScale = new Vector3(2f * aspect, 2f, 1f);
        }

        // 안개는 활성 씬의 설정이다. 0_Start가 아직 활성 씬이면 기다린다.
        private void UpdateMist()
        {
            if (gameObject.scene != SceneManager.GetActiveScene()) return;
            float target = Building.Contains(Lens.transform.position) ? 0f : 1f;
            _outdoor = _outdoor < 0f ? target : Mathf.MoveTowards(_outdoor, target, Time.deltaTime * 2f);
            RenderSettings.fogDensity = Mathf.Lerp(IndoorHaze, OutdoorHaze, _outdoor);
            var mist = Color.Lerp(IndoorMist, OutdoorMist, _outdoor);
            if (Haze != null) mist = Haze(mist);
            RenderSettings.fogColor = Color.Lerp(mist, _smotherMist, Smother);
            if (Smother > 0f) RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, _smotherHaze, Smother * Smother);
        }

        private void ReleaseFrame()
        {
            if (_frame == null) return;
            if (Lens != null) Lens.targetTexture = null;
            _frame.Release();
            Destroy(_frame);
            _frame = null;
        }

        private void OnDisable()
        {
            ReleaseFrame();
            if (_output != null) Destroy(_output.gameObject);
            if (_display != null) Destroy(_display);
            if (_swapped && QualitySettings.renderPipeline == Pipeline) QualitySettings.renderPipeline = _previous;
            _swapped = false;
            _outdoor = -1f;
        }
    }
}
