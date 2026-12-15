using System.Text;

namespace DivingInBangkok
{
    /// <summary>
    /// Legacy uGUI Text cannot position stacked Thai marks. The bundled Kanit fonts carry extra glyphs at U+E100+
    /// (tone marks raised above upper vowels, and marks shifted left for tall consonants ป ฝ ฟ ฬ).
    /// This picks those glyphs. TextMeshPro does its own mark positioning and must not use this.
    /// </summary>
    public static class ThaiShaper
    {
        private static bool IsTone(char c) => c >= '่' && c <= '์';
        private static int ToneIndex(char c) => c - '่';
        private static int UpperIndex(char c) => c switch { 'ั' => 0, 'ิ' => 1, 'ี' => 2, 'ึ' => 3, 'ื' => 4, '็' => 5, 'ํ' => 6, _ => -1 };
        private static bool IsTall(char c) => c == 'ป' || c == 'ฝ' || c == 'ฟ' || c == 'ฬ';

        public static string Shape(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            bool thai = false;
            foreach (char ch in s) if (ch >= 'ั' && ch <= '๎') { thai = true; break; }
            if (!thai) return s;
            var sb = new StringBuilder(s.Length);
            char baseChar = '\0'; bool upper = false;
            foreach (char c in s)
            {
                int u = UpperIndex(c);
                if (u >= 0) { sb.Append(IsTall(baseChar) ? (char)(0xE10F + u) : c); upper = true; continue; }
                if (IsTone(c))
                {
                    int i = ToneIndex(c) * 3;
                    if (upper) sb.Append((char)(0xE100 + i + (IsTall(baseChar) ? 2 : 0)));
                    else if (IsTall(baseChar)) sb.Append((char)(0xE100 + i + 1));
                    else sb.Append(c);
                    continue;
                }
                if (c >= 'ุ' && c <= 'ฺ') { sb.Append(c); continue; }
                baseChar = c; upper = false; sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
