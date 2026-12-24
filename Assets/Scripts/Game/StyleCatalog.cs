using UnityEngine;

namespace Assets.Scripts
{
    // 꾸미기 목록의 이름과 색(P-210). 번호는 HamsterStyle의 값이다. 더하려면 HamsterStyle의 개수도 함께 늘린다.
    public static class StyleCatalog
    {
        public static readonly Color32[] Furs =
        {
            new Color32(232, 176, 108, 255), new Color32(196, 188, 178, 255), new Color32(172, 116, 70, 255), new Color32(246, 236, 218, 255),
            new Color32(98, 84, 78, 255), new Color32(222, 128, 72, 255), new Color32(150, 160, 178, 255), new Color32(244, 190, 186, 255),
        };
        public static readonly string[] FurNames = { "골든", "실버", "초코", "크림", "다크", "당근", "블루그레이", "딸기우유" };

        public static readonly Color32[] Vests =
        {
            new Color32(198, 255, 40, 255), new Color32(255, 112, 30, 255), new Color32(255, 70, 176, 255), new Color32(40, 236, 236, 255),
            new Color32(255, 222, 30, 255), new Color32(150, 96, 255, 255), new Color32(255, 62, 62, 255), new Color32(60, 230, 130, 255),
        };
        public static readonly string[] VestNames = { "연두", "주황", "분홍", "하늘", "노랑", "보라", "빨강", "초록" };

        public static readonly string[] HatNames = { "모자 없음", "안전모", "캡모자", "털모자", "밀짚모자", "왕관" };

        // 노랑, 파랑, 빨강은 AI의 담당 색(P-108)과 조금 다르게 했다.
        public static readonly Color32[] HatColors =
        {
            new Color32(250, 250, 246, 255), new Color32(255, 148, 48, 255), new Color32(88, 196, 96, 255), new Color32(255, 132, 178, 255), new Color32(148, 110, 226, 255),
            new Color32(64, 70, 82, 255), new Color32(120, 206, 230, 255), new Color32(190, 134, 84, 255), new Color32(255, 232, 130, 255), new Color32(150, 40, 60, 255),
        };
        public static readonly string[] HatColorNames = { "하양", "주황", "초록", "분홍", "보라", "먹색", "하늘", "갈색", "레몬", "와인" };

        public static readonly string[] ExtraNames = { "소품 없음", "동그란 안경", "목도리", "리본", "콧수염" };
    }
}
