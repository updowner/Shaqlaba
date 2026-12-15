using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Forms;

namespace Shaqlaba
{
    internal sealed class Correction
    {
        private readonly IntPtr window = Native.GetForegroundWindow();
        private IntPtr focus = Native.Focus();
        private readonly bool caps = (Native.GetKeyState(20) & 1) != 0;
        private readonly IntPtr owner;
        private readonly IntPtr arabic, english;
        private readonly bool selectionOnly, switchLanguage;
        private bool arabicActive;
        private const string Unsupported = "حطّ المؤشر بخانة كتابة قابلة للتعديل. بعض التطبيقات ما بتدعم التحويل.";
        private const string TooLong = "النص طويل. حدّد جزء أصغر وجرّب مرة تانية.";
        internal Mode Mode;
        internal LastEdit Last;
        internal string[] Words;
        internal Action<Plan,Point> Confirm;
        internal bool Changed;
        internal bool RepeatOnly;

        internal Correction(IntPtr owner, bool selectionOnly, bool switchLanguage)
        {
            this.owner = owner;
            this.selectionOnly = selectionOnly;
            this.switchLanguage = switchLanguage;
            foreach (InputLanguage lang in InputLanguage.InstalledInputLanguages)
            {
                if (lang.Culture.TwoLetterISOLanguageName == "ar") arabic = lang.Handle;
                if (lang.Culture.TwoLetterISOLanguageName == "en") english = lang.Handle;
            }
        }

        private void CheckFocus()
        {
            if (window == IntPtr.Zero || focus == IntPtr.Zero || Native.GetForegroundWindow() != window ||
                Native.Focus() != focus || !Native.ModifiersUp()) throw new OperationCanceledException();
        }

        internal void Run()
        {
            for (int i = 0; i < 120 && !Native.ModifiersUp(); ++i) Thread.Sleep(10);
            CheckFocus();
            uint pid;
            uint thread = Native.GetWindowThreadProcessId(focus, out pid);
            arabicActive = ((int)Native.GetKeyboardLayout(thread).ToInt64() & 1023) == 1;
            string name = Native.ClassName(focus).ToLowerInvariant();
            bool win32 = name == "edit" || name.StartsWith("richedit") || name.StartsWith("windowsforms10.edit.") ||
                name.StartsWith("windowsforms10.richedit");
            Plan plan = win32 ? ConvertEdit(name.Contains("richedit")) : ConvertAccessible();
            Last = plan.Next;
            Changed = true;
            IntPtr language = plan.ToArabic ? arabic : english;
            thread = Native.GetWindowThreadProcessId(focus, out pid);
            if (switchLanguage && language != IntPtr.Zero && Native.GetForegroundWindow() == window &&
                Native.Focus() == focus && Native.GetKeyboardLayout(thread) != language)
                Native.PostMessage(focus, 0x0050, IntPtr.Zero, language);
        }

        private Plan Prepare(string doc, int start, int end, AutomationElement editor)
        {
            string id = window + ":" + focus;
            if (editor != null) id += ":" + String.Join(".", editor.GetRuntimeId());
            LastEdit prior = Last;
            Last = null;
            Plan plan = Plan.Make(id, doc, start, end, Mode, selectionOnly, arabicActive, caps, Words, prior, RepeatOnly);
            if (Confirm != null) Confirm(plan, Native.CaretPoint());
            CheckFocus();
            return plan;
        }

        private int Send(uint message) { return Native.Send(focus, message, IntPtr.Zero, IntPtr.Zero); }

        private string ReadEdit(IntPtr buffer, int length, bool rich)
        {
            int count = Native.Send(focus, 0xD, (IntPtr)(length + 1), buffer);
            string text = Marshal.PtrToStringUni(buffer, count);
            return rich ? text.Replace("\r\n", "\r") : text;
        }

        private Plan ConvertEdit(bool rich)
        {
            if ((Native.GetWindowLong(focus, -16) & 0x820) != 0 || Send(0xD2) != 0)
                throw new InvalidOperationException(Unsupported);
            int length = Send(0xE);
            if (length <= 0) throw new OperationCanceledException();
            if (length > 2000000) throw new InvalidOperationException(TooLong);
            IntPtr buffer = Marshal.AllocHGlobal((length + 2) * 2 + 8);
            try
            {
                Native.Send(focus, 0xB0, buffer, IntPtr.Add(buffer, 4));
                int start = Marshal.ReadInt32(buffer), end = Marshal.ReadInt32(buffer, 4);
                string doc = ReadEdit(buffer, length, rich);
                Plan plan = Prepare(doc, start, end, null);
                int max = Send(0xD5);
                if (max > 0 && (long)plan.Result.Length + doc.Length - plan.End + plan.Start > max)
                    throw new InvalidOperationException(TooLong);
                Native.Send(focus, 0xB0, buffer, IntPtr.Add(buffer, 4));
                if (start != Marshal.ReadInt32(buffer) || end != Marshal.ReadInt32(buffer, 4) ||
                    length != Send(0xE) || ReadEdit(buffer, length, rich) != doc)
                    throw new OperationCanceledException();
                CheckFocus();
                IntPtr output = Marshal.StringToHGlobalUni(plan.EditText);
                try
                {
                    if (rich) Send(0x458);
                    Native.Send(focus, 0xB1, (IntPtr)plan.EditStart, (IntPtr)plan.End);
                    Native.Send(focus, 0xC2, (IntPtr)1, output);
                    if (rich) Send(0x458);
                }
                finally { Marshal.FreeHGlobal(output); }
                return plan;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        private static TextPatternRange Selection(TextPattern pattern)
        {
            var ranges = pattern.GetSelection();
            if (ranges.Length != 1) throw new InvalidOperationException("حدّد مقطع واحد بس.");
            return ranges[0];
        }

        private void CheckEditor(AutomationElement editor)
        {
            IntPtr current = Native.Focus();
            if (current != focus && Native.GetForegroundWindow() == window &&
                Native.ClassName(focus).StartsWith("Chrome_WidgetWin_") &&
                Native.ClassName(current) == "Chrome_RenderWidgetHostHWND" &&
                Automation.Compare(editor, AutomationElement.FocusedElement)) focus = current;
            CheckFocus();
        }

        private static TextPattern Editable(AutomationElement element)
        {
            if (element == null || element.Current.IsPassword || !element.Current.IsEnabled)
                throw new InvalidOperationException(Unsupported);
            var type = element.Current.ControlType;
            object value;
            if (type != ControlType.Edit && type != ControlType.Document && type != ControlType.ComboBox &&
                type != ControlType.Group) throw new InvalidOperationException(Unsupported);
            if (element.TryGetCurrentPattern(ValuePattern.Pattern, out value) && ((ValuePattern)value).Current.IsReadOnly)
                throw new InvalidOperationException(Unsupported);
            if (!element.TryGetCurrentPattern(TextPattern.Pattern, out value))
                throw new InvalidOperationException(Unsupported);
            var pattern = (TextPattern)value;
            if ((type == ControlType.Document || type == ControlType.Group) &&
                !Object.Equals(pattern.DocumentRange.GetAttributeValue(TextPattern.IsReadOnlyAttribute), false))
                throw new InvalidOperationException(Unsupported);
            return pattern;
        }

        private static int PrefixLength(TextPattern pattern, TextPatternRange selection)
        {
            var prefix = pattern.DocumentRange;
            prefix.MoveEndpointByRange(TextPatternRangeEndpoint.End, selection, TextPatternRangeEndpoint.Start);
            return prefix.GetText(2000001).Length;
        }

        private Plan ConvertAccessible()
        {
            AutomationElement element = AutomationElement.FocusedElement;
            for (int i = 0; i < 6 && (element == null || element.Current.ControlType == ControlType.Pane ||
                element.Current.ControlType == ControlType.Window); ++i)
            {
                Thread.Sleep(60);
                if (Native.GetForegroundWindow() != window) throw new OperationCanceledException();
                element = AutomationElement.FocusedElement;
            }
            TextPattern pattern = Editable(element);
            CheckEditor(element);
            TextPatternRange selection = Selection(pattern);
            if (Native.ClassName(focus).StartsWith("Chrome_WidgetWin_") && element.Current.ClassName == "" &&
                selection.GetText(1).Length == 0 && Automation.Compare(element, AutomationElement.FocusedElement))
            {
                element.SetFocus();
                Thread.Sleep(45);
                CheckEditor(element);
                selection = Selection(pattern);
            }
            string doc = pattern.DocumentRange.GetText(2000001);
            if (doc.Length > 2000000) throw new InvalidOperationException(TooLong);
            string selected = selection.GetText(50001);
            if (selected.Length > 50000) throw new InvalidOperationException(TooLong);
            int start = PrefixLength(pattern, selection);
            int end = start + selected.Length;
            if (end > doc.Length || doc.Substring(start, selected.Length) != selected)
                throw new InvalidOperationException(Unsupported);
            Plan plan = Prepare(doc, start, end, element);
            CheckEditor(element);
            if (!Automation.Compare(element, AutomationElement.FocusedElement) ||
                pattern.DocumentRange.GetText(2000001) != doc || PrefixLength(pattern, Selection(pattern)) != start ||
                Selection(pattern).GetText(50001) != selected) throw new OperationCanceledException();
            if (plan.EditStart != start || plan.End != end)
            {
                if (plan.EditStart == 0 && plan.End == doc.Length)
                    Native.Ctrl(Keys.A);
                else
                {
                    var part = pattern.DocumentRange;
                    if (plan.End != doc.Length)
                    {
                        if (plan.End != end) throw new OperationCanceledException();
                        part.MoveEndpointByRange(TextPatternRangeEndpoint.End, selection, TextPatternRangeEndpoint.End);
                    }
                    part.MoveEndpointByRange(TextPatternRangeEndpoint.Start, part, TextPatternRangeEndpoint.End);
                    part.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, plan.EditStart - plan.End);
                    if (part.GetText(50001) != plan.OriginalText || PrefixLength(pattern, part) != plan.EditStart)
                        throw new InvalidOperationException(Unsupported);
                    part.Select();
                }
                for (int i = 0; i < 10; ++i)
                {
                    Thread.Sleep(25);
                    CheckEditor(element);
                    if (Selection(pattern).GetText(50001) == plan.OriginalText) break;
                }
            }
            using (var paste = new Paste(owner))
            {
                paste.Insert(plan.EditText, delegate {
                    CheckEditor(element);
                    var current = Selection(pattern);
                    if (!Automation.Compare(element, AutomationElement.FocusedElement) ||
                        current.GetText(50001) != plan.OriginalText || PrefixLength(pattern, current) != plan.EditStart)
                        throw new OperationCanceledException();
                    CheckFocus();
                });
            }
            return plan;
        }

        // Opt-in only. Read a short range at the caret without selecting, copying, or saving it.
        internal static string Suggest(string[] words)
        {
            var editor = AutomationElement.FocusedElement;
            var pattern = Editable(editor);
            var range = Selection(pattern);
            if (range.GetText(1).Length != 0) return null;
            range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, -120);
            string text = range.GetText(120);
            int line = text.LastIndexOfAny(new[] { '\r', '\n' });
            if (line >= 0) text = text.Substring(line + 1);
            if (text.Length < 5 || text.IndexOf('@') >= 0 || text.IndexOf("://", StringComparison.Ordinal) >= 0) return null;
            var smart = new Smart(words, (Native.GetKeyState(20) & 1) != 0);
            string suggestion = smart.Convert(text);
            return smart.Changes >= 2 && Automation.Compare(editor, AutomationElement.FocusedElement) ? suggestion : null;
        }
    }
}
