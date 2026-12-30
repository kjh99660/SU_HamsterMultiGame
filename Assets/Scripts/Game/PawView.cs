using UnityEngine;

namespace Assets.Scripts
{
    // 1인칭 화면의 내 앞발. 싸대기를 때릴 때 옆에서 휘둘러 나온다.
    public sealed class PawView
    {
        private const float _seconds = 0.24f;

        private readonly Transform _paw;
        private float _time = -1f, _side = 1f;

        public PawView(Transform parent, GoodsModel paint, HamsterStyle style)
        {
            _paw = Object.Instantiate(paint.Chorong.Paw, parent, false).transform;
            _paw.name = "My paw";
            var renderer = _paw.GetComponentInChildren<MeshRenderer>();
            renderer.gameObject.layer = MirrorView.FirstPersonLayer;
            renderer.sharedMaterial = paint.Chorong.Coat(StyleCatalog.FurColor(style), false, style.Pattern);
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
            float k = Mathf.Clamp01(_time / _seconds), sweep = Mathf.SmoothStep(0f, 1f, k);
            var at = new Vector3(_side * Mathf.Lerp(0.55f, -0.38f, sweep), -0.12f + Mathf.Sin(sweep * Mathf.PI) * 0.08f, 0.42f + Mathf.Sin(sweep * Mathf.PI) * 0.18f);
            // 앞발의 뿌리는 화면 아래에 두고 발끝이 원래의 타격 궤적을 따른다.
            var wrist = new Vector3(_side * 0.3f, -0.45f, 0.33f);
            var reach = at - wrist;
            // 원본 메시의 어깨에서 발끝까지가 로컬 -Y 방향으로 한 단위다.
            _paw.localScale = new Vector3(_side, reach.magnitude, 1f);
            _paw.SetPositionAndRotation(eye.TransformPoint(wrist), eye.rotation * Quaternion.LookRotation(reach) * Quaternion.Euler(-90f, 0f, 0f));
            if (k >= 1f) _time = -1f;
        }
    }
}
