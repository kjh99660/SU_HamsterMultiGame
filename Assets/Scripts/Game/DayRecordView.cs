using UnityEngine;

namespace Assets.Scripts
{
    // 퇴근 버스 안의 글(임시, IMGUI): 하루의 기록(SYS-16 26~30번)과, 친구를 기다릴 때의 누를 키. 이름은 띄우지 않고 털색, 조끼, 모자 색으로 구분한다.
    public sealed class DayRecordView : MonoBehaviour
    {
        public HomeStage Stage;

        private static readonly string[] _titles = { "넘어짐", "때림", "훔침" };
        private GUIStyle _style;

        private void OnGUI()
        {
            var session = Stage != null ? Stage.Session : null;
            if (session == null || session.Mode != SessionMode.Playing || session.Sim == null || Event.current.type != EventType.Repaint) return;
            if (!Stage.Waiting && Stage.RideTime < 0f) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            float unit = Screen.height / 100f;
            if (Stage.Veil > 0f) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, Stage.Veil));
            if (session.MenuOpen) return;
            bool host = session.Local != null && session.Local == session.Sim.Home.Host();
            if (Stage.Waiting)
            {
                Text(new Rect(0f, 88f * unit, Screen.width, 5f * unit), host ? "Q  내리기   ·   E  누르고 있으면 출발" : "Q  내리기", 2.6f * unit, new Color(1f, 0.9f, 0.55f), TextAnchor.MiddleCenter);
                return;
            }
            float t = Stage.RideTime - CommuteHome.RecordAt;
            if (t > 0f) Record(session, unit, t, host);
        }

        private void Record(GameSession session, float unit, float t, bool host)
        {
            var state = session.Sim.State;
            int rows = 0;
            foreach (var p in state.Players) if (p.Present) rows++;
            float wide = Mathf.Min(74f * unit, Screen.width * 0.5f), high = (41f + rows * 11f) * unit, slide = 1f - Mathf.SmoothStep(0f, 1f, t / 0.45f);
            float x = Screen.width - wide - 5f * unit + slide * (wide + 8f * unit), y = (Screen.height - high) * 0.46f, inner = x + 5f * unit, column = (wide - 26f * unit) / 3f;
            Fill(new Rect(x - 0.5f * unit, y - 0.5f * unit, wide + unit, high + unit), new Color(0.98f, 0.78f, 0.25f, 0.95f));
            Fill(new Rect(x, y, wide, high), new Color(0.13f, 0.12f, 0.17f, 0.95f));
            Text(new Rect(inner, y + 3f * unit, wide, 6f * unit), "오늘의 기록", 4f * unit, new Color(1f, 0.87f, 0.5f), TextAnchor.MiddleLeft);

            // 숫자는 하나씩 올라간다.
            float trucks = Count(t - 0.4f), marks = Count(t - 1.1f);
            Text(new Rect(inner, y + 12f * unit, wide, 8f * unit), "보낸 트럭", 3.2f * unit, Color.white, TextAnchor.MiddleLeft);
            Text(new Rect(x, y + 11f * unit, wide - 5f * unit, 9f * unit), $"{Mathf.RoundToInt(state.Shift.DaySent * trucks)} / {state.Shift.DayGoal}대", 6f * unit, Color.white, TextAnchor.MiddleRight);
            Fill(new Rect(inner, y + 22f * unit, wide - 10f * unit, 0.3f * unit), new Color(1f, 1f, 1f, 0.25f));
            for (int c = 0; c < 3; c++) Text(new Rect(x + 21f * unit + column * c, y + 23.5f * unit, column, 5f * unit), _titles[c], 2.6f * unit, new Color(0.8f, 0.8f, 0.86f), TextAnchor.MiddleCenter);

            var most = new int[3];
            foreach (var p in state.Players)
                if (p.Present)
                    for (int c = 0; c < 3; c++) most[c] = Mathf.Max(most[c], Of(p, c));
            float line = y + 29f * unit;
            foreach (var p in state.Players)
            {
                if (!p.Present) continue;
                if (p == session.Local) Fill(new Rect(x + 1.5f * unit, line, wide - 3f * unit, 10f * unit), new Color(1f, 1f, 1f, 0.09f));
                Face(new Rect(inner, line + 1f * unit, 8f * unit, 8f * unit), p.Style);
                if (p == session.Local) Text(new Rect(inner + 9f * unit, line, 6f * unit, 10f * unit), "나", 3f * unit, Color.white, TextAnchor.MiddleLeft);
                for (int c = 0; c < 3; c++)
                {
                    int value = Of(p, c);
                    bool top = value > 0 && value == most[c] && marks >= 1f;   // 가장 큰 숫자를 더 크게
                    Text(new Rect(x + 21f * unit + column * c, line, column, 10f * unit), Mathf.RoundToInt(value * marks).ToString(), (top ? 6.6f : 4.4f) * unit, top ? new Color(1f, 0.84f, 0.32f) : Color.white, TextAnchor.MiddleCenter);
                }
                line += 11f * unit;
            }
            if (Stage.RideTime < HomeSystem.ReadySeconds) return;
            string key = host ? "E  시작 화면으로" : "방장이 끝낼 때까지 함께 달려요";
            Text(new Rect(x, line + 3f * unit, wide, 6f * unit), key, 2.8f * unit, new Color(1f, 0.9f, 0.55f, 0.7f + 0.3f * Mathf.Sin(Time.time * 4f)), TextAnchor.MiddleCenter);
        }

        private static float Count(float t) => Mathf.SmoothStep(0f, 1f, t / 0.9f);

        private static int Of(SimPlayer p, int column) => column == 0 ? p.Falls : column == 1 ? p.Slaps : p.Thefts;

        // 털색 얼굴, 모자, 조끼
        private static void Face(Rect at, HamsterStyle style)
        {
            float u = at.width / 8f;
            Color fur = StyleCatalog.Furs[style.Fur], ink = new Color(0.16f, 0.12f, 0.12f);
            Fill(new Rect(at.x + 0.4f * u, at.y + 1f * u, 2f * u, 2f * u), fur);
            Fill(new Rect(at.x + 5.6f * u, at.y + 1f * u, 2f * u, 2f * u), fur);
            Fill(new Rect(at.x + 1f * u, at.y + 1.8f * u, 6f * u, 4.4f * u), fur);
            Fill(new Rect(at.x + 2.2f * u, at.y + 3.4f * u, 0.9f * u, 0.9f * u), ink);
            Fill(new Rect(at.x + 4.9f * u, at.y + 3.4f * u, 0.9f * u, 0.9f * u), ink);
            Fill(new Rect(at.x + 3.6f * u, at.y + 4.4f * u, 0.8f * u, 0.6f * u), new Color(0.92f, 0.55f, 0.55f));
            Fill(new Rect(at.x + 1f * u, at.y + 6.2f * u, 6f * u, 1.8f * u), StyleCatalog.Vests[style.Vest]);
            if (style.Hat > 0) Fill(new Rect(at.x + 1.2f * u, at.y + 0.6f * u, 5.6f * u, 1.7f * u), StyleCatalog.HatColors[style.HatColor]);
        }

        private void Text(Rect rect, string text, float size, Color color, TextAnchor anchor)
        {
            _style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
            _style.alignment = anchor;
            float d = Mathf.Max(1f, size * 0.06f);
            _style.normal.textColor = new Color(0f, 0f, 0f, 0.7f * color.a);
            _style.Draw(new Rect(rect.x + d, rect.y + d, rect.width, rect.height), text, false, false, false, false);
            _style.normal.textColor = color;
            _style.Draw(rect, text, false, false, false, false);
        }

        private static void Fill(Rect rect, Color color) => GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
    }
}
