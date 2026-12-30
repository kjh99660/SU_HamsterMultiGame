using UnityEngine;

namespace Assets.Scripts
{
    // 1인칭 화면의 내 앞발. 싸대기를 때릴 때 옆에서 휘둘러 나온다.
    public sealed class PawView
    {
        private readonly Transform _paw;
        private float _time = -1f, _side = 1f;

        public PawView(Transform parent, GoodsModel paint, HamsterStyle style)
        {
            _paw = Object.Instantiate(paint.Chorong.Paw, parent, false).transform;
            _paw.name = "My paw";
            _paw.GetComponentInChildren<MeshRenderer>().sharedMaterial = paint.Chorong.Coat(StyleCatalog.FurColor(style), false, style.Pattern);
            MirrorView.OnlyMine(_paw);
            _paw.gameObject.SetActive(false);
        }

        public void Remove() => Object.Destroy(_paw.gameObject);

        public void Swing(float side)
        {
            _side = side;
            _time = 0f;
        }

        public void Draw(Transform eye)
        {
            bool show = _time >= 0f && eye != null;
            if (_paw.gameObject.activeSelf != show) _paw.gameObject.SetActive(show);
            if (!show) return;
            _time += Time.deltaTime;
            var s = new PawSwing(_side, _time);
            var tip = new Vector3(_side * (0.55f - 0.18f * s.Raise - 0.54f * s.Across - 0.06f * s.Follow),
                -0.36f + 0.36f * s.Raise - 0.045f * s.Follow - 0.5f * s.Lower,
                0.43f + 0.095f * s.Raise - 0.08f * s.Follow);
            // 손목도 손끝과 함께 이동한다. 화면을 가로지를 때도 앞발의 길이는 고정한다.
            const float length = 0.52f;
            var reach = new Vector3(_side * (0.12f - 0.84f * s.Across), 0.84f - 0.27f * s.Across, 0.44f).normalized;
            _paw.localScale = new Vector3(_side, length, 1f);
            _paw.SetPositionAndRotation(eye.TransformPoint(tip - reach * length),
                eye.rotation * Quaternion.LookRotation(reach) * Quaternion.Euler(-90f, 0f, 0f));
            if (_time >= PawSwing.Seconds) _time = -1f;
        }
    }
}
