using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Shaqlaba
{
    internal enum Mode { Smart, Word, Sentence, Force }

    internal sealed class Smart
    {
        private static readonly HashSet<string> Common = new HashSet<string>((
            "ai agent hello world hi hey ok yes no thanks please test testing code project file open save keyboard " +
            "mess program computer laptop you your we me the an a i on to in is are it as of us my go do be at so or by " +
            "and how now today what where new good morning this that for from with work make want like can you " +
            "python javascript openai chatgpt codex google chrome windows whatsapp telegram microsoft github git " +
            "api ui ux css sql html json cpp usb wifi esp32 solidworks vist android iphone pixel react node linux vs vscode " +
            "امور أمور امورك وصير وصار شغلك عندك معك عندو معو احكو ناقشو شوفو جربو " +
            "ناقش صور صورة فيديو فيديوهات تصميم فيني اعطيك وهيك وسهلا ووين " +
            "قطعة قطع قطعك قطعنا خطة تطبيق بطاقة مطار مطبخ طريق مطر سطر طباعة طلب عطلة احتياطي " +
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
            @"[\w.'’‘+%-]+@[\w.-]+|[@#]\w+|[\w'’‘-]+(?:\.[\w'’‘-]+)+(?:/\S*)?|[\w.'’‘-]+(?:[\\/][\w.'’‘-]+)+|" +
            @"[a-z_]\w*(?:\.[a-z_]\w*)*\([^()\r\n]*\)|[a-z_]\w*[ \t]*(?:=>|==|=(?!=))[ \t]*[^\r\n;]+|" +
            @"\w*[\d_]\w*|[a-z'’‘]+(?:-[a-z'’‘]+)+)" +
            @"|[a-z\x60\[\];'’‘,./]+|[\u0621-\u065f\u0670\u0671-\u06d3،؛؟]+",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        private static readonly Regex Latin = new Regex("^[a-zA-Z]+$");
        private static readonly Regex ApostropheWord = new Regex("^[a-zA-Z]+'[a-zA-Z]+$");
        private static readonly char[] Apostrophes = { '\'', '’', '‘' };
        private static readonly Regex Arabic = new Regex(@"^[\u0621-\u065f\u0670\u0671-\u06d3]+$");
        private static readonly Regex Camel = new Regex("[a-z][A-Z]");
        private static readonly Regex SmartQuote = new Regex("(?<=[a-zA-Z])[’‘](?=[a-zA-Z])");
        private static readonly Regex EnglishForm = new Regex(
            @"(?:n't|'s|'ll|'ve|'re|^i'm|^(?:i|you|he|she|it|we|they|who|what|where|that|how|there)'d)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly HashSet<string> personal;
        private readonly Dictionary<string,bool> known = new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        private readonly bool caps;
        internal int Changes;
        internal bool ToArabic;

        internal Smart(IEnumerable<string> words, bool capsLock)
        {
            personal = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string word in words ?? new string[0])
                personal.Add(SmartQuote.Replace(word, "'"));
            caps = capsLock;
        }

        private bool Known(string text)
        {
            if (Common.Contains(text) || personal.Contains(text)) return true;
            if (text.Length < 3 || text.Length > 48) return false;
            bool ar = Arabic.IsMatch(text);
            if (!ar && !Latin.IsMatch(text) && !ApostropheWord.IsMatch(text)) return false;
            bool found;
            if (!known.TryGetValue(text, out found))
            {
                if (known.Count >= 1800) return false;
                found = Spelling.Known(text.ToLowerInvariant(), ar);
                known.Add(text, found);
            }
            return found;
        }

        private bool Protected(string input)
        {
            return input.Length == 0 || input.Length > 60 || personal.Contains(input) || Common.Contains(input) ||
                Camel.IsMatch(input) || (!caps && input.Length > 1 && Latin.IsMatch(input) && input.ToUpperInvariant() == input) ||
                (Known(input) && !(caps && input.ToUpperInvariant() == input && Latin.IsMatch(input)));
        }

        private bool EnglishApostrophe(string word)
        {
            int pos = word.IndexOf('\'');
            if (pos <= 0 || pos == word.Length - 1) return false;
            // Keep English contractions and names, but allow a possible Arabic ط
            // through to the layout and dictionary checks.
            return word.LastIndexOf('\'') != pos || (!caps && char.IsUpper(word[pos + 1])) ||
                EnglishForm.IsMatch(word) || Known(word);
        }

        private string RecognizedFlip(string input)
        {
            bool toArabic;
            string flipped = Layout.Flip(input, true, caps, out toArabic);
            if (flipped == input) return null;
            if (!Known(flipped))
            {
                // Some editors capitalize the first Latin letter of a sentence.
                if (caps || !char.IsUpper(input[0]) || input.Length < 3 ||
                    !(Latin.IsMatch(input) || ApostropheWord.IsMatch(input))) return null;
                flipped = Layout.Flip(input.ToLowerInvariant(), true, false, out toArabic);
                if (!Known(flipped)) return null;
            }
            return flipped;
        }

        private sealed class Candidate
        {
            internal string Text;
            internal bool Arabic, NeedsContext;
        }

        private Candidate Analyze(Match match)
        {
            string s = match.Value;
            if (match.Groups["skip"].Success || Protected(s)) return null;
            int left = 0, right = s.Length;
            while (left < right && !char.IsLetter(s[left]) && s[left] < 0x600) ++left;
            while (right > left && (",.;'’‘[]/،؛؟".IndexOf(s[right - 1]) >= 0)) --right;
            if (left == right) return null;
            string core = s.Substring(left, right - left);
            bool hasEdges = core != s;
            if (hasEdges && Protected(core)) return null;
            bool apostrophe = core.IndexOfAny(Apostrophes) >= 0;
            if (apostrophe)
            {
                core = SmartQuote.Replace(core, "'");
                if (personal.Contains(core) || EnglishApostrophe(core)) return null;
                s = SmartQuote.Replace(s, "'");
            }

            // In Arabic (101), ',' and ';' can be letters even on word boundaries.
            // Try the full key sequence before treating its edges as punctuation.
            bool arabic = core[0] < 128;
            string whole = RecognizedFlip(s);
            if (whole != null && (s[s.Length - 1] != ',' || Common.Contains(whole) || personal.Contains(whole)))
                return new Candidate { Text = whole, Arabic = arabic };
            if (hasEdges)
            {
                // Keep a real sentence terminator after a word ending in a keyboard symbol.
                if (right < s.Length && s.Length > 1)
                {
                    string inner = s.Substring(0, s.Length - 1);
                    string changed = Protected(inner) ? null : RecognizedFlip(inner);
                    if (changed != null)
                        return new Candidate { Text = changed + s[s.Length - 1], Arabic = arabic };
                }
                string middle = RecognizedFlip(core);
                if (middle != null)
                    return new Candidate { Text = s.Substring(0, left) + middle + s.Substring(right), Arabic = arabic };
                if (whole != null) return new Candidate { Text = whole, Arabic = arabic };
            }

            // Do not guess at names, abbreviations or unknown words in isolation.
            if (apostrophe || !arabic || core.Length < 4 || core.Length > 25 || core != core.ToLowerInvariant()) return null;
            bool keySymbols = core.IndexOfAny(new[] { '[', ']', ';', ',' }) >= 0;
            if (!keySymbols && (core.Length < 5 || core.IndexOfAny(new[] { 'a','e','i','o','u' }) >= 0)) return null;
            bool direction;
            string guess = Layout.Flip(core, true, caps, out direction);
            if (!Arabic.IsMatch(guess)) return null;
            return new Candidate { Text = s.Substring(0, left) + guess + s.Substring(right),
                Arabic = true, NeedsContext = true };
        }

        private static bool Adjacent(string text, Match left, Match right)
        {
            if (left.Value.EndsWith(".", StringComparison.Ordinal)) return false;
            for (int i = left.Index + left.Length; i < right.Index; ++i)
                if (text[i] != ' ' && text[i] != '\t') return false;
            return true;
        }

        private static bool Supported(string text, MatchCollection matches, Candidate[] candidates, int index)
        {
            // Only dictionary-backed neighbours count. Guesses cannot seed more guesses.
            int count = 0;
            for (int step = -1; step <= 1; step += 2)
            {
                int prev = index;
                for (int distance = 1; distance <= 2; distance++)
                {
                    int pos = index + distance * step;
                    if (pos < 0 || pos >= candidates.Length) break;
                    var other = candidates[pos];
                    if (other == null || !other.Arabic || other.NeedsContext ||
                        !Adjacent(text, matches[Math.Min(prev, pos)], matches[Math.Max(prev, pos)])) break;
                    if (++count >= 2) return true;
                    prev = pos;
                }
            }
            return false;
        }

        internal string Convert(string text)
        {
            Changes = 0;
            var matches = Tokens.Matches(text);
            var candidates = new Candidate[matches.Count];
            for (int i = 0; i < matches.Count; ++i) candidates[i] = Analyze(matches[i]);
            var result = new StringBuilder(text.Length);
            int copied = 0;
            for (int i = 0; i < matches.Count; ++i)
            {
                var choice = candidates[i];
                if (choice == null || (choice.NeedsContext && !Supported(text, matches, candidates, i))) continue;
                var match = matches[i];
                result.Append(text, copied, match.Index - copied);
                result.Append(choice.Text);
                copied = match.Index + match.Length;
                ++Changes;
                ToArabic = choice.Arabic;
            }
            result.Append(text, copied, text.Length - copied);
            return result.ToString();
        }
    }
}
