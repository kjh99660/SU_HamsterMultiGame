using UnityEngine;

namespace Assets.Scripts
{
    public struct AimHit
    {
        public AimKind Kind;
        public int Thing;         // Thing, Label, Loot: SimThing.Id
        public int Lane;          // Truck: 자리. Vendor: 자판기 번호. Cigar, Feed: AI 번호. Locker, Loot: 사물함 번호
        public float Distance;    // 눈에서의 거리
        public Vector3 Point;     // Truck: 놓으려고 가리킨 자리
    }
}
