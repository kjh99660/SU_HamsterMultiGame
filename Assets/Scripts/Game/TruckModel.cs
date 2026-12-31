using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 트럭 한 대의 짐칸. 맵의 트럭은 속이 막혀 있어서, 짐칸 겉면을 빼고 같은 크기의 속이 빈 짐칸으로 바꾼다(P-205). 운전석과 바퀴는 아트의 것이다.
    // 원점은 짐칸 뒤끝의 바닥, z+가 운전석 쪽이다. 씬을 이 결정 전에 만들었어도 여기서 맞춘다.
    public sealed class TruckModel
    {
        private const float _artBack = 3.77f;    // 아트 트럭의 원점에서 뒤끝까지(메시에서 잰 값)

        public Transform Root;
        public Transform Door;
        public GameObject Ramp;
        public FreightPile Pile;

        private Vector3 _rest;                   // 흔들리지 않을 때의 자리
        private readonly MeshRenderer[] _lamps = new MeshRenderer[2];
        private Material _lit, _unlit;

        public static TruckModel Build(Transform root, GoodsModel paint)
        {
            var model = new TruckModel { Root = root };
            var old = root.Find("Bed (Temp)");
            if (old != null)
            {
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }
            const float floor = WorkMap.BedFloor, high = WorkMap.BedHeight, deep = WorkMap.BedDepth, half = WorkMap.BedHalf, wall = 0.05f;
            var art = root.Find("Box truck");
            if (art != null)
            {
                art.localPosition = new Vector3(0f, 0f, _artBack);
                foreach (var collider in art.GetComponentsInChildren<Collider>()) collider.enabled = false;
                foreach (var filter in art.GetComponentsInChildren<MeshFilter>())
                {
                    // 짐칸 겉면과 띠, 뒷문 선: 바닥보다 높고 짐칸 길이를 차지하는 것
                    if (filter.sharedMesh == null) continue;
                    var b = filter.sharedMesh.bounds;
                    bool cargo = b.min.y > 0.75f && b.min.z < -3.6f && b.max.z < 1.95f;
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (cargo && renderer != null) renderer.enabled = false;
                }
            }
            var bed = new GameObject("Bed").transform;
            bed.SetParent(root, false);
            var white = paint.Paint(new Color32(226, 222, 206, 255));
            var inner = paint.Paint(new Color32(196, 178, 146, 255));
            var steel = paint.Paint(new Color32(120, 128, 134, 255));
            var teal = paint.Paint(new Color32(58, 128, 130, 255));
            Solid(bed, new Vector3(0f, floor - 0.05f, deep * 0.5f), new Vector3(half * 2f + wall * 2f, 0.1f, deep), Vector3.zero, steel);
            Solid(bed, new Vector3(0f, floor + high + 0.07f, deep * 0.5f), new Vector3(half * 2f + wall * 2f, 0.14f, deep), Vector3.zero, white);
            Solid(bed, new Vector3(0f, floor + high * 0.5f, deep + 0.03f), new Vector3(half * 2f + wall * 2f, high, 0.06f), Vector3.zero, white);
            foreach (float s in new[] { -1f, 1f })
            {
                Solid(bed, new Vector3(s * (half + wall * 0.5f), floor + high * 0.5f, deep * 0.5f), new Vector3(wall, high, deep), Vector3.zero, white);
                GoodsModel.Part(bed, PrimitiveType.Cube, new Vector3(s * (half + wall + 0.004f), floor + 0.62f, deep * 0.5f), new Vector3(0.01f, 0.36f, deep), Vector3.zero, teal);
                // 안쪽 나무 띠: 깊이가 보이게 한다
                foreach (float y in new[] { 0.35f, 1.05f, 1.75f }) GoodsModel.Part(bed, PrimitiveType.Cube, new Vector3(s * (half - 0.006f), floor + y, deep * 0.5f), new Vector3(0.012f, 0.12f, deep - 0.05f), Vector3.zero, inner);
            }
            for (int i = 1; i < 6; i++) GoodsModel.Part(bed, PrimitiveType.Cube, new Vector3(0f, floor + 0.003f, i * 0.9f), new Vector3(half * 2f, 0.006f, 0.05f), Vector3.zero, inner);
            // 운전석: 부딪히는 판정만
            var cab = new GameObject("Cab").AddComponent<BoxCollider>();
            cab.transform.SetParent(bed, false);
            cab.center = new Vector3(0f, 1.4f, _artBack + 2.8f);
            cab.size = new Vector3(2.3f, 2.8f, 2.1f);

            model.Door = Solid(bed, Vector3.zero, Vector3.one, Vector3.zero, paint.Paint(new Color32(206, 210, 206, 255)));
            model.Door.name = "Bed door";

            // 경사판: 바닥에서 짐칸까지 올라간다.
            const float run = WorkMap.TruckBack - WorkMap.RampFoot;
            float length = Mathf.Sqrt(run * run + floor * floor), slope = Mathf.Atan2(floor, run) * Mathf.Rad2Deg;
            var ramp = new GameObject("Ramp").transform;
            ramp.SetParent(root, false);
            ramp.localPosition = new Vector3(0f, floor * 0.5f, -run * 0.5f);
            ramp.localRotation = Quaternion.Euler(-slope, 0f, 0f);
            Solid(ramp, new Vector3(0f, -0.03f, 0f), new Vector3(WorkMap.RampHalf * 2f, 0.06f, length + 0.04f), Vector3.zero, steel);
            for (int i = 0; i < 6; i++) GoodsModel.Part(ramp, PrimitiveType.Cube, new Vector3(0f, 0.008f, Mathf.Lerp(-length * 0.42f, length * 0.42f, i / 5f)), new Vector3(WorkMap.RampHalf * 1.9f, 0.016f, 0.05f), Vector3.zero, paint.Paint(new Color32(240, 190, 50, 255)));
            model.Ramp = ramp.gameObject;
            model.Pile = new FreightPile(bed, paint);
            model._rest = root.localPosition;
            // 비상등: 문 위 양쪽
            model._lit = paint.Paint(new Color32(255, 150, 30, 255));
            model._unlit = paint.Paint(new Color32(112, 62, 24, 255));
            for (int i = 0; i < 2; i++)
                model._lamps[i] = GoodsModel.Part(bed, PrimitiveType.Cube, new Vector3((i * 2 - 1) * (half - 0.2f), floor + high + 0.24f, 0.1f), new Vector3(0.34f, 0.2f, 0.16f), Vector3.zero, model._unlit).GetComponent<MeshRenderer>();
            return model;
        }

        private static Transform Solid(Transform parent, Vector3 at, Vector3 size, Vector3 turn, Material material)
        {
            var t = GoodsModel.Part(parent, PrimitiveType.Cube, at, size, turn, material);
            var collider = t.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = Vector3.one;
            return t;
        }

        // drive: 자리에서 떨어진 거리, shiver: 곧 떠날 때의 떨림. 위아래로는 움직이지 않아 짐칸에 선 사람이 튀지 않는다.
        public void Move(float drive, Vector3 shiver)
        {
            Root.localPosition = new Vector3(_rest.x, _rest.y, WorkMap.TruckBack + drive) + shiver;
        }

        // 비상등(P-262)
        public void Blink(bool on)
        {
            var paint = on && Mathf.Repeat(Time.time * 1.6f, 1f) < 0.5f ? _lit : _unlit;
            foreach (var lamp in _lamps) if (lamp.sharedMaterial != paint) lamp.sharedMaterial = paint;
        }

        // closed: 0 열림, 1 닫힘. 문은 위에서 말려 내려온다.
        public void SetDoor(float closed)
        {
            const float top = WorkMap.BedFloor + WorkMap.BedHeight;
            float height = Mathf.Max(0.08f, WorkMap.BedHeight * closed);
            Door.localPosition = new Vector3(0f, top - height * 0.5f, 0.03f);
            Door.localScale = new Vector3(WorkMap.BedHalf * 2f, height, 0.05f);
        }
    }
}
