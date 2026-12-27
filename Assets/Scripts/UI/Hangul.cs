using System.Collections.Generic;
using System.Text;

namespace Assets.Scripts
{
    // 두벌식 한글 입력. 누른 키를 낱자로 모아 두고 글자로 엮는다(송장 입력, P-225).
    // 운영체제의 한글 입력기를 쓰지 않아서 한/영 상태와 상관없이 한글이 써지고, 지우기는 낱자 하나씩이다.
    public static class Hangul
    {
        private const string _first = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        private const string _middle = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
        private const string _last = " ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ";   // 0번은 받침 없음

        private const string _keys = "qwertyuiopasdfghjklzxcvbnm";
        private const string _plain = "ㅂㅈㄷㄱㅅㅛㅕㅑㅐㅔㅁㄴㅇㄹㅎㅗㅓㅏㅣㅋㅌㅊㅍㅠㅜㅡ";
        private const string _shifted = "ㅃㅉㄸㄲㅆㅛㅕㅑㅒㅖㅁㄴㅇㄹㅎㅗㅓㅏㅣㅋㅌㅊㅍㅠㅜㅡ";

        // 두 번 눌러 만드는 낱자: 앞, 뒤, 합친 것
        private static readonly string[] _pairs =
        {
            "ㅗㅏㅘ", "ㅗㅐㅙ", "ㅗㅣㅚ", "ㅜㅓㅝ", "ㅜㅔㅞ", "ㅜㅣㅟ", "ㅡㅣㅢ",
            "ㄱㅅㄳ", "ㄴㅈㄵ", "ㄴㅎㄶ", "ㄹㄱㄺ", "ㄹㅁㄻ", "ㄹㅂㄼ", "ㄹㅅㄽ", "ㄹㅌㄾ", "ㄹㅍㄿ", "ㄹㅎㅀ", "ㅂㅅㅄ",
        };

        // 영문 자판의 글쇠를 두벌식 낱자로. 글쇠가 아니면 그대로 돌려준다.
        public static char FromKey(char key, bool shift)
        {
            int at = _keys.IndexOf(char.ToLowerInvariant(key));
            return at < 0 ? key : shift ? _shifted[at] : _plain[at];
        }

        // 글을 누르는 순서의 낱자로 푼다. 빈칸은 뺀다.
        public static List<char> Keys(string text)
        {
            var keys = new List<char>();
            foreach (char c in text) if (c != ' ') AddKeys(c, keys);
            return keys;
        }

        public static void AddKeys(char c, List<char> into)
        {
            if (c < '가' || c > '힣')
            {
                Split(c, into);
                return;
            }
            int code = c - '가';
            Split(_first[code / 588], into);
            Split(_middle[code % 588 / 28], into);
            if (code % 28 > 0) Split(_last[code % 28], into);
        }

        private static void Split(char c, List<char> into)
        {
            foreach (string pair in _pairs)
            {
                if (pair[2] != c) continue;
                into.Add(pair[0]);
                into.Add(pair[1]);
                return;
            }
            into.Add(c);
        }

        private static char Join(char a, char b)
        {
            foreach (string pair in _pairs) if (pair[0] == a && pair[1] == b) return pair[2];
            return '\0';
        }

        // 낱자를 글자로 엮는다. 아직 다 치지 않은 글자는 친 만큼만 보인다.
        public static string Compose(List<char> keys)
        {
            var text = new StringBuilder();
            char l = '\0', v = '\0', t = '\0';   // 첫소리, 가운뎃소리, 받침
            void Flush()
            {
                if (l != '\0' && v != '\0') text.Append((char)('가' + (_first.IndexOf(l) * 21 + _middle.IndexOf(v)) * 28 + (t != '\0' ? _last.IndexOf(t) : 0)));
                else if (l != '\0') text.Append(l);
                else if (v != '\0') text.Append(v);
                l = v = t = '\0';
            }
            foreach (char c in keys)
            {
                if (_middle.IndexOf(c) >= 0)
                {
                    if (v == '\0') v = c;
                    else if (t == '\0')
                    {
                        char joined = Join(v, c);
                        if (joined != '\0') v = joined;
                        else
                        {
                            Flush();
                            v = c;
                        }
                    }
                    else
                    {
                        // 받침이 다음 글자의 첫소리로 넘어간다. 겹받침이면 뒤의 것만 넘어간다.
                        char next = t;
                        t = '\0';
                        foreach (string pair in _pairs)
                        {
                            if (pair[2] != next) continue;
                            t = pair[0];
                            next = pair[1];
                            break;
                        }
                        Flush();
                        l = next;
                        v = c;
                    }
                }
                else if (_first.IndexOf(c) >= 0)
                {
                    if (l != '\0' && v != '\0')
                    {
                        if (t == '\0' && _last.IndexOf(c) > 0)
                        {
                            t = c;
                            continue;
                        }
                        char joined = t != '\0' ? Join(t, c) : '\0';
                        if (joined != '\0')
                        {
                            t = joined;
                            continue;
                        }
                    }
                    Flush();
                    l = c;
                }
                else
                {
                    Flush();
                    text.Append(c);
                }
            }
            Flush();
            return text.ToString();
        }
    }
}
