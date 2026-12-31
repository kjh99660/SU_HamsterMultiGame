using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts
{
    // 흡연장과 캐릭터가 공유한다. 개별 입자나 연기 덩어리마다 게임 오브젝트를 만들지 않는다.
    internal sealed class SmokingProps
    {
        internal const float Radius = 0.0125f;
        internal const float Center = (0.130f - 0.015f) * 0.5f;
        private readonly MaterialPropertyBlock _variation = new MaterialPropertyBlock();
        private float _phase;
        private readonly GameObject _cigarette;
        private readonly Material _paper, _wisp, _cloud, _ring, _scorch;
        private readonly Mesh _quad, _billows, _torus;

        public SmokingProps(Material source)
        {
            _cigarette = Resources.Load<GameObject>("Smoke/Cigarette");
            _paper = new Material(source)
            {
                name = "Cigarette paper",
                mainTexture = Resources.Load<Texture2D>("Smoke/Cigarette_BaseColor"),
                mainTextureScale = Vector2.one,
                mainTextureOffset = Vector2.zero
            };
            _paper.SetColor("_BaseColor", Color.white);
            if (_paper.HasProperty("_Smoothness")) _paper.SetFloat("_Smoothness", 0.08f);
            if (_paper.HasProperty("_EmissionMap"))
            {
                _paper.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Smoke/Cigarette_Emission"));
                _paper.SetColor("_EmissionColor", new Color(1.1f, 0.18f, 0.016f));
                _paper.EnableKeyword("_EMISSION");
            }
            var shader = Resources.Load<Shader>("Smoke/TobaccoSmoke");
            _wisp = Effect("WISP");
            _cloud = Effect("BILLOWS");
            _ring = Effect("VORTEX");
            _scorch = Effect("SCORCH");
            _quad = Billboards(1);
            _billows = Billboards(32);
            _torus = SmokeRing();

            Material Effect(string keyword)
            {
                var material = new Material(shader) { name = "Smoke " + keyword };
                material.EnableKeyword(keyword);
                return material;
            }
        }

        public void Dispose()
        {
            Object.Destroy(_paper);
            Object.Destroy(_wisp);
            Object.Destroy(_cloud);
            Object.Destroy(_ring);
            Object.Destroy(_scorch);
            Object.Destroy(_quad);
            Object.Destroy(_billows);
            Object.Destroy(_torus);
        }

        // 담배 끝은 로컬 +Z 방향이다. 불씨에서 올라오는 연기는 카메라마다 그쪽을 향한다.
        public void Cigarette(Transform parent, float plume = 1f)
        {
            var prop = Object.Instantiate(_cigarette, parent, false);
            // FBX의 불씨는 Unity에서 -Z다. 필터 쪽 피벗을 그대로 두고 입 밖을 향하게 한다.
            prop.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * prop.transform.localRotation;
            foreach (var renderer in prop.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterial = _paper;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (plume <= 0f) return;
            var smoke = new GameObject("Sidestream").transform;
            smoke.SetParent(parent, false);
            smoke.localPosition = Vector3.forward * 0.126f;
            smoke.localScale = Vector3.one * plume;
            _phase = Mathf.Repeat(_phase + 2.39996f, 20f);
            _variation.SetFloat("_Phase", _phase);
            Attach(smoke, _quad, _wisp).SetPropertyBlock(_variation);
        }

        public void Cloud(Transform root) => Attach(root, _billows, _cloud);
        public void Ring(Transform root) => Attach(root, _torus, _ring);
        public void Scorch(Transform root) => Attach(root, _quad, _scorch);

        private static MeshRenderer Attach(Transform root, Mesh mesh, Material material)
        {
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            return renderer;
        }

        // 사각형 중심을 원판 안에 분산한다. 셰이더에서 UV와 각 입자의 크기, 위상으로 면을 펼친다.
        private static Mesh Billboards(int count)
        {
            var points = new Vector3[count * 4];
            var uv = new Vector2[points.Length];
            var data = new Vector2[points.Length];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                float radius = Mathf.Sqrt((i + 0.5f) / count);
                float angle = i * 2.399963f;
                var center = new Vector3(Mathf.Cos(angle) * radius * 1.72f,
                    0.53f + (1f - radius) * 0.86f + (i % 3) * 0.37f, Mathf.Sin(angle) * radius * 1.72f);
                for (int j = 0; j < 4; j++)
                {
                    int v = 4 * i + j;
                    points[v] = count == 1 ? Vector3.zero : center;
                    uv[v] = new Vector2(j % 2, j / 2);
                    data[v] = new Vector2(1.85f + 0.24f * Mathf.Sin(angle), angle);
                }
                int t = 6 * i, k = 4 * i;
                triangles[t] = k;
                triangles[t + 1] = triangles[t + 3] = k + 2;
                triangles[t + 2] = triangles[t + 5] = k + 1;
                triangles[t + 4] = k + 3;
            }
            return new Mesh
            {
                name = count == 1 ? "Smoke quad" : "Smoke bank",
                vertices = points, uv = uv, uv2 = data, triangles = triangles,
                bounds = count == 1 ? new Bounds(Vector3.zero, Vector3.one * 1.2f)
                                    : new Bounds(Vector3.up, new Vector3(6f, 4.4f, 6f))
            };
        }

        // 하나로 이어진 연기 고리. 단면에 작은 굴곡을 주고 진행 방향으로 살짝 비튼다.
        private static Mesh SmokeRing()
        {
            const int around = 40, section = 8;
            var points = new Vector3[around * section];
            var triangles = new int[points.Length * 6];
            for (int i = 0; i < around; i++)
            {
                float a = i * 2f * Mathf.PI / around;
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                float rim = 0.39f + 0.011f * Mathf.Sin(5f * a);
                float width = 0.089f + 0.012f * Mathf.Sin(7f * a) + 0.009f * Mathf.Cos(3f * a);
                for (int j = 0; j < section; j++)
                {
                    float b = j * 2f * Mathf.PI / section;
                    int v = i * section + j, next = (i + 1) % around * section, top = (j + 1) % section;
                    points[v] = radial * (rim + width * Mathf.Cos(b))
                        + Vector3.forward * (width * Mathf.Sin(b) + 0.017f * Mathf.Sin(4f * a));
                    int t = v * 6;
                    triangles[t] = v;
                    triangles[t + 1] = triangles[t + 3] = next + j;
                    triangles[t + 2] = triangles[t + 5] = i * section + top;
                    triangles[t + 4] = next + top;
                }
            }
            var mesh = new Mesh { name = "Smoke vortex", vertices = points, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1.2f);
            return mesh;
        }
    }
}
