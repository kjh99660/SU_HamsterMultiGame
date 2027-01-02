using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts
{
    // 센터 위쪽 벽의 큰 전광판(P-259): 가지고 있는 해바라기씨와 엔딩 목표.
    public sealed class ScoreBoard
    {
        private const int _lamps = 30;

        private readonly Text _count;
        private readonly Image[] _bars = new Image[_lamps];
        private readonly Color _on = new Color32(255, 176, 52, 255), _off = new Color32(62, 50, 40, 255), _full = new Color32(120, 224, 112, 255);
        private int _seeds = -1;
        private float _flash;

        public ScoreBoard(Transform parent, GoodsModel paint)
        {
            var root = new GameObject("Score board").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(-12.98f, 5.75f, 14.5f);   // 벽의 기둥 두 개(x -15.98, -9.98, 앞면 z 14.66)와 환기구보다 앞이고, 매달린 조명(아래 끝 y 7.08)보다 아래다
            var frame = paint.Paint(new Color32(52, 56, 62, 255));
            GoodsModel.Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(6.6f, 2.3f, 0.2f), Vector3.zero, frame);
            GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0f, 0f, -0.08f), new Vector3(6.3f, 2f, 0.1f), Vector3.zero, paint.Paint(new Color32(22, 20, 22, 255)));
            foreach (float x in new[] { -3f, 3f }) GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(x, 0f, 0.13f), new Vector3(0.3f, 1.6f, 0.1f), Vector3.zero, frame);   // 기둥에 거는 받침

            var screen = new GameObject("Screen", typeof(RectTransform)).AddComponent<Canvas>();
            screen.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)screen.transform;
            rect.SetParent(root, false);
            rect.localPosition = new Vector3(0f, 0f, -0.14f);
            rect.sizeDelta = new Vector2(1260f, 400f);
            rect.localScale = Vector3.one * 0.005f;
            UiKit.Text(rect, "모은 해바라기씨", new Vector2(40f, -22f), new Vector2(700f, 70f), 52, _on);
            _count = UiKit.Text(rect, "", new Vector2(40f, -92f), new Vector2(1180f, 190f), 140, _on, TextAnchor.MiddleCenter);
            for (int i = 0; i < _lamps; i++) _bars[i] = UiKit.Paint(UiKit.Box(rect, "Lamp", new Vector2(0f, 1f), new Vector2(40f + i * 39.6f, -310f), new Vector2(32f, 54f)), _off);
        }

        public void Draw(GameSim sim)
        {
            int seeds = sim.State.TeamSeeds;
            const int goal = UpgradeTable.EndingSeeds;
            _flash = Mathf.Max(0f, _flash - Time.deltaTime);
            _count.color = Color.Lerp(_on, Color.white, _flash);
            if (seeds == _seeds) return;
            if (_seeds >= 0 && seeds > _seeds) _flash = 1f;
            _seeds = seeds;
            _count.text = $"{seeds:N0} / {goal:N0}";
            int lit = Mathf.Clamp(Mathf.FloorToInt(seeds * (float)_lamps / goal), 0, _lamps);
            for (int i = 0; i < _lamps; i++) _bars[i].color = i >= lit ? _off : seeds >= goal ? _full : _on;
        }
    }
}
