using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace TayanTime
{
    // The settings window: everything on one screen. Opened on every manual
    // launch and from the tray (Settings...). Save keeps changes; Cancel or the
    // close button discards them and hides the window.
    class SettingsForm : Form
    {
        // Set by TrayApp.
        public Action<Settings> Saved;       // called after a successful save
        public Action<string> TestPopup;     // shows a short popup with the given message

        private ListBox timeList;
        private DateTimePicker timePicker;
        private TextBox messageBox;
        private Label previewLabel;
        private CheckBox startupBox;
        private CheckBox movieBox;

        public SettingsForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "TayanTime Settings";
            Font = new Font("Malgun Gothic", 9f);    // has Korean characters
            Icon = AppIcon.Full();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(640, 432);

            BuildTimes();
            BuildMessage();
            BuildOptions();

            Button save = AddButton(this, "Save", 452, 392, 84);
            save.Height = 28;
            save.Click += OnSave;
            Button cancel = AddButton(this, "Cancel", 544, 392, 84);
            cancel.Height = 28;
            cancel.Click += delegate { Hide(); };
            CancelButton = cancel;   // Esc = Cancel

            ResumeLayout(false);
        }

        // Fills the window from saved settings.
        public void LoadSettings(Settings s)
        {
            FillTimes(s.Times);
            messageBox.Text = s.Message.Replace("\n", "\r\n");
            startupBox.Checked = Settings.StartupEnabled;
            movieBox.Checked = s.MovieMode;
            timeList.Focus();
        }

        // The close button hides instead of closing, like Cancel.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
            base.OnFormClosing(e);
        }

        // ---- Sections ----

        private void BuildTimes()
        {
            GroupBox g = new GroupBox();
            g.Text = "Reminder times (every day)";
            g.SetBounds(12, 12, 270, 330);
            Controls.Add(g);

            timeList = new ListBox();
            timeList.SelectionMode = SelectionMode.MultiExtended;   // Ctrl+click / Shift+click
            timeList.SetBounds(12, 26, 130, 290);
            g.Controls.Add(timeList);

            timePicker = new DateTimePicker();
            timePicker.Format = DateTimePickerFormat.Custom;
            timePicker.CustomFormat = "h:mm tt";
            timePicker.ShowUpDown = true;
            timePicker.Value = DateTime.Today.AddHours(21);
            timePicker.SetBounds(152, 26, 106, 24);
            g.Controls.Add(timePicker);

            Button add = AddButton(g, "Add", 152, 58, 106);
            add.Click += delegate { AddTime(timePicker.Value.ToString("HH:mm", CultureInfo.InvariantCulture)); };

            Button remove = AddButton(g, "Remove", 152, 90, 106);
            remove.Click += delegate
            {
                // Remove every selected time, from the bottom up so indexes stay valid.
                // GetSelected asks the list itself, item by item, which stays correct
                // however the selection was made.
                for (int i = timeList.Items.Count - 1; i >= 0; i--)
                {
                    if (timeList.GetSelected(i))
                    {
                        timeList.Items.RemoveAt(i);
                    }
                }
            };

            // Step the picker forward; Add still adds it.
            Button plus30 = AddButton(g, "+30", 152, 122, 51);
            plus30.Click += delegate { timePicker.Value = timePicker.Value.AddMinutes(30); };
            Button plus60 = AddButton(g, "+1:00", 207, 122, 51);
            plus60.Click += delegate { timePicker.Value = timePicker.Value.AddHours(1); };

            Button reset = AddButton(g, "Reset to default", 152, 290, 106);
            reset.Click += delegate
            {
                if (Confirm("Replace the list with the default times?"))
                {
                    FillTimes(new List<string>(Defaults.Times));
                }
            };
        }

        private void BuildMessage()
        {
            GroupBox g = new GroupBox();
            g.Text = "Message";
            g.SetBounds(294, 12, 334, 330);
            Controls.Add(g);

            AddText(g, "Use {time} where the current time should appear.", 12, 24, 310, 20);

            messageBox = new TextBox();
            messageBox.Multiline = true;
            messageBox.AcceptsReturn = true;
            messageBox.ScrollBars = ScrollBars.Vertical;
            messageBox.SetBounds(12, 46, 310, 104);
            messageBox.TextChanged += delegate { previewLabel.Text = PopupForm.FormatMessage(MessageText()); };
            g.Controls.Add(messageBox);

            AddText(g, "Preview:", 12, 158, 310, 20);
            previewLabel = new Label();
            previewLabel.BorderStyle = BorderStyle.FixedSingle;
            previewLabel.BackColor = SystemColors.Window;
            previewLabel.UseMnemonic = false;
            previewLabel.Padding = new Padding(4);
            previewLabel.SetBounds(12, 180, 310, 100);
            g.Controls.Add(previewLabel);

            Button test = AddButton(g, "Test popup", 12, 290, 110);
            test.Click += delegate
            {
                if (TestPopup != null)
                {
                    TestPopup(MessageText());
                }
            };

            Button reset = AddButton(g, "Reset to default", 132, 290, 120);
            reset.Click += delegate
            {
                if (Confirm("Replace the message with the default message?"))
                {
                    messageBox.Text = Defaults.Message.Replace("\n", "\r\n");
                }
            };
        }

        private void BuildOptions()
        {
            startupBox = new CheckBox();
            startupBox.Text = "Run at Windows startup (starts quietly in the tray when you sign in)";
            startupBox.AutoSize = true;
            startupBox.Location = new Point(14, 352);
            Controls.Add(startupBox);

            movieBox = new CheckBox();
            movieBox.Text = "Movie Mode: skip reminders while VLC is fullscreen on the main monitor";
            movieBox.AutoSize = true;
            movieBox.Location = new Point(14, 376);
            Controls.Add(movieBox);
        }

        // ---- Save ----

        private void OnSave(object sender, EventArgs e)
        {
            Settings s = new Settings();
            s.Times = CurrentTimes();
            s.Message = MessageText();
            s.MovieMode = movieBox.Checked;
            try
            {
                s.Save();
                // Only touch the startup entry when the box was actually changed, so
                // saving from a test copy doesn't repoint startup at that copy.
                if (startupBox.Checked != Settings.StartupEnabled)
                {
                    Settings.StartupEnabled = startupBox.Checked;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not save settings:\n" + ex.Message, "TayanTime",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Saved != null)
            {
                Saved(s);
            }
            Hide();
        }

        // ---- Times list ----

        private void FillTimes(List<string> times)
        {
            timeList.Items.Clear();
            foreach (string t in times)
            {
                timeList.Items.Add(new TimeItem(t));
            }
            SortTimes(null);
        }

        private void AddTime(string value)
        {
            foreach (TimeItem item in timeList.Items)
            {
                if (item.Value == value)
                {
                    SelectOnly(item);   // already there: just select it
                    return;
                }
            }
            TimeItem added = new TimeItem(value);
            timeList.Items.Add(added);
            SortTimes(added);
        }

        // Sorts so the day starts at 6:00 AM: evening first, after-midnight times last.
        private void SortTimes(TimeItem select)
        {
            List<TimeItem> items = new List<TimeItem>();
            foreach (TimeItem item in timeList.Items)
            {
                items.Add(item);
            }
            items.Sort(delegate(TimeItem a, TimeItem b) { return a.SortKey.CompareTo(b.SortKey); });
            timeList.BeginUpdate();
            timeList.Items.Clear();
            foreach (TimeItem item in items)
            {
                timeList.Items.Add(item);
            }
            timeList.EndUpdate();
            if (select != null)
            {
                SelectOnly(select);
            }
        }

        private void SelectOnly(TimeItem item)
        {
            timeList.ClearSelected();
            timeList.SelectedItem = item;
        }

        private List<string> CurrentTimes()
        {
            List<string> times = new List<string>();
            foreach (TimeItem item in timeList.Items)
            {
                times.Add(item.Value);
            }
            return times;
        }

        private string MessageText()
        {
            return messageBox.Text.Replace("\r\n", "\n");
        }

        // A time in the list: stored as "HH:mm", shown as "6:00 PM".
        private class TimeItem
        {
            public readonly string Value;
            public readonly int SortKey;
            private readonly string display;

            public TimeItem(string value)
            {
                Value = value;
                DateTime t = DateTime.ParseExact(value, "HH:mm", CultureInfo.InvariantCulture);
                int minutes = t.Hour * 60 + t.Minute;
                SortKey = (minutes - 6 * 60 + 24 * 60) % (24 * 60);
                display = t.ToString("h:mm tt", CultureInfo.InvariantCulture);
            }

            public override string ToString()
            {
                return display;
            }
        }

        // ---- Small helpers ----

        private static Label AddText(Control parent, string text, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.UseMnemonic = false;
            l.SetBounds(x, y, w, h);
            parent.Controls.Add(l);
            return l;
        }

        private static Button AddButton(Control parent, string text, int x, int y, int w)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, 26);
            parent.Controls.Add(b);
            return b;
        }

        private bool Confirm(string question)
        {
            return MessageBox.Show(this, question, "TayanTime", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}
