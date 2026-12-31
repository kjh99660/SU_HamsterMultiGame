using UnityEngine;

namespace Assets.Scripts
{
    // 1인칭 화면의 내 앞발. 한 손으로 때리거나 두 손을 번갈아 톱밥을 판다.
    public sealed class PawView
    {
        private readonly Transform _paw, _left;
        private float _time = -1f, _side = 1f;
        private DigMotion _dig;

        public PawView(Transform parent, GoodsModel paint, HamsterStyle style)
        {
            _paw = Object.Instantiate(paint.Chorong.Paw, parent, false).transform;
            _paw.name = "My paw";
            _paw.GetComponentInChildren<MeshRenderer>().sharedMaterial = paint.Chorong.Coat(StyleCatalog.FurColor(style), false, style.Pattern);
            MirrorView.OnlyMine(_paw);
            _paw.gameObject.SetActive(false);
            _left = Object.Instantiate(_paw, parent, false);
            _left.name = "My left paw";
        }

        public Transform Root => _paw;
        public Transform Left => _left;

        public void Remove()
        {
            Object.Destroy(_paw.gameObject);
            Object.Destroy(_left.gameObject);
        }

        public void Swing(float side)
        {
            _side = side;
            _time = 0f;
        }

        public void Draw(Transform eye, SimPlayer me)
        {
            if (eye == null || me == null)
            {
                _time = -1f;
                _dig = default;
                SetVisible(false, false);
                return;
            }
            _dig.Step(_time < 0f ? me : null, Time.deltaTime);
            bool digging = _dig.Weight > 0f;
            SetVisible(_time >= 0f || digging, digging);
            if (digging)
            {
                Scoop(eye, _paw, 1f, _dig.Right);
                Scoop(eye, _left, -1f, _dig.Left);
                return;
            }
            if (_time < 0f) return;
            _time += Time.deltaTime;
            var s = new PawSwing(_side, _time);
            var tip = new Vector3(_side * (0.55f - 0.18f * s.Raise - 0.54f * s.Across - 0.06f * s.Follow),
                -0.36f + 0.36f * s.Raise - 0.045f * s.Follow - 0.5f * s.Lower,
                0.43f + 0.095f * s.Raise - 0.08f * s.Follow);
            var reach = new Vector3(_side * (0.12f - 0.84f * s.Across), 0.84f - 0.27f * s.Across, 0.44f).normalized;
            Place(eye, _paw, _side, tip, reach);
            if (_time >= PawSwing.Seconds) _time = -1f;
        }

        private void SetVisible(bool main, bool left)
        {
            if (_paw.gameObject.activeSelf != main) _paw.gameObject.SetActive(main);
            if (_left.gameObject.activeSelf != left) _left.gameObject.SetActive(left);
        }

        private void Scoop(Transform eye, Transform paw, float side, Vector2 stroke)
        {
            var tip = new Vector3(side * (0.18f - 0.10f * stroke.x + 0.07f * stroke.y),
                -0.16f + 0.12f * stroke.x - 0.055f * stroke.y - 0.43f * (1f - _dig.Weight),
                0.48f + 0.055f * stroke.x - 0.03f * stroke.y);
            var reach = new Vector3(-side * (0.37f + 0.18f * stroke.x - 0.21f * stroke.y),
                0.82f - 0.23f * stroke.y, 0.64f + 0.19f * stroke.y).normalized;
            Place(eye, paw, side, tip, reach);
        }

        // 손목도 손끝과 함께 이동한다. 화면을 가로지를 때도 앞발의 길이는 고정한다.
        private static void Place(Transform eye, Transform paw, float side, Vector3 tip, Vector3 reach)
        {
            const float length = 0.52f;
            paw.localScale = new Vector3(side, length, 1f);
            paw.SetPositionAndRotation(eye.TransformPoint(tip - reach * length),
                eye.rotation * Quaternion.LookRotation(reach) * Quaternion.Euler(-90f, 0f, 0f));
        }
    }
}
