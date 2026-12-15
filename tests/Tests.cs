using System;
using System.Threading;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Shaqlaba;

internal static class Tests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint key, uint scan, byte[] state, StringBuilder output, int size, uint flags, IntPtr hkl);
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    private static int passed;
    private static bool live;

    private static void Hotkey(TextBoxBase box, string expected, byte modifier, int hold, bool cancel)
    {
        Wait(80);
        if (Native.Focus() != box.Handle || !Native.ModifiersUp()) throw new Exception("Test lost focus");
        string before = box.Text;
        if (modifier != 0) keybd_event(modifier, 0, 0, UIntPtr.Zero);
        keybd_event(119, 66, 0, UIntPtr.Zero);
        try
        {
            if (hold > 0)
            {
                Wait(hold);
                Equal(before, box.Text);
                if (cancel && Native.Focus() == box.Handle)
                {
                    keybd_event(27, 1, 0, UIntPtr.Zero);
                    keybd_event(27, 1, 2, UIntPtr.Zero);
                    Wait(80);
                }
            }
        }
        finally
        {
            keybd_event(119, 66, 2, UIntPtr.Zero);
            if (modifier != 0) keybd_event(modifier, 0, 2, UIntPtr.Zero);
        }
        Wait(200);
        for (int i = 0; i < 20 && box.Text != expected; ++i) Wait(40);
        Equal(expected, box.Text);
        Console.WriteLine("Live F8 modifier " + modifier + ", hold " + hold + ", cancel " + cancel + " passed");
    }

    private static void Equal(string expected, string actual)
    {
        if (expected != actual) throw new Exception("Expected [" + expected + "] but received [" + actual + "]");
        ++passed;
    }

    private static string Key(uint vk, byte[] state, IntPtr lang)
    {
        var b = new StringBuilder(10);
        ToUnicodeEx(vk, 0, state, b, 10, 4, lang);
        return b.ToString();
    }

    private const string Mixed = "hkh phff hulg شه شلثىف hgd,l";
    private const string Correct = "انا حابب اعمل ai agent اليوم";

    private static string Flip(string input, bool fallback, bool caps)
    {
        bool last;
        return Layout.Flip(input, fallback, caps, out last);
    }

    private static void Keyboard()
    {
        IntPtr en = IntPtr.Zero, ar = IntPtr.Zero;
        foreach (InputLanguage lang in InputLanguage.InstalledInputLanguages)
        {
            if (lang.LayoutName == "Arabic (101)") ar = lang.Handle;
            if (lang.LayoutName == "US") en = lang.Handle;
        }
        if (en != IntPtr.Zero && ar != IntPtr.Zero)
        {
            foreach (bool shift in new[] { false, true })
            {
                var state = new byte[256];
                if (shift) state[16] = 128;
                for (uint k = 48; k <= 222; ++k)
                {
                    if (k > 57 && k < 65 || k > 90 && k < 186 || k > 192 && k < 219) continue;
                    string arabic = Key(k, state, ar), english = Key(k, state, en);
                    Equal(arabic, Flip(english, true, false));
                    Equal(english, Flip(arabic, false, false));
                }
            }
        }
        Equal("السلام عليكم", Flip("hgsghl ugd;l", true, false));
        Equal("hello world", Flip("اثممخ صخقمي", false, false));
        Equal("مرحبا", Flip("LVPFH", true, true));
        Equal("Hello", Flip("أثممخ", false, false));
        Equal("لا لإ لأ لآ", Flip("b T G B", true, false));
        Equal("123 🙂\r\nمرحبا", Flip("123 🙂\r\nlvpfh", true, false));
        bool last;
        Equal(Correct, Layout.Flip(Mixed, false, false, out last));
        Equal("True", last.ToString());
        Equal(Correct, Flip(Mixed, true, false));
        Equal(Mixed, Flip(Correct, false, false));
        Equal("انا حابب اعمل ai agent 123 🙂", Layout.Flip("hkh phff hulg شه شلثىف 123 🙂", true, false, out last));
        Equal("False", last.ToString());
        Equal("hello مرحبا world", Flip("اثممخ lvpfh صخقمي", false, false));
        Equal("اناaiاليوم", Flip("hkhشهhgd,l", false, false));
        Equal("ai  اليوم\t\r\nagent🙂", Flip("شه  hgd,l\t\r\nشلثىف🙂", true, false));
        Equal("ai وين", Flip("شه ,dk", false, false));
        Equal("ai عليكم", Flip("شه ugd;l", false, false));
        Equal("مرحبا abc", Flip("lvpfh شلاؤ", true, false));
        Equal("انا AI", Flip("HKH شه", true, true));
        Equal("123 🙂", Flip("123 🙂", false, false));
        Console.WriteLine("Mapping checks: " + passed);
    }

    internal static void Wait(int ms)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (timer.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(5); }
    }

    private static void SmartTests()
    {
        var smart = new Smart(null, false);
        Equal(Correct, smart.Convert(Mixed));
        Equal(Correct, smart.Convert(Correct));
        Equal("انا اليوم بدي اعمل مشروع جديد باستخدام Python",
            smart.Convert("انا اليوم بدي hulg مشروع جديد باستخدام Python"));
        Equal("اناaiاليوم", smart.Convert("hkhشهhgd,l"));
        Equal("hello مرحبا world", smart.Convert("اثممخ lvpfh صخقمي"));
        Equal("مرحبا! 🙂 hello.", smart.Convert("lvpfh! 🙂 اثممخ."));
        Equal("السلام عليكم", smart.Convert("Hgsghl ugd;l"));
        Equal("انا بدي اعمل مشروع جديد", smart.Convert("hkh f]d hulg lav,u []d]"));
        Equal("كيفك", smart.Convert(";dt;"));
        Equal("test x = hulg", smart.Convert("test x = hulg"));
        Equal("وين", smart.Convert(",dk"));
        Equal("مرحبا وصار عندك", smart.Convert("lvpfh ,whv uk];"));
        Equal("كيفك, هنيك.", smart.Convert(";dt;, ikd;."));
        Equal("انا, مرحبا. hello, world;", smart.Convert("hkh, lvpfh. hello, world;"));
        Equal("بدي شغلك اليوم", smart.Convert("f]d ayg; hgd,l"));
        Equal("شوفو", smart.Convert("a,t,"));
        Equal("VS Code, hello; vs code", smart.Convert("VS Code, hello; vs code"));
        // The apostrophe key is Arabic tah, even between Latin letters.
        Equal("قطعة", smart.Convert("r'um"));
        Equal("بدي قطعة اليوم", smart.Convert("f]d r'um hgd,l"));
        Equal("قطعة, تطبيق. بطاقة", smart.Convert("r'um, j'fdr. f'hrm"));
        Equal("خطة مطار مطبخ", smart.Convert("o'm l'hv l'fo"));
        Equal("قطعة تطبيق", smart.Convert("r’um j‘fdr"));
        Equal("قطعة", smart.Convert("R'um"));
        Equal("قطعة", new Smart(null, true).Convert("R'UM"));
        Equal("'قطعة'", smart.Convert("'r'um'"));
        Equal("قطعك", smart.Convert("r'u;"));
        Equal("مرحبا don't قطعة اليوم", smart.Convert("lvpfh don't r'um hgd,l"));
        Equal("r'um r’um", new Smart(new[] { "r'um" }, false).Convert("r'um r’um"));
        Equal("r'um r’um", new Smart(new[] { "r’um" }, false).Convert("r'um r’um"));
        foreach (string kept in new[] {
            "don't", "don't.", "can't", "we're", "I’m", "i'd", "I’ll", "you've", "he'd", "they’d",
            "John's", "O'Brien", "O’Connor", "o'neill", "rock'n'roll", "well-known", "O'Brien-Smith",
            "r'um.txt", "r'um@example.com", "https://example.org/r'um", "docs/r'um", "\u0060r'um\u0060"
        }) Equal("مرحبا " + kept + " اليوم", smart.Convert("lvpfh " + kept + " hgd,l"));
        var piece = Plan.Make("editor", "r'um", 4, 4, Mode.Word, false, false, false, null, null);
        Equal("قطعة", piece.Result);
        Equal("r'um", Plan.Make("editor", piece.Result, 4, 4, Mode.Word, false, true, false, null, piece.Next).Result);
        // A misspelling with an internal layout key needs two independent neighbours.
        Equal("j]vdffi", smart.Convert("j]vdffi"));
        Equal("مرحبا j]vdffi", smart.Convert("lvpfh j]vdffi"));
        Equal("مرحبا تدريببه اليوم", smart.Convert("lvpfh j]vdffi hgd,l"));
        Equal("مرحبا اليوم تدريببه", smart.Convert("lvpfh hgd,l j]vdffi"));
        Equal("مرحبا اليوم. j]vdffi", smart.Convert("lvpfh hgd,l. j]vdffi"));
        Equal("مرحبا j]vdffi\nاليوم", smart.Convert("lvpfh j]vdffi\nhgd,l"));
        Equal("مرحبا j]vdffi اليوم", new Smart(new[] { "j]vdffi" }, false).Convert("lvpfh j]vdffi hgd,l"));
        Equal("مرحبا https://test.org/a,b j]vdffi اليوم", smart.Convert("lvpfh https://test.org/a,b j]vdffi hgd,l"));
        Equal("مرحبا اليوم VS Code", smart.Convert("lvpfh hgd,l VS Code"));
        string prefix = "تم فتح VS Code  ";
        string wrong = prefix + "f]d ayg; hgd,l";
        string right = prefix + "بدي شغلك اليوم";
        var edit = Plan.Make("editor", wrong, 2, 2, Mode.Smart, false, false, false, null, null);
        Equal(right, edit.Result);
        Equal(prefix, wrong.Substring(0, edit.EditStart));
        Equal("بدي شغلك اليوم", edit.EditText);
        Equal("f]d ayg; hgd,l", edit.OriginalText);
        var restored = Plan.Make("editor", right, right.Length, right.Length, Mode.Smart, false, true, false, null, edit.Next);
        Equal(wrong, restored.Result);
        Equal(prefix, right.Substring(0, restored.EditStart));
        Equal("بدي شغلك اليوم", Plan.Make("editor", wrong, wrong.Length, wrong.Length, Mode.Sentence,
            false, false, false, null, null).Result.Substring(prefix.Length));
        Equal("hello   اعمل\r\n\tHello", smart.Convert("hello   hulg\r\n\tأثممخ"));
        Equal("اعمل lvpfh", new Smart(new[] { "lvpfh" }, false).Convert("hulg lvpfh"));
        foreach (string keep in new[] {
            "https://example.org/hulg?id=hkh", "a@hulg.com", @"D:\hulg\hkh.cs",
            "/tmp/hulg/hkh.py", "hulg.txt", "hulg_123", "hulg()", "myVariable",
            "ESP32 VIST SolidWorks Python", "var hulg = 42;", "if (hulg) { return hkh; }",
            "print(\"lvpfh\")", "\u0060hulg\u0060", "\u0060\u0060\u0060cs\nhulg\n\u0060\u0060\u0060"
        }) Equal(keep, smart.Convert(keep));
        string a = "hgsghl ugd;l", b = "السلام عليكم";
        LastEdit last = null;
        for (int i = 0; i < 12; ++i)
        {
            string input = i % 2 == 0 ? a : b;
            var plan = Plan.Make("a", input, input.Length, input.Length, Mode.Smart, false, i % 2 == 1, false, null, last);
            Equal(i % 2 == 0 ? b : a, plan.Result);
            last = plan.Next;
        }
        var first = Plan.Make("a", "before gh next", 7, 9, Mode.Force, true, false, false, null, null);
        Equal("لا", first.Result);
        var back = Plan.Make("a", "before لا next", 9, 9, Mode.Force, true, true, false, null, first.Next);
        Equal("gh", back.Result);
        Equal("7", back.Start.ToString());
        try { Plan.Make("a", "before لا test", 7, 9, Mode.Force, false, true, false, null, first.Next, true);
            throw new Exception("Queued repeat should ignore changed input"); }
        catch (OperationCanceledException) { ++passed; }
        using (var dictionary = new DictionaryEditor(new[] { "Hulg", "hulg", "مشروعي" }))
            Equal("Hulg مشروعي", String.Join(" ", dictionary.Words));
        Equal("b", Plan.Make("b", "before لا next", 7, 9, Mode.Force, true, true, false, null, first.Next).Result);
        Equal("b", Plan.Make("a", "before لا test", 7, 9, Mode.Force, true, true, false, null, first.Next).Result);
        first.Next.Expires = DateTime.UtcNow.AddSeconds(-1);
        Equal("b", Plan.Make("a", "before لا next", 7, 9, Mode.Force, true, true, false, null, first.Next).Result);
        string text = "hkh. hulg lvpfh   after";
        int caret = text.IndexOf("after");
        var word = Plan.Make("a", text, caret, caret, Mode.Word, false, false, false, null, null);
        Equal("مرحبا   ", word.Result);
        Equal("hkh. hulg مرحبا   after", text.Substring(0,word.Start) + word.Result + text.Substring(word.End));
        var sentence = Plan.Make("a", text, caret, caret, Mode.Sentence, false, false, false, null, null);
        Equal("اعمل مرحبا   ", sentence.Result);
        Equal("hkh. اعمل مرحبا   after", text.Substring(0,sentence.Start) + sentence.Result + text.Substring(sentence.End));
        Equal("اثممخ", Plan.Make("a", "hello", 5, 5, Mode.Force, false, false, false, new[] {"hello"}, null).Result);
        Console.WriteLine("Smart, scope and reversal checks: " + passed);
    }

    private static void Editors(TextBoxBase box)
    {
        using (var form = new Form { Text = "Shaqlaba - test", TopMost = true, Width = 420, Height = 135 })
        {
            box.Multiline = true;
            box.Dock = DockStyle.Fill;
            form.Controls.Add(box);
            form.Show();
            form.Activate();
            box.Focus();
            IntPtr handle = box.Handle;
            using (var ready = new ManualResetEvent(false))
            {
                ThreadPool.QueueUserWorkItem(delegate {
                    try { System.Windows.Automation.AutomationElement.FromHandle(handle).SetFocus(); }
                    finally { ready.Set(); }
                });
                while (!ready.WaitOne(0)) Wait(10);
            }
            Wait(100);
            if (Native.Focus() != box.Handle) throw new Exception("Test editor not focused. " + Native.ClassName(Native.Focus()) + " window " + Native.ClassName(Native.GetForegroundWindow()) + " active " + (Form.ActiveForm == form));
            Console.WriteLine(Native.ClassName(box.Handle));
            box.Text = "hgsghl ugd;l";
            box.ClearUndo();
            box.Select(2, 0);
            new Correction(form.Handle, false, false).Run();
            Equal("السلام عليكم", box.Text);
            Wait(60);
            box.Undo();
            Equal("hgsghl ugd;l", box.Text);
            box.Text = Mixed;
            box.ClearUndo();
            box.Select(box.Text.Length, 0);
            if (live)
            {
                if (Native.Focus() != handle || !Native.ModifiersUp()) throw new Exception("Test lost focus");
                keybd_event((byte)Keys.F8, 66, 0, UIntPtr.Zero);
                keybd_event((byte)Keys.F8, 66, 2, UIntPtr.Zero);
                for (int i = 0; i < 40 && box.Text == Mixed; ++i) Wait(25);
                Console.WriteLine("Live F8: " + box.Text);
            }
            else new Correction(form.Handle, false, false).Run();
            Equal(Correct, box.Text);
            Wait(60);
            box.Undo();
            Equal(Mixed, box.Text);
            box.Text = "قبل " + Mixed + " after";
            box.Select(4, Mixed.Length);
            new Correction(form.Handle, true, false).Run();
            Equal("قبل " + Correct + " after", box.Text);
            const string mixedPrefix = "تم فتح VS Code  ";
            box.Text = mixedPrefix + "lvpfh ,whv uk];";
            box.Select(1, 0);
            var checkPrefix = new Correction(form.Handle, false, false);
            checkPrefix.Run();
            Equal(mixedPrefix + "مرحبا وصار عندك", box.Text);
            var restorePrefix = new Correction(form.Handle, false, false) { Last = checkPrefix.Last };
            restorePrefix.Run();
            Equal(mixedPrefix + "lvpfh ,whv uk];", box.Text);
            if (live && box is TextBox)
            {
                box.Text = "don't f]d r'um hgd,l";
                box.Select(box.TextLength, 0);
                Hotkey(box, "don't بدي قطعة اليوم", 0, 0, false);
                Hotkey(box, "don't f]d r'um hgd,l", 0, 0, false);
                box.Text = "hgsghl ugd;l";
                box.Select(box.TextLength, 0);
                Hotkey(box, "السلام عليكم", 0, 0, false);
                Hotkey(box, "hgsghl ugd;l", 0, 0, false);
                Hotkey(box, "hgsghl ugd;l", 0, 650, true);
                Hotkey(box, "السلام عليكم", 0, 650, false);
                box.Text = "hkh. hulg lvpfh";
                box.Select(box.TextLength, 0);
                Hotkey(box, "hkh. hulg مرحبا", 17, 0, false);
                Hotkey(box, "hkh. hulg lvpfh", 17, 0, false);
                Hotkey(box, "hkh. اعمل مرحبا", 16, 0, false);
                box.Text = "hello";
                box.Select(box.TextLength, 0);
                Hotkey(box, "اثممخ", 18, 0, false);
            }
            box.Text = "first\r\nاثممخ final";
            box.ClearUndo();
            string initial = box.Text;
            box.Select(initial.IndexOf('ا'), 5);
            new Correction(form.Handle, false, false).Run();
            Equal(initial.Replace("اثممخ", "hello"), box.Text);
            Wait(60);
            box.Undo();
            Equal(initial, box.Text);
            box.Select(0, 0);
            try { new Correction(form.Handle, true, false).Run(); throw new Exception("selection mode"); }
            catch (InvalidOperationException) { Equal(initial, box.Text); }
            box.ReadOnly = true;
            try { new Correction(form.Handle, false, false).Run(); throw new Exception("read-only"); }
            catch (InvalidOperationException) { Equal(initial, box.Text); }
            if (box is TextBox)
            {
                box.ReadOnly = false;
                ((TextBox)box).PasswordChar = '*';
                try { new Correction(form.Handle, false, false).Run(); throw new Exception("password"); }
                catch (InvalidOperationException) { Equal(initial, box.Text); }
            }
        }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            live = Array.IndexOf(args, "--live") >= 0;
            Keyboard();
            SmartTests();
            if (Array.IndexOf(args, "--core") >= 0) return 0;
            Editors(new TextBox());
            Editors(new RichTextBox());
            Console.WriteLine("PASS: " + passed);
            return 0;
        }
        catch (Exception e) { Console.WriteLine(e); return 1; }
    }
}
