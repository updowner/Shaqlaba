using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace KeyboardMess
{
    internal enum Mode { Smart, Word, Sentence, Force }

    internal sealed class Smart
    {
        private static readonly HashSet<string> Common = new HashSet<string>((
            "ai agent hello world hi hey ok yes no thanks please test testing code project file open save keyboard " +
            "mess program computer laptop you your we me the an a i on to in is are it as of us my go do be at so or by " +
            "and how now today what where new good morning this that for from with work make want like can you " +
            "python javascript openai chatgpt codex google chrome windows whatsapp telegram microsoft github git " +
            "api ui ux css sql html json cpp usb wifi esp32 solidworks vist android iphone pixel react node linux " +
            "انا أنا انت أنت انتي هو هي هنن نحنا احنا احب بحب حابب حابة حابين اعمل أعمل نعمل تعمل عمل يعمل بعمل اليوم " +
            "بدي بدك بدنا بديك نشتغل بشتغل اشتغل اعرف بعرف بتعرف عم رح راح في فيك فينا فيني مافي ما فيكم معي مع عنا " +
            "هلق هلأ هلاء هلئ هلا هون هنيك وين ليش شو كيف كيفك كيفكن كيفكم شلونك امتى وقت قديش بكرا مبارح كتير " +
            "منيح تمام طيب ليك بس اذا إذا هاد هاي هيك هيدا هل هالشي شي هيي مو مش اي إي ايه لا نعم او أو يلي اللي ان أن " +
            "الى إلى على عن من بعد قبل و ب ل يا كل لو كان عندي لازم بدي ممكن كرمال يعني لسا كمان بدل متل مثل حالك " +
            "الله شكرا شكراً يعطيك العافية عافية السلام مرحبا عليكم وعليكم صباح مساء الخير الحال اهلين أهلا اهلا وسهلا " +
            "برنامج مشروع جديد باستخدام الكيبورد كيبورد اللغة عربي انكليزي انجليزي انكليزية عربيه العربية باللغة غلط صح " +
            "كتابة اكتب بكتب كتبت نص النص كلمة الجملة جملة شغل شغال اشتغلت تمام ممتاز فكرة حلو حلوة حلوين حبيتن " +
            "قلي قولك يلا ليك بليز صديقي عليكم اخبارك أخبارك شلون شلونك فيني حدا خلينا منشان لانه لأنو لانو " +
            "زبط زبطت هيي هيك بدّي هلق بدّي هالشي شوفي بتعرفي بكير كتير ياه ياريت بكرا مبارح بعتلك ابعتلي " +
            "برنامجنا فيست غيث دبي سورية سوريا امجد أمجد غدا الان الآن شكلك بعتلي ابعت ملف افتح جرب تجربة اختبار"
            ).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);

        // Match code and identifiers before attempting to correct individual keyboard runs.
        private static readonly Regex Tokens = new Regex(
            @"(?<skip>\x60{3}[\s\S]*?(?:\x60{3}|\z)|\x60[^\x60\r\n]*\x60|" +
            @"(?m:^[\t ]*(?:(?:using|public|private|class|import|from\s+\w+\s+import|def|function|var|const|let|return|if|for|while|int|string|void|SELECT|INSERT|UPDATE)\b[^\r\n]*[=;:{}()]|(?:#include|//|# |[a-z_]\w*\s*(?:=>|==|=(?!=)))[^\r\n]*)[^\r\n]*)|" +
            @"""(?:[a-z]:\\|\\\\|/)[^""\r\n]+""|(?:https?://|ftp://|www\.|[a-z]:[\\/]|\\\\|\.{1,2}[\\/]|/[\w.-]+/)\S+|" +
            @"[\w.+%-]+@[\w.-]+|[@#]\w+|[\w-]+(?:\.[\w-]+)+(?:/\S*)?|[\w.-]+(?:[\\/][\w.-]+)+|" +
            @"[a-z_]\w*(?:\.[a-z_]\w*)*\([^()\r\n]*\)|[a-z_]\w*[ \t]*(?:=>|==|=(?!=))[ \t]*[^\r\n;]+|" +
            @"\w*[\d_]\w*|[a-z]+(?:['’-][a-z]+)+)" +
            @"|[a-z\x60\[\];',./]+|[\u0621-\u065f\u0670\u0671-\u06d3،؛؟]+",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        private static readonly Regex Latin = new Regex("^[a-zA-Z]+$");
        private static readonly Regex Arabic = new Regex(@"^[\u0621-\u065f\u0670\u0671-\u06d3]+$");
        private static readonly Regex Camel = new Regex("[a-z][A-Z]");
        private readonly HashSet<string> personal;
        private readonly Dictionary<string,bool> known = new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        private readonly bool caps;
        internal int Changes;
        internal bool ToArabic;

        internal Smart(IEnumerable<string> words, bool capsLock)
        {
            personal = new HashSet<string>(words ?? new string[0], StringComparer.OrdinalIgnoreCase);
            caps = capsLock;
        }

        private bool Known(string text)
        {
            if (Common.Contains(text) || personal.Contains(text)) return true;
            if (text.Length < 3 || text.Length > 48) return false;
            bool ar = Arabic.IsMatch(text);
            if (!ar && !Latin.IsMatch(text)) return false;
            bool found;
            if (!known.TryGetValue(text, out found))
            {
                if (known.Count >= 1800) return false;
                found = Spelling.Known(text.ToLowerInvariant(), ar);
                known.Add(text, found);
            }
            return found;
        }

        private string Word(string input)
        {
            if (input.Length == 0 || input.Length > 60 || personal.Contains(input) || Common.Contains(input) ||
                Camel.IsMatch(input) || (!caps && input.Length > 1 && Latin.IsMatch(input) && input.ToUpperInvariant() == input))
                return input;
            bool toArabic;
            string flipped = Layout.Flip(input, true, caps, out toArabic);
            if (flipped == input) return input;
            if (!Known(flipped))
            {
                // Some editors capitalize the first Latin letter of a sentence.
                if (caps || !char.IsUpper(input[0]) || input.Length < 3 || !Latin.IsMatch(input)) return input;
                flipped = Layout.Flip(input.ToLowerInvariant(), true, false, out toArabic);
                if (!Known(flipped)) return input;
            }
            // For ambiguous short words, prefer what the user actually typed.
            if (Known(input) && !(caps && input.ToUpperInvariant() == input && Latin.IsMatch(input))) return input;
            Changes++;
            ToArabic = toArabic;
            return flipped;
        }

        private string Token(Match match)
        {
            string s = match.Value;
            if (match.Groups["skip"].Success || s.Length > 64 || personal.Contains(s)) return s;
            int left = 0, right = s.Length;
            while (left < right && !char.IsLetter(s[left]) && s[left] < 0x600) ++left;
            while (right > left && (",.;'[]/،؛؟".IndexOf(s[right - 1]) >= 0)) --right;
            if (left == right) return s;
            if (left != 0 || right != s.Length)
            {
                string core = s.Substring(left, right - left);
                if (Known(core)) return s;
                string changed = Word(core);
                if (changed != core) return s.Substring(0, left) + changed + s.Substring(right);
            }
            return Word(s);
        }

        internal string Convert(string text)
        {
            Changes = 0;
            return Tokens.Replace(text, Token);
        }
    }
}
