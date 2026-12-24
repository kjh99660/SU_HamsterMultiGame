namespace Assets.Scripts
{
    // 햄스터 꾸미기(P-107, P-179, P-210). 값은 목록의 번호이고, 색과 모양은 StyleCatalog에 있다.
    // 내 컴퓨터에 저장하고(GameSettings), 판에 들어갈 때 명령 "Look:털,조끼,모자,모자색,소품"으로 모두에게 알린다.
    public struct HamsterStyle
    {
        public const int Furs = 8, Vests = 8, Hats = 6, HatColors = 10, Extras = 5;
        public const string Action = "Look:";

        public int Fur, Vest, Hat, HatColor, Extra;

        public string Key => $"{Action}{Fur},{Vest},{Hat},{HatColor},{Extra}";

        public static bool TryParse(string key, out HamsterStyle style)
        {
            style = default;
            if (key == null || !key.StartsWith(Action, System.StringComparison.Ordinal)) return false;
            var parts = key.Substring(Action.Length).Split(',');
            if (parts.Length != 5) return false;
            if (!int.TryParse(parts[0], out style.Fur) || !int.TryParse(parts[1], out style.Vest) || !int.TryParse(parts[2], out style.Hat) ||
                !int.TryParse(parts[3], out style.HatColor) || !int.TryParse(parts[4], out style.Extra)) return false;
            style = style.Safe();
            return true;
        }

        // 목록에 없는 번호는 처음 것으로 바꾼다.
        public HamsterStyle Safe() => new HamsterStyle { Fur = Keep(Fur, Furs), Vest = Keep(Vest, Vests), Hat = Keep(Hat, Hats), HatColor = Keep(HatColor, HatColors), Extra = Keep(Extra, Extras) };

        private static int Keep(int value, int count) => value >= 0 && value < count ? value : 0;

        public bool Same(HamsterStyle o) => Fur == o.Fur && Vest == o.Vest && Hat == o.Hat && HatColor == o.HatColor && Extra == o.Extra;
    }
}
