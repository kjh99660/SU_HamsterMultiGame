using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 취급 주의 물건이 깨지는 모습(P-235): 우유팩은 터져 우유가 튀고, 포도는 퍽 터져 알이 흩어지고, 물통은 산산조각 난다. 상자째 깨지면 골판지 조각도 튄다.
    // 모습만이다. 부딪히거나 집을 수 없고 조금 뒤 사라진다.
    public sealed class BreakView
    {
        private const float _gravity = 11f, _seconds = 1.6f, _puddleSeconds = 7f;

        private sealed class Bit
        {
            public Transform Body;
            public Vector3 Speed, Spin, Size;
            public float Age, Life;
            public bool Puddle;
        }

        private readonly Transform _root;
        private readonly GoodsModel _paint;
        private readonly List<Bit> _bits = new List<Bit>();

        public BreakView(Transform parent, GoodsModel paint)
        {
            _root = new GameObject("Broken bits").transform;
            _root.SetParent(parent, false);
            _paint = paint;
        }

        public void Draw(GameSession session)
        {
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.GoodsBroke) Burst((GoodsKind)Mathf.RoundToInt(e.Amount), e.To, e.Key != null);
            float dt = Time.deltaTime;
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var bit = _bits[i];
                bit.Age += dt;
                if (bit.Age >= bit.Life)
                {
                    Object.Destroy(bit.Body.gameObject);
                    _bits.RemoveAt(i);
                    continue;
                }
                float left = Mathf.Clamp01((bit.Life - bit.Age) / 0.4f);
                if (bit.Puddle)
                {
                    float grow = Mathf.Clamp01(bit.Age * 5f) * left;
                    bit.Body.localScale = new Vector3(bit.Size.x * grow, bit.Size.y, bit.Size.z * grow);
                    continue;
                }
                bit.Speed.y -= _gravity * dt;
                var at = bit.Body.position + bit.Speed * dt;
                float floor = bit.Size.y * 0.5f;
                if (at.y < floor)
                {
                    at.y = floor;
                    bit.Speed = new Vector3(bit.Speed.x * 0.6f, -bit.Speed.y * 0.35f, bit.Speed.z * 0.6f);
                    bit.Spin *= 0.6f;
                }
                bit.Body.position = at;
                bit.Body.Rotate(bit.Spin * dt, Space.World);
                bit.Body.localScale = bit.Size * left;
            }
        }

        private void Burst(GoodsKind kind, Vector3 at, bool box)
        {
            if (kind == GoodsKind.Milk)
            {
                Many(PrimitiveType.Sphere, 14, at, new Color32(246, 248, 250, 255), 0.11f, 0.11f, 3.2f);
                Many(PrimitiveType.Cube, 5, at, new Color32(52, 104, 190, 255), 0.16f, 0.02f, 2.4f);
                Puddle(at, new Color32(240, 243, 246, 255), 0.95f);
            }
            else if (kind == GoodsKind.Grape)
            {
                Many(PrimitiveType.Sphere, 12, at, new Color32(118, 62, 160, 255), 0.13f, 0.13f, 3f);
                Many(PrimitiveType.Sphere, 8, at, new Color32(164, 96, 190, 255), 0.06f, 0.06f, 3.6f);
                Puddle(at, new Color32(120, 60, 146, 255), 0.7f);
            }
            else
            {
                Many(PrimitiveType.Cube, 18, at, new Color32(70, 170, 214, 255), 0.13f, 0.02f, 4f);
                Many(PrimitiveType.Cube, 5, at, new Color32(196, 204, 210, 255), 0.07f, 0.05f, 3f);
                Puddle(at, new Color32(132, 200, 226, 255), 0.8f);
            }
            if (box) Many(PrimitiveType.Cube, 9, at, new Color32(190, 146, 92, 255), 0.26f, 0.025f, 2.6f);
        }

        private void Many(PrimitiveType shape, int count, Vector3 at, Color32 color, float wide, float high, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                float size = Random.Range(0.6f, 1.15f);
                var scale = new Vector3(wide * size, high * size, wide * size * (shape == PrimitiveType.Cube ? Random.Range(0.5f, 1f) : 1f));
                var body = GoodsModel.Part(_root, shape, at, scale, new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), 0f), _paint.Paint(color));
                var way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(0.2f, 1f);
                _bits.Add(new Bit { Body = body, Speed = way * speed * 0.7f + Vector3.up * Random.Range(0.4f, 1f) * speed, Spin = new Vector3(Random.Range(-500f, 500f), Random.Range(-500f, 500f), 0f), Size = scale, Life = _seconds * Random.Range(0.7f, 1f) });
            }
        }

        private void Puddle(Vector3 at, Color32 color, float wide)
        {
            var size = new Vector3(wide, 0.006f, wide * 0.8f);
            var body = GoodsModel.Part(_root, PrimitiveType.Cylinder, new Vector3(at.x, 0.012f, at.z), Vector3.zero, new Vector3(0f, Random.Range(0f, 360f), 0f), _paint.Paint(color));
            _bits.Add(new Bit { Body = body, Size = size, Life = _puddleSeconds, Puddle = true });
        }
    }
}
