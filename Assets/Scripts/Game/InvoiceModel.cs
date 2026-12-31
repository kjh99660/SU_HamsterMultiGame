using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Assets.Scripts
{
    // 인쇄면을 한 번 합성해 같은 상품·차량의 낱장과 상자 라벨이 함께 쓴다.
    public sealed class InvoiceModel
    {
        private const string Folder = "InvoiceStation/Slip/";
        private readonly Texture2D _stock = Resources.Load<Texture2D>(Folder + "Stock");
        private readonly Texture2D _digits = Resources.Load<Texture2D>(Folder + "Route");
        private readonly Dictionary<(int, int), Material> _prints = new();
        private readonly Material _source;
        private readonly Mesh _flat = InvoiceFeed.Flat();

        public InvoiceModel(GoodsModel paint) => _source = paint.Paint(Color.white);

        private Material Print(GoodsKind kind, int number, bool picture)
        {
            var key = (picture ? (int)kind : -1, number);
            if (_prints.TryGetValue(key, out var cached)) return cached;
            int w = _stock.width, h = _stock.height;
            var face = _stock.GetPixels32();

            // 영역은 원본 양식의 왼쪽 위부터 정규화한 좌표. 원본의 해상도가 달라도 비율을 보존한다.
            void Stamp(Texture2D src, float cx, float cy, float width, float height, int slice = 0, int count = 1)
            {
                var pixels = src.GetPixels32();
                int sw = src.width / count;
                int dw = Mathf.RoundToInt(width * w), dh = Mathf.RoundToInt(height * h);
                int x0 = Mathf.RoundToInt(cx * w - .5f * dw), y0 = Mathf.RoundToInt((1 - cy) * h - .5f * dh);
                for (int y = 0; y < dh; y++)
                for (int x = 0; x < dw; x++)
                {
                    Color32 ink = pixels[(y * src.height / dh) * src.width + slice * sw + x * sw / dw];
                    if (ink.a == 0) continue;
                    int index = (y0 + y) * w + x0 + x;
                    var pixel = Color32.Lerp(face[index], ink, ink.a / 255f);
                    pixel.a = 255;
                    face[index] = pixel;
                }
            }

            if (picture) Stamp(Resources.Load<Texture2D>(Folder + kind), .24f, .486f, .31f, .46f);
            if (number >= 10)
            {
                Stamp(_digits, .64f, .486f, .193f, .43f, number / 10, 10);
                Stamp(_digits, .835f, .486f, .193f, .43f, number % 10, 10);
            }
            else if (number > 0) Stamp(_digits, .74f, .486f, .237f, .51f, number, 10);

            var texture = new Texture2D(w, h, TextureFormat.RGB24, true) {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 2
            };
            texture.SetPixels32(face);
            texture.Apply(true, true);
            var paper = new Material(_source) {
                name = "Invoice " + key, mainTexture = texture,
                mainTextureScale = Vector2.one, mainTextureOffset = Vector2.zero
            };
            paper.SetFloat("_Smoothness", .05f);
            _prints.Add(key, paper);
            return paper;
        }

        public MeshFilter Attach(Transform root, GoodsKind kind, int number, bool picture = true)
        {
            var filter = root.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = _flat;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Print(kind, number, picture);
            return filter;
        }

        public void Sticker(Transform parent, GoodsKind kind, int number, Vector3 at, Quaternion rotation)
        {
            var label = new GameObject("Invoice").transform;
            label.SetParent(parent, false);
            label.SetLocalPositionAndRotation(at, rotation);
            label.localScale = Vector3.one * 1.7f;
            Attach(label, kind, number);
            label.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Dispose()
        {
            Object.Destroy(_flat);
            foreach (var ink in _prints.Values)
            {
                Object.Destroy(ink.mainTexture);
                Object.Destroy(ink);
            }
        }
    }

    // 입 너비는 용지 폭과 여유분으로 정한다. 출력이 끝나도 물고 있는 동안은 닫지 않는다.
    public sealed class InvoiceMouth
    {
        public static readonly Vector3 Origin = new Vector3(0f, .357f, -.781f);
        private const int Segments = 20;
        private readonly Mesh _mesh;
        private readonly MeshRenderer _renderer;
        private readonly Vector3[] _points = new Vector3[2 * (Segments + 1)];
        private float _amount, _gap;

        public InvoiceMouth(Transform parent, GoodsModel paint)
        {
            var lip = new GameObject("Chorong mouth");
            lip.transform.SetParent(parent, false);
            lip.transform.localPosition = Origin;
            _renderer = lip.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = paint.Paint(new Color32(103, 51, 47, 255));
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.enabled = false;
            _mesh = new Mesh { name = "Chorong lip" };
            _mesh.MarkDynamic();
            var triangles = new int[Segments * 6];
            for (int i = 0; i < Segments; i++)
            {
                int a = 2*i, k = 6*i;
                triangles[k] = a; triangles[k+1] = a+2; triangles[k+2] = a+1;
                triangles[k+3] = a+1; triangles[k+4] = a+2; triangles[k+5] = a+3;
            }
            _mesh.vertices = _points;
            _mesh.triangles = triangles;
            lip.AddComponent<MeshFilter>().sharedMesh = _mesh;
        }

        // 초롱이 주둥이의 중심선과 양 볼의 삼각면 기울기. 입과 종이가 같은 곡면을 따른다.
        public static float Surface(float x, float y)
        {
            float a = Mathf.Abs(x), dy = y + .0111f;
            float z = .0049f + .171f * a;
            if (dy < 0f) z -= .34f * dy;
            else if (x < 0f) z += Mathf.Max(-.472f * dy, .135f * a - .020f - .225f * dy);
            else z += Mathf.Min(.135f * a - .472f * dy, -.232f * dy);
            return z + .12f * Mathf.Max(0f, a - .149f) - .0035f;
        }

        public void Draw(bool printing, int count, float progress)
        {
            float amount = Mathf.MoveTowards(_amount, printing || count > 0 ? 1f : 0f, Time.deltaTime * 9f);
            float gap = printing ? .015f + .002f * Mathf.Sin(progress * 12 * Mathf.PI) : .009f + .0006f * count;
            if (amount == _amount && (amount == 0f || _gap == gap)) return;
            _amount = amount;
            _gap = gap;
            _renderer.enabled = amount > 0f;
            if (!_renderer.enabled) return;
            float radius = Mathf.Lerp(.028f, InvoiceFeed.Width * .5f + .013f, Mathf.SmoothStep(0, 1, amount));
            for (int i = 0; i <= Segments; i++)
            {
                float u = 2f * i / Segments - 1f;
                float x = radius * u;
                float corner = u * u;
                float half = gap * amount * Mathf.Sqrt(1f - corner * corner);
                float arch = amount * (.005f * corner + .003f * Mathf.Exp(-64f * corner));
                float upper = arch + half;
                float lower = arch - half;
                _points[2*i] = new Vector3(x, upper, Surface(x, upper));
                _points[2*i+1] = new Vector3(x, lower, Surface(x, lower));
            }
            _mesh.vertices = _points;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        public void Dispose() => Object.Destroy(_mesh);
    }

    // 입술을 원점으로 하는 급지 곡면. 맨 아랫줄이 먼저 나오고, 뒤따르는 인쇄면은 실제 길이만큼만 보인다.
    public sealed class InvoiceFeed
    {
        public const float Width = .31f;
        private const float Height = .21f;
        private const int Across = 6, Along = 12, Stride = Across + 1, Count = Stride * (Along + 1);
        private readonly MeshFilter _filter;
        private readonly Mesh _rest, _sheet;
        private readonly Vector3[] _vertices = new Vector3[Count * 2];
        private readonly Vector2[] _uv = new Vector2[Count * 2];
        private float _lastLength = -1f, _lastAngle, _lastLayer;

        public InvoiceFeed(MeshFilter filter)
        {
            _filter = filter;
            _rest = filter.sharedMesh;
            _sheet = new Mesh { name = "Paper feed" };
            _sheet.MarkDynamic();
            _sheet.vertices = _vertices;
            _sheet.triangles = Indices(Across, Along);
            _filter.sharedMesh = _sheet;
        }

        private static int[] Indices(int cols, int rows)
        {
            int count = (rows + 1) * (cols + 1);
            var indices = new int[12 * cols * rows];
            int k = 0;
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                int a = y * (cols + 1) + x, b = a + cols + 1;
                indices[k++] = a; indices[k++] = a+1; indices[k++] = b;
                indices[k++] = b; indices[k++] = a+1; indices[k++] = b+1;
                indices[k++] = a+count; indices[k++] = b+count; indices[k++] = a+1+count;
                indices[k++] = b+count; indices[k++] = b+1+count; indices[k++] = a+1+count;
            }
            return indices;
        }

        public static Mesh Flat()
        {
            var mesh = new Mesh { name = "Invoice slip" };
            var v = new Vector3[8];
            var uv = new Vector2[8];
            for (int i = 0; i < 4; i++)
            {
                uv[i] = new Vector2(i % 2, 1 - i / 2);
                v[i] = new Vector3((uv[i].x - .5f) * Width, (uv[i].y - .5f) * Height, 0);
                v[i + 4] = v[i];
                uv[i + 4] = new Vector2(.992f, .2f);
            }
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = Indices(1, 1);
            mesh.RecalculateNormals();
            return mesh;
        }

        public void Draw(float progress, float fan, float layer)
        {
            // 기동 후 롤러가 조금씩 전진한다. 잘린 송장이 늘어나지 않도록 UV와 이동거리를 같이 계산한다.
            float t = Mathf.InverseLerp(.04f, .965f, progress);
            float feed = t - .012f * Mathf.Sin(t * 12 * Mathf.PI);
            if (feed == _lastLength && fan == _lastAngle && layer == _lastLayer) return;
            _lastLength = feed; _lastAngle = fan; _lastLayer = layer;
            float step = Height / Along;
            float y = 0, z = 0, d = 0;
            for (int row = 0; row <= Along; row++)
            {
                float length = Mathf.Min(row * step, Height * feed);
                if (row > 0)
                {
                    float angle = .18f + 1.12f * Mathf.Exp(-row * step * 19);
                    y -= (length - d) * Mathf.Cos(angle);
                    z -= (length - d) * Mathf.Sin(angle);
                }
                d = length;
                float bend = Mathf.Exp(-d * 17f);
                float open = 1f - bend;
                for (int col = 0; col <= Across; col++)
                {
                    int i = row * Stride + col;
                    float u = (float)col / Across, x = (u - .5f) * Width;
                    float across = x + fan * d * .72f;
                    // 겹친 송장의 깊이를 같은 가로 위치에서 계산해 인쇄면끼리 관통하지 않게 한다.
                    float root = InvoiceMouth.Surface(x, 0f) + .0015f;
                    float depth = z + root * bend + (across*across*.17f + layer*.010f)*open;
                    _vertices[i] = new Vector3(across, y + fan * x * open * open * open * .29f, depth);
                    _vertices[i + Count] = _vertices[i];
                    _uv[i] = new Vector2(u, Mathf.Max(0f, feed - d / Height));
                    _uv[i + Count] = new Vector2(.992f, .2f);
                }
            }
            _sheet.vertices = _vertices;
            _sheet.uv = _uv;
            _sheet.RecalculateNormals();
            _sheet.RecalculateBounds();
        }

        public void Release()
        {
            if (_filter) _filter.sharedMesh = _rest;
            Object.Destroy(_sheet);
        }
    }
}
