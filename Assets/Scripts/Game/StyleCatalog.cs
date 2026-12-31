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

        public static readonly string[] PatternNames =
        {
            "스노우 화이트", "아이보리 크림", "블랙", "블랙 밴디드", "도브", "라벤더", "샌드 밴디드", "토터셸", "살구 크림"
        };
        // 기록 화면의 작은 얼굴에만 쓰는 대표색. 모델에는 원본 무늬를 그대로 사용한다.
        private static readonly Color32[] PatternColors =
        {
            new(239,238,243,255), new(247,228,180,255), new(49,48,57,255), new(45,44,52,255),
            new(146,129,123,255), new(113,99,116,255), new(196,156,122,255), new(51,45,48,255), new(247,190,130,255)
        };
        public static Color32 FurColor(HamsterStyle style) =>
            style.Pattern == 0 ? Furs[style.Fur] : PatternColors[style.Pattern - 1];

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

        public static readonly string[] ExtraNames = { "소품 없음", "동그란 안경", "목도리", "리본", "콧수염", "반창고", "선글라스", "삐에로 코" };

        // 저장과 통신에 쓰는 번호를 유지하고, 착용 모델과 목록 아이콘은 같은 이름으로 찾는다.
        internal static string HatItem(int hat) => hat switch
        {
            1 => "SafetyHelmet",
            2 => "Cap",
            3 => "Beanie",
            4 => "Straw",
            5 => "Crown",
            _ => null
        };

        internal static bool TintableExtra(int extra) => extra == 2 || extra == 3;

        internal static string FaceItem(int extra) => extra switch
        {
            1 => "RoundGlasses",
            2 => "Scarf",
            3 => "Ribbon",
            4 => "Moustache",
            5 => "Bandage",
            6 => "Sunglasses",
            7 => "ClownNose",
            _ => null
        };
    }
}
