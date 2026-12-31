using UnityEngine;

namespace Assets.Scripts
{
    // 물건·상자·송장 하나의 모습. WorkView가 만들고 옮긴다.
    public sealed class ThingView
    {
        public Transform Root;
        public InvoiceFeed Feed;   // 입에 걸린 동안만 쓰는 곡면
        public int Signature;      // 모양이 바뀌었는지 본다(종류, 송장 번호)
        public bool Seen;          // 이번 프레임에 판에 있었다
        public float Spin;         // 구르고 도는 각도. 모습만이다(P-199)
        public OutlineShell Outline;   // 빠루의 흰 테두리. 나머지는 없다
        public bool Fresh = true;  // 방금 만들었다. 부드럽게 끌지 않고 바로 놓는다

        private Transform _cap;
        private Vector3 _closedPosition;
        private Quaternion _closedRotation;

        public void SetBottleCap(Transform cap, bool empty)
        {
            _cap = cap;
            _closedPosition = cap.localPosition;
            _closedRotation = cap.localRotation;
            cap.gameObject.SetActive(!empty);
        }

        // 병을 기울이기 전에 뚜껑을 돌린다. 마시는 도중 떨어뜨리면 미개봉 상태로 돌아간다.
        public void AnimateCap(float progress, bool empty)
        {
            if (_cap == null) return;
            bool show = !empty && progress < 0.46f;
            if (_cap.gameObject.activeSelf != show) _cap.gameObject.SetActive(show);
            if (!show) return;
            float twist = Mathf.SmoothStep(0f, 1f, progress / 0.16f);
            float fly = Mathf.InverseLerp(0.16f, 0.46f, progress);
            // 원본 병 높이를 1로 두고 뚜껑을 오른쪽으로 튕겨 보낸다.
            var shift = new Vector3(1.38f * fly, 0.036f * twist + fly * (2.6f - 2.85f * fly), 0f);
            _cap.SetLocalPositionAndRotation(_closedPosition + shift,
                Quaternion.Euler(410f * fly, -320f * twist, 170f * fly) * _closedRotation);
        }
    }
}
