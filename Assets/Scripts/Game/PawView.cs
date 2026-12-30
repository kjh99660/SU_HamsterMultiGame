using UnityEngine;

namespace Assets.Scripts
{
    // 1인칭 화면의 내 앞발. 싸대기를 때릴 때 옆에서 휘둘러 나온다(임시 모양).
    public sealed class PawView
    {
        private const float _seconds = 0.24f;

        private readonly Transform _paw;
        private float _time = -1f, _side = 1f;

        public PawView(Transform parent, GoodsModel paint, Color32 coat)
        {
            _paw = new GameObject("My paw").transform;
            _paw.SetParent(parent, false);
            var fur = paint.Paint(coat);
            var pink = paint.Paint(new Color32(236, 158, 150, 255));
            GoodsModel.Part(_paw, PrimitiveType.Capsule, new Vector3(0f, 0f, -0.16f), new Vector3(0.12f, 0.16f, 0.12f), new Vector3(90f, 0f, 0f), fur);
            GoodsModel.Part(_paw, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.17f, 0.15f, 0.17f), Vector3.zero, fur);
            foreach (float x in new[] { -0.05f, 0f, 0.05f }) GoodsModel.Part(_paw, PrimitiveType.Sphere, new Vector3(x, 0.01f, 0.08f), Vector3.one * 0.055f, Vector3.zero, pink);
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
            float k = Mathf.Clamp01(_time / _seconds), sweep = Mathf.SmoothStep(0f, 1f, k);
            var at = new Vector3(_side * Mathf.Lerp(0.55f, -0.38f, sweep), -0.12f + Mathf.Sin(sweep * Mathf.PI) * 0.08f, 0.42f + Mathf.Sin(sweep * Mathf.PI) * 0.18f);
            _paw.SetPositionAndRotation(eye.position + eye.rotation * at, eye.rotation * Quaternion.Euler(0f, _side * Mathf.Lerp(35f, -55f, sweep), _side * -30f));
            if (k >= 1f) _time = -1f;
        }
    }
}
