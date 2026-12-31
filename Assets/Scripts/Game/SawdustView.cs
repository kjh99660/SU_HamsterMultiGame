using UnityEngine;

namespace Assets.Scripts
{
    // 고정된 바닥은 걷기에도 쓰고, 파내는 얇은 층과 날리는 조각만 화면에서 움직인다.
    internal sealed class SawdustView
    {
        private readonly Transform _root;
        private readonly Material _wood;
        private readonly Vector3[] _points = new Vector3[WorkMap.PileSlots];
        private readonly Vector3[] _normals = new Vector3[WorkMap.PileSlots];
        private readonly CoverPatch[] _patches = new CoverPatch[WorkMap.Mounds.Length];
        private readonly ParticleSystem _flakes;
        private readonly Mesh _shaving;

        public SawdustView(Transform layout, Material sample)
        {
            _root = Object.Instantiate(Resources.Load<GameObject>("Packing/Sawdust"), layout, false).transform;
            _root.name = "Sawdust";
            _wood = new Material(sample)
            {
                name = "Sawdust",
                mainTexture = Resources.Load<Texture2D>("Packing/Sawdust_BaseColor"),
                mainTextureScale = Vector2.one, mainTextureOffset = Vector2.zero
            };
            _wood.SetColor("_BaseColor", Color.white);
            _wood.SetFloat("_Smoothness", 0.04f);
            _wood.SetFloat("_Cull", 0f); // 말린 대팻밥은 양면이 보인다.
            foreach (var renderer in _root.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = _wood;
                if (renderer.name.EndsWith("_Loft"))
                    renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            }
            for (int m = 0; m < _patches.Length; m++)
            {
                var wall = layout.Find("Blockers/Mound " + (m + 1));
                if (wall == null) continue;
                wall.gameObject.SetActive(false);
                Object.Destroy(wall.gameObject);
            }

            Physics.SyncTransforms();
            var surfaces = _root.GetComponentsInChildren<MeshCollider>();
            for (int i = 0; i < _points.Length; i++)
            {
                var at = SawdustLayout.Slot(i);
                at.y = Surface(surfaces, at.x, at.z);
                _points[i] = at;
                // 물건 폭만큼 평균을 내서 톱밥 한 조각 때문에 물건이 기울지 않게 한다.
                const float r = 0.14f;
                _normals[i] = new Vector3(Surface(surfaces, at.x - r, at.z) - Surface(surfaces, at.x + r, at.z),
                    r * 2f, Surface(surfaces, at.x, at.z - r) - Surface(surfaces, at.x, at.z + r)).normalized;
            }
            _shaving = MakeShaving();
            for (int m = 0; m < _patches.Length; m++)
                _patches[m] = new CoverPatch(layout, _wood, surfaces, m, _points[SawdustLayout.DeepSlot(m)], _shaving);
            _flakes = MakeFlakes(layout, _wood, _shaving);
        }

        private static float Surface(MeshCollider[] surfaces, float x, float z)
        {
            float y = 0f;
            var ray = new Ray(new Vector3(x, 2f, z), Vector3.down);
            foreach (var surface in surfaces)
                if (surface.Raycast(ray, out var hit, 2f)) y = Mathf.Max(y, hit.point.y);
            return y;
        }

        public Quaternion Rest(SimThing thing, ref Vector3 to)
        {
            int slot = thing.Slot, k = slot % WorkMap.PerMound;
            bool loose = slot >= WorkMap.MoundSlots;
            bool deep = !loose && slot == SawdustLayout.DeepSlot(slot / WorkMap.PerMound);
            bool flat = !loose && (deep || k != 1 && k != 6);
            var pose = GoodsModel.RestPose(thing.Kind, thing.YawDeg, flat, out float height);
            var normal = _normals[slot];
            bool upright = !flat && (thing.Kind == GoodsKind.WaterBottle || thing.Kind == GoodsKind.Sawdust || thing.Kind == GoodsKind.Milk);
            float exposed = loose ? 0.79f : thing.Kind == GoodsKind.Cheese ? 0.64f : upright ? 0.43f : 0.50f;
            float lift = height * GoodsModel.WorkScale * exposed - 0.027f * thing.Cover;
            to = _points[slot] + (upright ? Vector3.up : normal) * lift;
            if (upright) normal = Vector3.Slerp(Vector3.up, normal, 0.30f);
            return Quaternion.FromToRotation(Vector3.up, normal) * pose;
        }

        public void Draw(GameSim sim)
        {
            foreach (var patch in _patches) patch.Target = null;
            foreach (var thing in sim.State.Things)
                if (thing.Buried) _patches[thing.Slot / WorkMap.PerMound].Target = thing;
            foreach (var patch in _patches)
            {
                var thing = patch.Target;
                float cover = thing?.Cover ?? 0f;
                if (cover == patch.Amount && patch.Id == (thing?.Id ?? -1)) continue;
                if (thing != null && thing.Id == patch.Id && cover < patch.Amount)
                {
                    // 파는 사람의 양옆으로 퍼뜨린다. 다른 플레이어와 뒤늦게 참여한 사람도 같은 깊이를 본다.
                    foreach (var p in sim.State.Players)
                    {
                        if (p.DigThing != patch.Id) continue;
                        patch.Right = Quaternion.Euler(0f, p.YawDeg, 0f) * Vector3.right;
                        break;
                    }
                    if (Mathf.FloorToInt(cover * 3f + 0.5f) < Mathf.FloorToInt(patch.Amount * 3f + 0.5f))
                        Scatter(patch);
                }
                patch.Set(cover);
            }
        }

        // 위로 살짝 말린 나뭇조각. 더미 표면과 같은 톱밥 띠에서 색을 읽는다.
        private static Mesh MakeShaving()
        {
            var mesh = new Mesh
            {
                name = "Wood shaving",
                vertices = new[] { new Vector3(-0.5f, 0.19f, -0.08f), new Vector3(-0.46f, 0.16f, 0.11f),
                    new Vector3(0f, 0f, -0.17f), new Vector3(0f, 0f, 0.17f),
                    new Vector3(0.45f, 0.09f, -0.1f), new Vector3(0.5f, 0.12f, 0.06f) },
                triangles = new[] { 0, 1, 2, 2, 1, 3, 2, 3, 4, 4, 3, 5 },
                uv = new[] { new Vector2(4, 964), new Vector2(4, 1018), new Vector2(64, 964),
                    new Vector2(64, 1018), new Vector2(123, 964), new Vector2(123, 1018) }
            };
            var uv = mesh.uv;
            for (int i = 0; i < uv.Length; i++) uv[i] = (uv[i] + Vector2.right * (128 * 8)) / 2048f;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            return mesh;
        }

        private static ParticleSystem MakeFlakes(Transform parent, Material wood, Mesh shaving)
        {
            var go = new GameObject("Flying shavings");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            main.startRotation3D = true;
            main.gravityModifier = 1.1f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-12f, 12f);
            spin.y = new ParticleSystem.MinMaxCurve(-8f, 8f);
            spin.z = new ParticleSystem.MinMaxCurve(-12f, 12f);
            var render = go.GetComponent<ParticleSystemRenderer>();
            render.renderMode = ParticleSystemRenderMode.Mesh;
            render.mesh = shaving;
            render.sharedMaterial = wood;
            return ps;
        }

        private readonly System.Random _random = new System.Random(846);
        private float Next() => (float)_random.NextDouble();

        private void Scatter(CoverPatch patch)
        {
            var across = patch.Right;
            var back = Vector3.Cross(Vector3.up, across);
            for (int i = 0; i < 24; i++)
            {
                float size = 0.029f + Next() * 0.062f;
                float side = i % 2 == 0 ? 1f : -1f;
                _flakes.Emit(new ParticleSystem.EmitParams
                {
                    position = patch.Centre + Vector3.up * (0.06f + patch.Amount * 0.1f)
                        + across * (side * Next() * 0.14f) + back * ((Next() - 0.5f) * 0.18f),
                    velocity = across * (side * (0.55f + Next() * 1.5f)) + back * (Next() * 1.3f - 0.4f)
                        + Vector3.up * (0.8f + Next() * 1.4f),
                    rotation3D = new Vector3(Next(), Next(), Next()) * 360f,
                    startSize = size,
                    startLifetime = 0.22f + Next() * 0.22f
                }, 1);
            }
        }

        public void Dispose()
        {
            foreach (var patch in _patches) patch.Dispose();
            if (_flakes != null) Object.Destroy(_flakes.gameObject);
            Object.Destroy(_shaving);
            Object.Destroy(_wood);
            if (_root != null) Object.Destroy(_root.gameObject);
        }

        // 한 더미에 한 곳만 움푹 파인다. 표면과 UV는 시작할 때 읽고 깊이가 달라질 때만 정점을 갱신한다.
        private sealed class CoverPatch
        {
            private const int N = 12, Grid = (N + 1) * (N + 1), Chips = 23;
            private readonly GameObject _go;
            private readonly Mesh _mesh;
            private readonly Vector3[] _points;
            private readonly float[] _base, _lift;
            public readonly Vector3 Centre;
            public Vector3 Right = Vector3.right;
            public SimThing Target;
            public int Id = -1;
            public float Amount;

            public CoverPatch(Transform parent, Material material, MeshCollider[] surfaces, int mound, Vector3 centre, Mesh shaving)
            {
                Centre = centre;
                _go = new GameObject("Buried pocket " + (mound + 1));
                _go.transform.SetParent(parent, false);
                _go.AddComponent<MeshRenderer>().sharedMaterial = material;
                _mesh = new Mesh { name = _go.name };
                _mesh.MarkDynamic();
                _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                var chip = shaving.vertices;
                var indices = shaving.triangles;
                var chipUV = shaving.uv;
                _points = new Vector3[Grid + Chips * chip.Length];
                _base = new float[_points.Length];
                _lift = new float[_points.Length];
                var uv = new Vector2[_points.Length];
                var triangles = new int[6 * N * N + Chips * indices.Length];
                var origin = WorkMap.Mounds[mound];
                int t = 0;
                for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    int k = j * (N + 1) + i;
                    float dx = (i - N / 2) * 0.079f, dz = (j - N / 2) * 0.075f;
                    float x = centre.x + dx, z = centre.z + dz;
                    float grain = Mathf.PerlinNoise(x * 9f, z * 9f) - 0.5f;
                    float h = Surface(surfaces, x, z);
                    _base[k] = h - 0.022f;
                    float radius = new Vector2(dx + 0.04f, dz - 0.062f).magnitude;
                    _lift[k] = (0.142f + grain * 0.052f) * Mathf.SmoothStep(1f, 0f, (radius - 0.04f + grain * 0.066f) / 0.31f);
                    _points[k] = new Vector3(x, _base[k], z);
                    // 원본 여덟 더미의 512px 영역과 같은 좌표에 맞춘다.
                    uv[k] = new Vector2(mound % 4 * 512 + 256 + (x - origin.x) * (502f / 4.92f),
                        1024 + mound / 4 * 512 + 256 + (z - origin.y) * (502f / 4.92f)) / 2048f;
                    if (i == 0 || j == 0) continue;
                    triangles[t++] = k - N - 2; triangles[t++] = k - 1; triangles[t++] = k;
                    triangles[t++] = k - N - 2; triangles[t++] = k; triangles[t++] = k - N - 1;
                }
                // 묻힌 자리에 가벼운 조각을 포개, 물건이 완전히 가려져도 파낼 곳을 알아볼 수 있게 한다.
                var rng = new System.Random(mound + 413);
                for (int c = 0; c < Chips; c++)
                {
                    int start = Grid + c * chip.Length;
                    float a = c * 2.4f, r = Mathf.Sqrt(c + 1f) * 0.58f;
                    float x = N / 2f + Mathf.Cos(a) * r, z = N / 2f + Mathf.Sin(a) * r;
                    var turn = Quaternion.Euler(0f, rng.Next(360), 0f);
                    float size = rng.Next(53, 127) * 0.001f;
                    float tint = rng.Next(-5, 7) / 16f;
                    for (int v = 0; v < chip.Length; v++)
                    {
                        var d = turn * chip[v] * size;
                        float u = x + d.x / 0.079f, w = z + d.z / 0.075f;
                        int index = start + v;
                        _points[index] = centre + new Vector3((x - N / 2) * 0.079f + d.x, 0f, (z - N / 2) * 0.075f + d.z);
                        _base[index] = Sample(_base, u, w) + 0.004f;
                        _lift[index] = Sample(_lift, u, w) + d.y;
                        uv[index] = chipUV[v] + Vector2.right * tint;
                    }
                    foreach (int index in indices) triangles[t++] = start + index;
                }
                _mesh.vertices = _points;
                _mesh.uv = uv;
                _mesh.triangles = triangles;
                _go.SetActive(false);
            }

            private static float Sample(float[] values, float x, float z)
            {
                int k = (int)z * (N + 1) + (int)x;
                float u = x - (int)x, v = z - (int)z;
                float a = values[k], b = values[k + 1], c = values[k + N + 1], d = values[k + N + 2];
                return u < v ? a + (c - a) * v + (d - c) * u : a + (b - a) * u + (d - b) * v;
            }

            public void Set(float cover)
            {
                Amount = cover;
                Id = Target?.Id ?? -1;
                if (_go.activeSelf != (cover > 0f)) _go.SetActive(cover > 0f);
                if (cover <= 0f) return;
                for (int i = 0; i < _points.Length; i++)
                    _points[i].y = _base[i] + _lift[i] * cover;
                _mesh.vertices = _points;
                _mesh.RecalculateNormals();
                _mesh.RecalculateBounds();
            }

            public void Dispose()
            {
                Object.Destroy(_mesh);
                if (_go != null) Object.Destroy(_go);
            }
        }
    }
}
