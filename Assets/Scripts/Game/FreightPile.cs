using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 짐칸 안쪽 3.8m를 막은 다른 센터의 더미(P-215). 크기가 제각각인 상자가 빈틈과 들쭉날쭉한 앞면을 두고 쌓여 있다. 트럭마다 다르다.
    // 모습만이다. 규칙은 앞면을 WorkMap.BedEnd의 평면으로 본다. 상자가 그보다 앞으로 나오면 우리 상자와 겹치므로 뒤로만 들어가게 한다.
    public sealed class FreightPile
    {
        private const float _front = WorkMap.BedDepth - WorkMap.PileDepth, _row = 0.8f, _high = 2.36f, _wide = WorkMap.BedHalf * 2f - 0.03f;

        private readonly Transform _bed;
        private readonly GoodsModel _paint;
        private Transform _root;
        private System.Random _random;

        // bed: 짐칸 뒤끝이 원점, z+가 운전석 쪽
        public FreightPile(Transform bed, GoodsModel paint)
        {
            _bed = bed;
            _paint = paint;
            // 플레이어를 막는 판정은 하나로 둔다.
            var wall = new GameObject("Pile stop").AddComponent<BoxCollider>();
            wall.transform.SetParent(bed, false);
            wall.center = new Vector3(0f, WorkMap.BedFloor + WorkMap.BedHeight * 0.5f, _front + 0.05f + WorkMap.PileDepth * 0.5f);
            wall.size = new Vector3(WorkMap.BedHalf * 2f, WorkMap.BedHeight, WorkMap.PileDepth);
        }

        public void Build(int seed, CartonModel cartons)
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
                Object.Destroy(_root.gameObject);
            }
            _random = new System.Random(seed * 7919 + 17);
            _root = new GameObject("Freight pile").transform;
            _root.SetParent(_bed, false);
            // 앞줄과, 틈으로 보이는 뒷줄. 그 뒤는 보이지 않아 한 덩어리로 채운다.
            for (int row = 0; row < 2; row++)
            {
                var cells = new List<Rect>();
                float middle = Range(-0.22f, 0.22f);   // 좌우 더미의 층이 어긋나게 세로로 먼저 나눈다
                Split(new Rect(-_wide * 0.5f, 0f, _wide * 0.5f + middle, _high), cells);
                Split(new Rect(middle, 0f, _wide * 0.5f - middle, _high), cells);
                foreach (var cell in cells) Stack(cell, row, cartons);
            }
            const float rest = WorkMap.PileDepth - _row * 2f;
            GoodsModel.Part(_root, PrimitiveType.Cube, new Vector3(0f, WorkMap.BedFloor + 1.05f, _front + _row * 2f + rest * 0.5f), new Vector3(_wide, 2.1f, rest - 0.04f), Vector3.zero, _paint.Paint(new Color32(112, 82, 54, 255)));
            CartonModel.NoShadow(_root);
        }

        // 네모를 상자 크기가 될 때까지 가른다. 가른 조각은 언제나 아래 조각에 얹혀 있어 떠 보이지 않는다.
        private void Split(Rect cell, List<Rect> into)
        {
            bool wide = cell.width > 0.92f, tall = cell.height > 0.78f;
            if (!wide && !tall)
            {
                into.Add(cell);
                return;
            }
            float k = Range(0.36f, 0.64f);
            if (tall && (!wide || cell.height > cell.width || _random.Next(3) == 0))
            {
                Split(new Rect(cell.x, cell.y, cell.width, cell.height * k), into);
                Split(new Rect(cell.x, cell.y + cell.height * k, cell.width, cell.height * (1f - k)), into);
            }
            else
            {
                Split(new Rect(cell.x, cell.y, cell.width * k, cell.height), into);
                Split(new Rect(cell.x + cell.width * k, cell.y, cell.width * (1f - k), cell.height), into);
            }
        }

        private void Stack(Rect cell, int row, CartonModel cartons)
        {
            bool top = cell.yMax > _high - 0.01f;
            if (top && cell.height < 0.55f && _random.Next(4) == 0) return;   // 맨 위의 빈자리
            float back = 0.02f + Range(0f, 0.13f) + (top ? Range(0f, 0.16f) : 0f);
            float high = top ? cell.height * Range(0.72f, 1f) : cell.height;
            var size = new Vector3(cell.width - Range(0.015f, 0.05f), high - 0.004f, _row - back - 0.01f);
            var at = new Vector3(cell.center.x, WorkMap.BedFloor + cell.y + high * 0.5f, _front + row * _row + back + size.z * 0.5f);
            float yaw = Range(-2.2f, 2.2f);
            int tone = _random.Next(CartonModel.Tones);
            cartons.Build(_root, at, size, yaw, tone);
            if (row > 0) return;
            // 앞면의 끈, 송장, 취급 표시
            var face = new GameObject("Face").transform;
            face.SetParent(_root, false);
            face.localPosition = at;
            face.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float skin = -size.z * 0.5f;
            int mark = _random.Next(10);
            if (mark < 3) GoodsModel.Part(face, PrimitiveType.Cube, new Vector3(Range(-0.1f, 0.1f) * size.x, 0f, 0f), new Vector3(0.06f, size.y + 0.006f, size.z + 0.014f), Vector3.zero, _paint.Paint(new Color32(48, 98, 196, 255)));
            if (mark >= 2 && mark < 8)
            {
                float side = _random.Next(2) == 0 ? -1f : 1f;
                var spot = new Vector3(side * size.x * 0.22f, size.y * Range(-0.12f, 0.18f), skin - 0.008f);
                float tilt = Range(-7f, 7f);
                GoodsModel.Part(face, PrimitiveType.Cube, spot, new Vector3(0.2f, 0.14f, 0.008f), new Vector3(0f, 0f, tilt), _paint.Paint(new Color32(244, 240, 226, 255)));
                GoodsModel.Part(face, PrimitiveType.Cube, spot + new Vector3(0f, 0.025f, -0.003f), new Vector3(0.15f, 0.035f, 0.008f), new Vector3(0f, 0f, tilt), _paint.Paint(new Color32(48, 98, 196, 255)));
                GoodsModel.Part(face, PrimitiveType.Cube, spot + new Vector3(0f, -0.03f, -0.003f), new Vector3(0.15f, 0.014f, 0.008f), new Vector3(0f, 0f, tilt), _paint.Paint(new Color32(70, 74, 80, 255)));
            }
            else if (mark == 8) GoodsModel.Part(face, PrimitiveType.Cube, new Vector3(0f, size.y * 0.1f, skin - 0.008f), new Vector3(0.13f, 0.13f, 0.008f), new Vector3(0f, 0f, 45f), _paint.Paint(new Color32(214, 62, 56, 255)));
        }

        private float Range(float from, float to) => from + (to - from) * (float)_random.NextDouble();
    }
}
