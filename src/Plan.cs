using System;
using System.Security.Cryptography;
using System.Text;

namespace Shaqlaba
{
    internal sealed class LastEdit
    {
        internal string Target, Fingerprint, Before;
        internal int Start, Size;
        internal Mode Mode;
        internal bool Language;
        internal DateTime Expires;

        internal static string Hash(string text)
        {
            using (var sha = SHA256.Create())
                return System.Convert.ToBase64String(sha.ComputeHash(Encoding.Unicode.GetBytes(text)));
        }
    }

    internal sealed class Plan
    {
        internal int Start, End;
        internal string Result;
        internal bool ToArabic, Repeated;
        internal LastEdit Next;
        // A US semicolon at the end of a word can be Arabic kaf.
        private const string Stops = ".!?؟؛\r\n";
        internal int EditStart;
        internal string EditText, OriginalText;

        private static int Beginning(string doc, int caret, bool word)
        {
            int i = caret;
            while (i > 0 && char.IsWhiteSpace(doc[i - 1])) --i;
            if (word)
            {
                while (i > 0 && !char.IsWhiteSpace(doc[i - 1])) --i;
                return i;
            }
            while (i > 0 && Stops.IndexOf(doc[i - 1]) >= 0) --i;
            while (i > 0)
            {
                char c = doc[i - 1];
                if (c == '\n' || c == '\r' || (Stops.IndexOf(c) >= 0 &&
                    (i == caret || char.IsWhiteSpace(doc[i])))) break;
                --i;
            }
            while (i < caret && char.IsWhiteSpace(doc[i])) ++i;
            return i;
        }

        internal static Plan Make(string target, string doc, int start, int end, Mode mode,
            bool selectionOnly, bool arabicActive, bool caps, string[] personal, LastEdit last, bool repeatOnly = false)
        {
            if (start < 0 || end < start || end > doc.Length) throw new OperationCanceledException();
            bool selected = end > start;
            bool scoped = mode == Mode.Word || mode == Mode.Sentence;
            bool repeat = last != null && last.Target == target && last.Mode == mode &&
                last.Expires > DateTime.UtcNow && last.Fingerprint == LastEdit.Hash(doc) &&
                (selected ? (start == last.Start && end == last.Start + last.Size) :
                 (end == last.Start + last.Size || (last.Start == 0 && last.Size == doc.Length)));
            if (repeatOnly && !repeat) throw new OperationCanceledException();
            if (repeat)
            {
                start = last.Start;
                end = start + last.Size;
            }
            else if (scoped)
                start = Beginning(doc, end, mode == Mode.Word);
            else if (!selected)
            {
                if (selectionOnly) throw new InvalidOperationException("حدّد النص اللي بدك تحوّله أولاً.");
                start = 0;
                end = doc.Length;
            }
            if (end - start > 50000) throw new InvalidOperationException("حدّد مقطع أصغر من ٥٠ ألف حرف.");
            string input = doc.Substring(start, end - start);
            if (String.IsNullOrWhiteSpace(input)) throw new OperationCanceledException();
            var plan = new Plan { Start = start, End = end, Repeated = repeat };
            if (repeat)
            {
                plan.Result = last.Before;
                plan.ToArabic = last.Language;
            }
            else if (mode == Mode.Force)
                plan.Result = Layout.Flip(input, !arabicActive, caps, out plan.ToArabic);
            else
            {
                var smart = new Smart(personal, caps);
                plan.Result = smart.Convert(input);
                plan.ToArabic = smart.ToArabic;
            }
            if (input == plan.Result) throw new OperationCanceledException();
            // Keep the original scope for preview and exact restoration, but leave an
            // unchanged leading run in the editor so mixed-direction text stays in place.
            int prefix = 0;
            if (mode == Mode.Smart)
            {
                while (prefix < input.Length && prefix < plan.Result.Length &&
                    input[prefix] == plan.Result[prefix]) ++prefix;
            }
            plan.EditStart = start + prefix;
            plan.EditText = plan.Result.Substring(prefix);
            plan.OriginalText = input.Substring(prefix);
            string expected = doc.Substring(0, start) + plan.Result + doc.Substring(end);
            plan.Next = new LastEdit {
                Target = target, Fingerprint = LastEdit.Hash(expected), Before = input,
                Start = start, Size = plan.Result.Length, Mode = mode, Language = arabicActive,
                Expires = DateTime.UtcNow.AddMinutes(2)
            };
            return plan;
        }
    }
}
