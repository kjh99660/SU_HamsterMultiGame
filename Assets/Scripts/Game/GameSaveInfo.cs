using System;

namespace Assets.Scripts
{
    // 저장한 게임의 머리말. 시작 화면이 읽는다.
    public sealed class GameSaveInfo
    {
        public DateTime SavedAt;      // 이 컴퓨터의 시각
        public int Shift, Seeds, Players;   // 끝낸 근무의 번호, 가진 해바라기씨, 저장할 때의 인원
        public bool Lunch, Leaving;
    }
}
