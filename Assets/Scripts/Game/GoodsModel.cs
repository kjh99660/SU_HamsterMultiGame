using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts
{
    // 물건 일곱 가지와 상자, 음료의 모델과 재질을 한 근무지 안에서 공유한다.
    public sealed class GoodsModel
    {
        private readonly Material _base;
        private readonly Dictionary<(string, Color), (GameObject Model, Material Material)> _packing = new();
        private readonly Dictionary<Color32, Material> _materials = new Dictionary<Color32, Material>();
        private ChorongAssets _chorong;
        private SmokingProps _smoking;
        internal SmokingProps Smoking => _smoking ??= new SmokingProps(_base);
        private GameObject _soju, _coffee, _beer;
        private Material _sojuLabel, _coffeeLabel, _beerLabel;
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
            if (_beerLabel != null) Object.Destroy(_beerLabel);
            _smoking?.Dispose();
            _smoking = null;
            _chorong?.Dispose();
            _chorong = null;
            foreach (var entry in _packing.Values) Object.Destroy(entry.Material);
            _packing.Clear();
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

        // 맥주 FBX는 바닥이 원점이다. 잡거나 던질 때는 캔의 실제 중심을 회전축으로 쓴다.
        internal const float BeerHalf = 0.1914634f * 0.5f;

        public void BeerCan(Transform parent)
        {
            DrinkModel(parent, ref _beer, ref _beerLabel, "BeerCan", "BeerCan_BaseColor", 1f, BeerHalf);
        }

        private Transform DrinkModel(Transform parent, ref GameObject model, ref Material label,
            string asset, string texture, float scale, float centerHeight = WorkMap.CanHalf)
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
            drink.transform.localPosition = Vector3.down * centerHeight;
            foreach (var part in drink.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterial = label;
            return drink.transform;
        }

        // 물품과 상자는 원본 크기와 바닥 원점을 보존한다. 같은 모양과 색의 인스턴스는 재질을 공유한다.
        public Transform PackingModel(Transform parent, string asset, Color tint)
        {
            var key = (asset, tint);
            if (!_packing.TryGetValue(key, out var entry))
            {
                string path = "Packing/" + asset;
                var material = new Material(_base)
                {
                    name = asset,
                    mainTexture = Resources.Load<Texture2D>(path + "_BaseColor"),
                    mainTextureScale = Vector2.one,
                    mainTextureOffset = Vector2.zero,
                };
                material.SetColor("_BaseColor", tint);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.16f);
                entry = (Resources.Load<GameObject>(path), material);
                _packing.Add(key, entry);
            }
            var model = Object.Instantiate(entry.Model, parent, false);
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
            {
                part.sharedMaterial = entry.Material;
                part.shadowCastingMode = ShadowCastingMode.Off;
            }
            return model.transform;
        }

        // FBX의 실제 높이(m). 원래의 물리 판정과 무관하게 시각 중심을 맞춘다.
        private static (string Asset, float Height) Product(GoodsKind kind) => kind switch
        {
            GoodsKind.Carrot => ("Carrot", 0.375f),
            GoodsKind.Cheese => ("Cheese", 0.10517f),
            GoodsKind.Acorn => ("Acorn", 0.25223f),
            GoodsKind.Grape => ("Grapes", 0.28f),
            GoodsKind.Milk => ("Milk", 0.34f),
            GoodsKind.WaterBottle => ("WaterBottle", 0.4f),
            GoodsKind.Sawdust => ("PaperBag", 0.45f),
            _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
        };

        public static float HalfHeight(GoodsKind kind) => Product(kind).Height * 0.5f;

        public void Build(GoodsKind kind, Transform parent)
        {
            var (asset, height) = Product(kind);
            var model = PackingModel(parent, asset, Color.white);
            model.localPosition = Vector3.down * (height * 0.5f);
        }

        // 뾰족한 물건은 바닥과 검수대에 옆으로 눕힌다. 높이는 기울인 메시의 가장 낮은 점 기준.
        public static Quaternion Rest(GoodsKind kind, float yaw, ref Vector3 center, RaycastHit surface = default)
        {
            var (angle, height) = kind switch
            {
                GoodsKind.Carrot => (-82f, 0.057f),
                GoodsKind.Acorn => (-78f, 0.0811f),
                GoodsKind.Grape => (-69f, 0.082f),
                _ => (0f, HalfHeight(kind))
            };
            var turn = Quaternion.Euler(0f, yaw, angle);
            var up = surface.normal;
            if (up.y <= 0f)
            {
                center.y += height - WorkMap.GoodsHalf;
                return turn;
            }
            // 더미 옆면에 병이나 팩이 수평으로 꽂혀 보이지 않도록 긴 변을 경사면에 눕힌다.
            if (up.y < 0.92f)
            {
                float side = kind switch
                {
                    GoodsKind.Milk => 0.08128f,
                    GoodsKind.WaterBottle => 0.07009f,
                    GoodsKind.Sawdust => 0.09393f,
                    _ => 0f
                };
                if (side > 0f)
                {
                    turn *= Quaternion.Euler(90f, 0f, 0f);
                    height = side;
                }
            }
            // 경사면의 법선 방향으로만 밀어 실제 접점과 집기 위치를 가깝게 유지한다.
            center += up * (height - Vector3.Dot(center - surface.point, up));
            return Quaternion.FromToRotation(Vector3.up, up) * turn;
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
