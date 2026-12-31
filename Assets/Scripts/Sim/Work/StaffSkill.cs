namespace Assets.Scripts
{
    // 직원마다 따로 올리는 능력(P-272). 순서는 SimWorker.Skills의 자리다.
    public enum StaffSkill
    {
        Walk, Find, Print, Pack, Load,   // 이동 속도, 물건 찾기, 송장 뽑기, 포장하기, 트럭에 싣기
        Focus,                           // 집중력: 놀기 시작할 확률이 준다
        Count
    }
}
