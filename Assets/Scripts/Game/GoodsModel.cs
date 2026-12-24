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

        public GoodsModel(Material source)
        {
            _base = source;
        }

        public static string Name(GoodsKind kind)
        {
            switch (kind)
            {
                case GoodsKind.Carrot: return "당근";
                case GoodsKind.Cheese: return "치즈";
                case GoodsKind.Acorn: return "도토리";
                case GoodsKind.Grape: return "포도";
                case GoodsKind.Milk: return "우유";
                case GoodsKind.WaterBottle: return "물통";
                default: return "톱밥 봉지";
            }
        }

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
            foreach (var material in _materials.Values) Object.Destroy(material);
            _materials.Clear();
        }

        // 자판기의 캔. 속을 알 수 없게 모두 같다(SYS-10 5번).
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
