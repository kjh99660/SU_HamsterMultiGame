using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts
{
    // 물건 일곱 가지의 임시 모양과 이름(P-200). 모델이 오면 Build만 바꾼다. 긴 쪽이 0.4~0.55m다(DATA-04).
    // 재질은 맵의 재질 하나를 베껴 색만 바꾼다. 같은 색은 함께 쓴다.
    public sealed class GoodsModel
    {
        private readonly Material _base;
        private readonly Dictionary<Color32, Material> _materials = new Dictionary<Color32, Material>();
        private ChorongAssets _chorong;
        private GameObject _soju, _coffee;
        private Material _sojuLabel, _coffeeLabel;
        internal ChorongAssets Chorong => _chorong ??= new ChorongAssets(_base);

        public GoodsModel(Material source)
        {
            _base = source;
        }

        public static string Name(GoodsKind kind) => GoodsRules.Name(kind);

        // 주문 목록과 송장에 쓰는 색
        public static Color32 Tint(GoodsKind kind)
        {
            switch (kind)
            {
                case GoodsKind.Carrot: return new Color32(236, 120, 36, 255);
                case GoodsKind.Cheese: return new Color32(248, 204, 62, 255);
                case GoodsKind.Acorn: return new Color32(146, 88, 46, 255);
                case GoodsKind.Grape: return new Color32(118, 62, 160, 255);
                case GoodsKind.Milk: return new Color32(240, 243, 246, 255);
                case GoodsKind.WaterBottle: return new Color32(70, 170, 214, 255);
                default: return new Color32(214, 184, 128, 255);
            }
        }

        public Material Paint(Color32 color)
        {
            if (_materials.TryGetValue(color, out var material)) return material;
            material = new Material(_base) { name = "Work paint" };
            material.mainTexture = null;
            material.SetColor("_BaseColor", color);
            _materials[color] = material;
            return material;
        }

        public void Dispose()
        {
            if (_sojuLabel != null) Object.Destroy(_sojuLabel);
            if (_coffeeLabel != null) Object.Destroy(_coffeeLabel);
            _chorong?.Dispose();
            _chorong = null;
            foreach (var material in _materials.Values) Object.Destroy(material);
            _materials.Clear();
        }

        // 병 원본은 높이가 1m다. 커피 캔은 22cm로 내보낸 크기를 그대로 쓴다.
        public Transform Soju(Transform parent)
        {
            var bottle = DrinkModel(parent, ref _soju, ref _sojuLabel, "Soju", "SojuLabel", 0.33f);
            return bottle.Find("SojuCap");
        }

        public void CoffeeCan(Transform parent)
        {
            DrinkModel(parent, ref _coffee, ref _coffeeLabel, "CoffeeCan", "CoffeeCan_BaseColor", 1f);
        }

        private Transform DrinkModel(Transform parent, ref GameObject model, ref Material label,
            string asset, string texture, float scale)
        {
            if (model == null)
            {
                model = Resources.Load<GameObject>(asset);
                label = new Material(_base)
                {
                    name = asset + " label",
                    mainTexture = Resources.Load<Texture2D>(texture),
                    mainTextureScale = Vector2.one,
                    mainTextureOffset = Vector2.zero
                };
                label.SetColor("_BaseColor", Color.white);
                if (label.HasProperty("_Smoothness")) label.SetFloat("_Smoothness", 0.28f);
            }
            var drink = Object.Instantiate(model, parent, false);
            drink.transform.localScale *= scale;
            drink.transform.localPosition = Vector3.down * WorkMap.CanHalf;
            foreach (var part in drink.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterial = label;
            return drink.transform;
        }

        // 맥주와 자판기 앞 AI는 기존 캔을 쓴다.
        public void Can(Transform parent)
        {
            var steel = Paint(new Color32(204, 212, 218, 255));
            Part(parent, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.14f, WorkMap.CanHalf, 0.14f), Vector3.zero, steel);
            Part(parent, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.146f, 0.07f, 0.146f), Vector3.zero, Paint(new Color32(214, 62, 78, 255)));
            Part(parent, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.15f, 0.018f, 0.15f), Vector3.zero, Paint(new Color32(250, 244, 226, 255)));
            Part(parent, PrimitiveType.Cube, new Vector3(0f, WorkMap.CanHalf, 0.02f), new Vector3(0.03f, 0.008f, 0.05f), Vector3.zero, Paint(new Color32(120, 128, 134, 255)));
        }

        // 가운데가 원점인 물건 모양을 parent 아래에 만든다.
        public void Build(GoodsKind kind, Transform parent)
        {
            var main = Paint(Tint(kind));
            var green = Paint(new Color32(74, 150, 62, 255));
            switch (kind)
            {
                case GoodsKind.Carrot:
                    Part(parent, PrimitiveType.Capsule, new Vector3(-0.03f, 0f, 0f), new Vector3(0.18f, 0.2f, 0.18f), new Vector3(0f, 0f, 90f), main);
                    Part(parent, PrimitiveType.Capsule, new Vector3(-0.17f, 0f, 0f), new Vector3(0.11f, 0.12f, 0.11f), new Vector3(0f, 0f, 90f), main);
                    Part(parent, PrimitiveType.Capsule, new Vector3(0.22f, 0.03f, 0f), new Vector3(0.07f, 0.09f, 0.07f), new Vector3(0f, 0f, 70f), green);
                    Part(parent, PrimitiveType.Capsule, new Vector3(0.22f, -0.02f, 0.03f), new Vector3(0.06f, 0.08f, 0.06f), new Vector3(20f, 0f, 105f), green);
                    break;
                case GoodsKind.Cheese:
                    Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(0.42f, 0.22f, 0.3f), Vector3.zero, main);
                    var hole = Paint(new Color32(214, 160, 34, 255));
                    Part(parent, PrimitiveType.Sphere, new Vector3(0.09f, 0.1f, 0.05f), new Vector3(0.12f, 0.05f, 0.12f), Vector3.zero, hole);
                    Part(parent, PrimitiveType.Sphere, new Vector3(-0.1f, 0.02f, -0.14f), new Vector3(0.12f, 0.12f, 0.05f), Vector3.zero, hole);
                    Part(parent, PrimitiveType.Sphere, new Vector3(-0.08f, 0.1f, 0.07f), new Vector3(0.08f, 0.05f, 0.08f), Vector3.zero, hole);
                    break;
                case GoodsKind.Acorn:
                    Part(parent, PrimitiveType.Sphere, new Vector3(0f, -0.04f, 0f), new Vector3(0.3f, 0.36f, 0.3f), Vector3.zero, main);
                    var cap = Paint(new Color32(92, 58, 34, 255));
                    Part(parent, PrimitiveType.Sphere, new Vector3(0f, 0.09f, 0f), new Vector3(0.36f, 0.2f, 0.36f), Vector3.zero, cap);
                    Part(parent, PrimitiveType.Cylinder, new Vector3(0f, 0.21f, 0f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero, cap);
                    break;
                case GoodsKind.Grape:
                    Vector3[] berries = { new Vector3(-0.1f, 0.08f, 0f), new Vector3(0.1f, 0.08f, 0f), new Vector3(0f, 0.08f, 0.1f), new Vector3(-0.05f, -0.05f, 0.04f), new Vector3(0.07f, -0.05f, -0.02f), new Vector3(0f, -0.16f, 0f) };
                    foreach (var at in berries) Part(parent, PrimitiveType.Sphere, at, Vector3.one * 0.19f, Vector3.zero, main);
                    Part(parent, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.04f, 0.06f, 0.04f), Vector3.zero, green);
                    break;
                case GoodsKind.Milk:
                    Part(parent, PrimitiveType.Cube, new Vector3(0f, -0.04f, 0f), new Vector3(0.24f, 0.34f, 0.24f), Vector3.zero, main);
                    var blue = Paint(new Color32(52, 104, 190, 255));
                    Part(parent, PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(0.18f, 0.18f, 0.24f), new Vector3(0f, 0f, 45f), blue);
                    Part(parent, PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0.245f, 0.1f, 0.245f), Vector3.zero, blue);
                    break;
                case GoodsKind.WaterBottle:
                    Part(parent, PrimitiveType.Cylinder, new Vector3(0f, -0.03f, 0f), new Vector3(0.2f, 0.18f, 0.2f), Vector3.zero, main);
                    var steel = Paint(new Color32(196, 204, 210, 255));
                    Part(parent, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.14f, 0.04f, 0.14f), Vector3.zero, steel);
                    Part(parent, PrimitiveType.Capsule, new Vector3(0.04f, 0.25f, 0f), new Vector3(0.05f, 0.08f, 0.05f), new Vector3(0f, 0f, -35f), steel);
                    break;
                default:
                    Part(parent, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.44f, 0.34f, 0.32f), Vector3.zero, main);
                    Part(parent, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.36f, 0.26f, 0.24f), Vector3.zero, main);
                    Part(parent, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.14f, 0.05f, 0.14f), Vector3.zero, Paint(new Color32(176, 60, 52, 255)));
                    break;
            }
        }

        // 부딪히는 판정과 그림자가 없는 기본 도형 하나
        public static Transform Part(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Vector3 turn, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            var collider = go.GetComponent<Collider>();
            collider.enabled = false;   // Destroy는 프레임 끝에 되므로 먼저 끈다
            Object.Destroy(collider);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(turn);
            t.localScale = size;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }
    }
}
