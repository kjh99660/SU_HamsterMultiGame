namespace Assets.Scripts
{
    // 식당 아주머니의 공격(SYS-13 28~31번). 솥뚜껑으로 막기는 LadyStage.Guard다.
    public enum LadyAttack
    {
        Tray,      // 식판을 던진다. 벽에 두 번까지 튕긴다
        Ladle,     // 국자를 빠르고 곧게 던진다
        Paddle,    // 밥주걱 싸대기. 화면에 밥풀이 붙는다
        Dish,      // 반찬을 넓게 뿌린다. 휘청이기만 한다
    }
}
