namespace Assets.Scripts
{
    // 식판에 담긴 것(SYS-13 §5)
    public enum MealState
    {
        Full,      // 음식이 담겨 있다. 먹거나 던질 수 있다
        Spilled,   // 엎어져 못 먹는다
        Empty,     // 다 먹은 빈 식판
    }
}
