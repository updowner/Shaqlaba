using System;
using System.Collections.Generic;
using System.Text;

namespace KeyboardMess
{
    internal static class Layout
    {
        // US and Arabic (101) on the same physical keys. A single key can emit two letters.
        private const string Us = "`1234567890-=qwertyuiop[]\\asdfghjkl;'zxcvbnm,./";
        private const string ShiftUs = "~!@#$%^&*()_+QWERTYUIOP{}|ASDFGHJKL:\"ZXCVBNM<>?";
        private const string Ar = "ذ 1 2 3 4 5 6 7 8 9 0 - = ض ص ث ق ف غ ع ه خ ح ج د \\ ش س ي ب ل ا ت ن م ك ط ئ ء ؤ ر لا ى ة و ز ظ";
        private const string ShiftAr = "ّ ! @ # $ % ^ & * ) ( _ + َ ً ُ ٌ لإ إ ‘ ÷ × ؛ < > | ِ ٍ ] [ لأ أ ـ ، / : \" ~ ْ } { لآ آ ’ , . ؟";
        private static readonly Dictionary<char, string> Forward = new Dictionary<char, string>();
        private static readonly Dictionary<char, char> Reverse = new Dictionary<char, char>();
        private static readonly Dictionary<char, char> LamAlef = new Dictionary<char, char>();

        static Layout()
        {
            Add(Us, Ar);
            Add(ShiftUs, ShiftAr);
        }

        private static void Add(string us, string ar)
        {
            string[] keys = ar.Split(' ');
            if (keys.Length != us.Length) throw new InvalidOperationException();
            for (int i = 0; i < us.Length; ++i)
            {
                Forward.Add(us[i], keys[i]);
                if (keys[i].Length == 2) LamAlef.Add(keys[i][1], us[i]);
                else Reverse.Add(keys[i][0], us[i]);
            }
        }

        // A comma may stand for و on US or for Shift+< on Arabic (101).
        // Use the first unambiguous key in the word for leading punctuation.
        private static bool? Direction(char key)
        {
            bool us = Forward.ContainsKey(key);
            return us == Reverse.ContainsKey(key) ? (bool?)null : us;
        }

        private static bool FirstDirection(string text, int start, bool fallback, bool stopAtSpace)
        {
            for (int i = start; i < text.Length; ++i)
            {
                if (stopAtSpace && char.IsWhiteSpace(text[i])) break;
                bool? direction = Direction(text[i]);
                if (direction.HasValue) return direction.Value;
            }
            return fallback;
        }

        public static string Flip(string text, bool defaultToArabic, bool capsLock, out bool toArabic)
        {
            var result = new StringBuilder(text.Length);
            toArabic = FirstDirection(text, 0, defaultToArabic, false);
            for (int i = 0; i < text.Length; ++i)
            {
                char key = text[i];
                if (char.IsWhiteSpace(key))
                {
                    result.Append(key);
                    continue;
                }
                // Switch immediately even if two scripts touch without a space.
                // The final direction also determines the layout for continued typing.
                if (i > 0 && char.IsWhiteSpace(text[i - 1]))
                    toArabic = FirstDirection(text, i, toArabic, true);
                else
                    toArabic = Direction(key) ?? toArabic;
                if (toArabic)
                {
                    string value;
                    if (Forward.TryGetValue(WithCaps(key, capsLock), out value)) result.Append(value);
                    else result.Append(key);
                }
                else
                {
                    char value;
                    if (key == 'ل' && i + 1 < text.Length && LamAlef.TryGetValue(text[i + 1], out value))
                    {
                        result.Append(WithCaps(value, capsLock));
                        ++i;
                    }
                    else if (Reverse.TryGetValue(key, out value)) result.Append(WithCaps(value, capsLock));
                    else result.Append(key);
                }
            }
            return result.ToString();
        }

        private static char WithCaps(char key, bool caps)
        {
            if (caps && ((key >= 'A' && key <= 'Z') || (key >= 'a' && key <= 'z')))
                return (char)(key ^ 32);
            return key;
        }
    }
}
