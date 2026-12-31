namespace Assets.Scripts
{
    // 이번 쉬는 시간에 지원한 햄스터(P-270).
    public sealed class SimApplicant
    {
        public int Name;          // StaffSystem.Names의 번호
        public StaffTask Best;    // 잘하는 업무
        public int[] Skills = new int[(int)StaffSkill.Count];
        public int Cost;          // 혼자 할 때의 고용비. 인원 배수는 살 때 곱한다
    }
}
