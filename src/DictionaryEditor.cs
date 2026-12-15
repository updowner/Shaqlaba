using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardMess
{
    internal sealed class DictionaryEditor : Form
    {
        private readonly TextBox entries = new TextBox();
        internal string[] Words
        {
            get { return entries.Text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); }
        }

        internal DictionaryEditor(string[] words)
        {
            Text = "Keyboard Mess   •   قاموسي";
            Font = new Font("Segoe UI", 10);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ClientSize = new Size(440, 444);
            BackColor = Color.FromArgb(244, 248, 252);
            Controls.Add(new Label { Text = "كلمات ما بدك تتغيّر", RightToLeft = RightToLeft.Yes,
                Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = Color.FromArgb(26, 45, 78),
                Bounds = new Rectangle(20, 15, 400, 40) });
            Controls.Add(new Label { Text = "اكتب كل اسم أو مصطلح بسطر لحاله. لحذف كلمة امسحها واضغط حفظ.",
                RightToLeft = RightToLeft.Yes, Bounds = new Rectangle(20, 60, 400, 54) });
            entries.Multiline = entries.AcceptsReturn = true;
            entries.ScrollBars = ScrollBars.Vertical;
            entries.RightToLeft = RightToLeft.Yes;
            entries.Bounds = new Rectangle(20, 115, 400, 251);
            entries.Lines = words;
            entries.Select(entries.TextLength, 0);
            Controls.Add(entries);
            var save = new Button { Text = "حفظ", Bounds = new Rectangle(294, 386, 126, 38),
                DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(22, 87, 108), ForeColor = Color.White };
            var cancel = new Button { Text = "إلغاء", Bounds = new Rectangle(182, 386, 100, 38),
                DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat };
            Controls.Add(save);
            Controls.Add(cancel);
            CancelButton = cancel;
        }
    }
}
