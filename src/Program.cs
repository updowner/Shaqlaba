using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("Shaqlaba")]
[assembly: AssemblyProduct("Shaqlaba")]
[assembly: AssemblyDescription("Arabic and English keyboard layout correction")]
[assembly: AssemblyVersion("2.0.1.0")]

namespace Shaqlaba
{
    internal sealed class Tray : Form
    {
        private const string NameText = "Shaqlaba";
        private static readonly string directory = SettingsDirectory();
        private static string SettingsDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string current = Path.Combine(root, NameText);
            string legacy = Path.Combine(root, "Keyboard Mess");
            if (File.Exists(Path.Combine(current, "settings.txt")) || File.Exists(Path.Combine(current, "words.txt")))
                return current;
            return File.Exists(Path.Combine(legacy, "settings.txt")) || File.Exists(Path.Combine(legacy, "words.txt"))
                ? legacy : current;
        }
        private readonly string settings = Path.Combine(directory, "settings.txt");
        private readonly string dictionary = Path.Combine(directory, "words.txt");
        private readonly string[] labels = { "F8", "F9", "Ctrl + Alt + K", "Ctrl + Shift + F8" };
        private readonly Keys[] keys = { Keys.F8, Keys.F9, Keys.K, Keys.F8 };
        private readonly uint[] mods = { 0, 0, 3, 6 };
        private readonly uint[] extraMods = { 2, 4, 1 };
        private readonly string[] extraLabels = { "آخر كلمة     Ctrl + ", "آخر جملة     Shift + ", "عكس حرفي     Alt + " };
        private readonly ToolStripMenuItem[] actions = new ToolStripMenuItem[3];
        private readonly NotifyIcon icon = new NotifyIcon();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem shortcuts = new ToolStripMenuItem("اختصار التصحيح");
        private readonly ToolStripMenuItem selection = new ToolStripMenuItem("تحويل النص المحدّد فقط");
        private readonly ToolStripMenuItem language = new ToolStripMenuItem("تبديل اللغة بعد التصحيح");
        private readonly ToolStripMenuItem indicator = new ToolStripMenuItem("إظهار مؤشّر اللغة");
        private readonly ToolStripMenuItem suggestions = new ToolStripMenuItem("اقتراح التصحيح أثناء الكتابة");
        private readonly Overlay overlay = new Overlay();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 180 };
        private int active = -1;
        private bool busy, suggesting, idleChecked, editing;
        private int runningKey;
        private bool queuedRepeat;
        private IntPtr runningWindow;
        private volatile bool cancelled;
        private IntPtr previousLayout;
        private LastEdit last;
        private string[] words = new string[0];

        private Tray()
        {
            ShowInTaskbar = false;
            Text = NameText;
            icon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            menu.RightToLeft = RightToLeft.Yes;
            menu.Font = new Font("Segoe UI", 10);
            menu.Items.Add(new ToolStripMenuItem("شقلبة   •   Shaqlaba   2.0.1") { Enabled = false });
            menu.Items.Add(new ToolStripSeparator());
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                shortcuts.DropDownItems.Add(new ToolStripMenuItem(labels[i], null, delegate {
                    if (index == active) return;
                    if (TryRegister(index)) Save();
                    else Alert("هالاختصار محجوز. اختار اختصار تاني.");
                }) { RightToLeft = RightToLeft.No });
            }
            menu.Items.Add(shortcuts);
            for (int i = 0; i < actions.Length; ++i)
            {
                actions[i] = new ToolStripMenuItem();
                actions[i].Click += delegate { Help(); };
                menu.Items.Add(actions[i]);
            }
            menu.Items.Add(new ToolStripSeparator());
            language.Checked = indicator.Checked = true;
            foreach (var option in new[] { selection, language, indicator, suggestions })
            {
                option.CheckOnClick = true;
                option.Click += delegate { last = null; overlay.Dismiss(); Save(); };
                menu.Items.Add(option);
            }
            menu.Items.Add("قاموسي الشخصي…", null, delegate { EditWords(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("طريقة الاستخدام", null, delegate { Help(); });
            menu.Items.Add("خروج", null, delegate { if (!busy) Application.ExitThread(); });
            icon.ContextMenuStrip = menu;
            icon.DoubleClick += delegate { Help(); };
            int preferred = 0;
            try
            {
                if (File.Exists(settings))
                {
                    string[] lines = File.ReadAllLines(settings);
                    if (lines.Length >= 3)
                    {
                        int.TryParse(lines[0], out preferred);
                        selection.Checked = lines[1] == "1";
                        language.Checked = lines[2] == "1";
                        if (lines.Length >= 5)
                        {
                            indicator.Checked = lines[3] == "1";
                            suggestions.Checked = lines[4] == "1";
                        }
                    }
                }
                if (File.Exists(dictionary)) words = File.ReadAllLines(dictionary);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (preferred < 0 || preferred >= keys.Length) preferred = 0;
            for (int i = 0; i < keys.Length && active < 0; ++i) TryRegister((preferred + i) % keys.Length);
            if (active < 0) throw new InvalidOperationException("كل الاختصارات محجوزة. سكّر التطبيق اللي حاجزها وجرّب مرة تانية.");
            timer.Tick += Tick;
            timer.Start();
            icon.Visible = true;
            Alert(labels[active] + "  للتصحيح الذكي. ضغطة مطوّلة للمعاينة، وضغطة تانية للاسترجاع.");
        }

        private bool TryRegister(int index)
        {
            if (!Native.RegisterHotKey(Handle, index + 1, mods[index] | 0x4000, (uint)keys[index])) return false;
            if (active >= 0) Native.UnregisterHotKey(Handle, active + 1);
            active = index;
            Keys secondary = active == 1 ? Keys.F9 : Keys.F8;
            for (int i = 0; i < actions.Length; ++i)
            {
                Native.UnregisterHotKey(Handle, 10 + i);
                bool ok = Native.RegisterHotKey(Handle, 10 + i, 0x4000 | extraMods[i], (uint)secondary);
                actions[i].Text = extraLabels[i] + secondary + (ok ? "" : "  (محجوز)");
                actions[i].Enabled = ok;
            }
            for (int i = 0; i < keys.Length; ++i)
                ((ToolStripMenuItem)shortcuts.DropDownItems[i]).Checked = i == index;
            shortcuts.Text = "التصحيح الذكي     " + labels[index];
            icon.Text = NameText + "   •   " + labels[index] + "   عربي ⇄ English";
            return true;
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllLines(settings, new[] { active.ToString(), selection.Checked ? "1" : "0",
                    language.Checked ? "1" : "0", indicator.Checked ? "1" : "0", suggestions.Checked ? "1" : "0" });
            }
            catch (Exception) { Alert("تعذّر حفظ التفضيلات. التغيير رح يضلّ لهالجلسة."); }
        }

        private void EditWords()
        {
            editing = true;
            overlay.Dismiss();
            try
            {
                using (var editor = new DictionaryEditor(words))
                {
                    if (editor.ShowDialog() != DialogResult.OK) return;
                    Directory.CreateDirectory(directory);
                    var next = editor.Words;
                    File.WriteAllLines(dictionary, next);
                    words = next;
                    last = null;
                }
            }
            catch (Exception) { Alert("تعذّر حفظ القاموس. تأكّد من صلاحية الكتابة."); }
            finally { editing = false; }
        }

        private void Tick(object sender, EventArgs e)
        {
            if (last != null && last.Expires <= DateTime.UtcNow) last = null;
            overlay.CheckTarget();
            if (editing || menu.Visible) return;
            if (indicator.Checked)
            {
                uint pid;
                IntPtr layout = Native.GetKeyboardLayout(Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out pid));
                int lang = (int)(layout.ToInt64() & 1023);
                if (layout != previousLayout && previousLayout != IntPtr.Zero && (lang == 1 || lang == 9))
                    overlay.Language(lang == 1);
                previousLayout = layout;
            }
            if (!suggestions.Checked || busy || suggesting || selection.Checked) return;
            uint idle = Native.Idle();
            if (idle < 550) { idleChecked = false; return; }
            if (idleChecked || idle > 1200) return;
            idleChecked = suggesting = true;
            var target = Native.Focus();
            var app = Native.GetForegroundWindow();
            var dictionaryWords = words;
            ThreadPool.QueueUserWorkItem(delegate {
                string result = null;
                try { result = Correction.Suggest(dictionaryWords); }
                catch (Exception) { }
                Post(delegate {
                    suggesting = false;
                    if (result != null && suggestions.Checked && !editing && !busy && !menu.Visible &&
                        Native.Idle() >= 500 && target == Native.Focus() && app == Native.GetForegroundWindow())
                        overlay.Card(Native.CaretPoint(), "قصدك تكتب هيك؟", result,
                            labels[active] + "  لتصحيح الخانة", false);
                });
            });
        }

        private void Alert(string text) { icon.ShowBalloonTip(3000, NameText, text, ToolTipIcon.Info); }

        private void Help()
        {
            MessageBox.Show(labels[active] + "  بيصحّح التحديد أو الخانة حسب القاموس. للمعاينة ضلّ ضاغط، وللإلغاء اضغط Esc.\n" +
                "كرّر نفس الاختصار خلال دقيقتين لاسترجاع النص قبل التصحيح، طالما ما تغيّر محتوى الخانة.\n\n" +
                actions[0].Text + "\n" + actions[1].Text + "\n" + actions[2].Text +
                "\n\nأضف الكلمات اللي بدك تحميها لقاموسك. العكس الحرفي بيتجاهل القواميس.\n" +
                "الاقتراح الاختياري بيقرأ محلياً لحدّ ١٢٠ حرف قبل المؤشّر بعد توقّفك عن الكتابة. ما بيعدّل شي لحاله.",
                NameText, MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        private void Post(Action action)
        {
            try { if (IsHandleCreated) BeginInvoke(action); } catch (InvalidOperationException) { }
        }

        private void Preview(Plan plan, Point point, int key, int started, IntPtr app)
        {
            bool shown = false;
            try
            {
                while (Native.GetAsyncKeyState(key) < 0)
                {
                    int elapsed = unchecked(Environment.TickCount - started);
                    if (cancelled || Native.GetAsyncKeyState(27) < 0 || app != Native.GetForegroundWindow() || elapsed > 30000)
                        throw new OperationCanceledException();
                    if (!shown && elapsed >= 380)
                    {
                        shown = true;
                        Invoke((Action)delegate {
                            Native.RegisterHotKey(Handle, 40, 0x4000, 27);
                            overlay.Card(point, plan.Repeated ? "معاينة الاسترجاع" : "معاينة التصحيح", plan.Result,
                                "فلّت الزر للتطبيق     •     Esc للإلغاء", true);
                        });
                    }
                    Thread.Sleep(15);
                }
            }
            finally
            {
                if (shown) Invoke((Action)delegate { Native.UnregisterHotKey(Handle, 40); overlay.Dismiss(); });
            }
            if (cancelled || Native.GetAsyncKeyState(27) < 0) throw new OperationCanceledException();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg != 0x312) { base.WndProc(ref m); return; }
            int id = m.WParam.ToInt32();
            if (id == 40) { cancelled = true; overlay.Dismiss(); return; }
            if (editing || (id != active + 1 && (id < 10 || id > 12))) return;
            if (busy)
            {
                // While a browser consumes the temporary clipboard, two more presses cancel out.
                if (id == runningKey && runningWindow == Native.GetForegroundWindow() && !overlay.Previewing)
                    queuedRepeat = !queuedRepeat;
                return;
            }
            StartCorrection(id, false);
        }

        private void StartCorrection(int id, bool repeatOnly)
        {
            busy = true;
            cancelled = false;
            queuedRepeat = false;
            runningKey = id;
            overlay.Dismiss();
            int started = Environment.TickCount;
            int key = (int)keys[active];
            IntPtr app = Native.GetForegroundWindow();
            runningWindow = app;
            Mode mode = id < 10 ? Mode.Smart : (Mode)(id - 9);
            var correction = new Correction(Handle, selection.Checked, language.Checked) {
                Mode = mode, Last = last, Words = words, RepeatOnly = repeatOnly
            };
            if (mode == Mode.Smart)
                correction.Confirm = (plan, point) => Preview(plan, point, key, started, app);
            ThreadPool.QueueUserWorkItem(delegate {
                string error = null;
                try { correction.Run(); }
                catch (OperationCanceledException) { }
                catch (InvalidOperationException ex) { error = ex.Message; }
                catch (Exception) { error = "تعذّر التحويل بهالخانة. جرّب تحديد النص أولاً."; }
                Post(delegate {
                    busy = false;
                    if (correction.Changed) last = correction.Last;
                    else if (!cancelled) last = null;
                    if (error != null) Alert(error);
                    if (queuedRepeat && correction.Changed && !editing && app == Native.GetForegroundWindow())
                        StartCorrection(id, true);
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                if (active >= 0) Native.UnregisterHotKey(Handle, active + 1);
                for (int i = 0; i < 3; ++i) Native.UnregisterHotKey(Handle, i + 10);
                Native.UnregisterHotKey(Handle, 40);
                icon.Visible = false;
                icon.Dispose();
                overlay.Dispose();
                menu.Dispose();
            }
            base.Dispose(disposing);
        }

        [STAThread]
        private static void Main()
        {
            bool first;
            // Keep the original mutex so an older copy cannot compete for the same hotkeys.
            using (var mutex = new Mutex(true, @"Local\KeyboardMess.ArEn", out first))
            {
                if (!first) { MessageBox.Show("البرنامج شغّال جنب الساعة.", NameText); return; }
                Application.EnableVisualStyles();
                try { using (var tray = new Tray()) Application.Run(); }
                catch (InvalidOperationException ex) { MessageBox.Show(ex.Message, NameText); }
            }
        }
    }
}
