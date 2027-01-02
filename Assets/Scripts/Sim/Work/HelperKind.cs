namespace Assets.Scripts
{
    // 싸움에서 지고 엔딩까지 일하는 보스. 직원 12마리에는 세지 않는다.
    public enum HelperKind
    {
        None,
        Uncle,   // 흡연장 아저씨. 처음 1순위는 싣기
        Lady,    // 식당 아주머니. 처음 1순위는 포장
    }
}
