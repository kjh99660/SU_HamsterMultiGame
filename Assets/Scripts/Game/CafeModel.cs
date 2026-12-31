using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 식당의 외형은 FBX, 문과 충돌 범위는 기존 WorkMap 좌표를 따른다.
    public sealed class CafeModel
    {
        public readonly Transform Root;
        public readonly BoxCollider Gate;
        public readonly Transform Bars;
        private readonly Dictionary<string, Material> _materials = new();

        public CafeModel(Transform layout, GoodsModel paint)
        {
            Root = new GameObject("Cafeteria").transform;
            Root.SetParent(layout, false);
            var model = Object.Instantiate(Resources.Load<GameObject>("Canteen/Cafe"), Root, false);
            // FBX의 정면은 -Z이고 배식대가 바라보는 월드 방향은 +Z이다.
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
            {
                // Print_그림종류_위치 형식의 액자는 같은 PNG와 재질을 공유한다.
                string key = part.name.StartsWith("Print_") ? part.name.Split('_')[1] : "BaseColor";
                if (!_materials.TryGetValue(key, out var material))
                {
                    material = CreateMaterial(paint, key);
                    _materials.Add(key, material);
                }
                part.sharedMaterial = material;
            }

            const float thick = 0.25f, left = WorkMap.CafeLeft, top = WorkMap.CafeTop;
            const float high = RoomWall.High, back = WorkMap.CounterBack, front = WorkMap.CounterFront;
            var door = WorkMap.CafeDoor;
            Solid("Wall", left - thick, -15f, left, top + thick, high);
            Solid("Wall", left, top, WorkMap.CafeDoorA, top + thick, high);
            Solid("Wall", WorkMap.CafeDoorB, top, 20f, top + thick, high);
            Solid("Wall", WorkMap.CafeDoorA, top, WorkMap.CafeDoorB, top + thick, high, door.max.y);
            // 배식대는 플레이어만 막고 던진 식판과 국자는 통과시킨다.
            Solid("Counter", left, back, 20f, front, 2.5f).gameObject.layer = 2;
            Solid("Table", left, -11.6f, WorkMap.TableLeft, -4.2f, WorkMap.MealTop);
            Solid("Table", WorkMap.TableRight, -11.6f, 20f, -4.2f, WorkMap.MealTop);
            Gate = Solid("Gate", door.min.x, door.max.z - 0.1f, door.max.x, door.max.z, 3f);
            Gate.enabled = false;
            Bars = new GameObject("Bars").transform;
            Bars.SetParent(Root, false);
            var red = paint.Paint(new Color32(222, 84, 66, 255));
            var yellow = paint.Paint(new Color32(248, 200, 76, 255));
            for (int i = 0; i < 4; i++) GoodsModel.Part(Bars, PrimitiveType.Cube, new Vector3(door.center.x, 0.35f + i * 0.5f, door.center.z), new Vector3(door.size.x, 0.1f, 0.05f), new Vector3(0f, 0f, i % 2 == 0 ? 7f : -7f), i % 2 == 0 ? red : yellow);
            Bars.gameObject.SetActive(false);
        }

        private BoxCollider Solid(string name, float x0, float z0, float x1, float z1, float height, float bottom = 0f)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(Root, false);
            box.transform.localPosition = new Vector3(x0 + x1, bottom + height, z0 + z1) * 0.5f;
            box.size = new Vector3(x1 - x0, height - bottom, z1 - z0);
            return box;
        }

        private static Material CreateMaterial(GoodsModel paint, string key)
        {
            bool poster = key != "BaseColor";
            var material = new Material(paint.Paint(Color.white))
            {
                name = "Cafe " + key,
                mainTexture = Resources.Load<Texture2D>("Canteen/Cafe_" + key),
                mainTextureOffset = Vector2.zero,
                mainTextureScale = Vector2.one
            };
            material.SetFloat("_Smoothness", 0.16f);
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", poster ? material.mainTexture : Resources.Load<Texture2D>("Canteen/Cafe_Emission"));
            material.SetColor("_EmissionColor", Color.white * (poster ? 0.132f : 0.86f));
            return material;
        }

        public void Dispose()
        {
            foreach (var material in _materials.Values) Object.Destroy(material);
            _materials.Clear();
        }
    }
}
