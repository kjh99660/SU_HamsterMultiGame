using UnityEngine;

namespace Assets.Scripts
{
    // 물건·상자·송장 하나의 모습. WorkView가 만들고 옮긴다.
    public sealed class ThingView
    {
        public Transform Root;
        public int Signature;      // 모양이 바뀌었는지 본다(종류, 송장 번호)
        public bool Seen;          // 이번 프레임에 판에 있었다
        public float Spin;         // 구르고 도는 각도. 모습만이다(P-199)
        public OutlineShell Outline;   // 빠루의 흰 테두리. 나머지는 없다
        public bool Fresh = true;  // 방금 만들었다. 부드럽게 끌지 않고 바로 놓는다
    }
}
