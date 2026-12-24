namespace Assets.Scripts
{
    // 소리 한 가지의 값. Resources/Sounds/Sounds.csv의 한 줄이다.
    public sealed class SoundDef
    {
        public string Key;
        public float Volume = 0.7f;
        public float Reach = 20f;     // 이 거리(m)에서 들리지 않게 된다
        public float Pitch = 1f;
        public float Jitter = 0.05f;  // 틀 때마다 높이를 이만큼 흔든다
        public float Gap = 0.04f;     // 같은 소리를 다시 틀 때까지의 가장 짧은 초
        public float Last = -100f;    // 마지막으로 튼 때
        public int Variant = -1;      // 마지막으로 튼 파일
    }
}
