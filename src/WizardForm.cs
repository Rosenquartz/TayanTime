using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace TayanTime
{
    // The setup wizard: Welcome, Times, Message, Options, Summary. Used on first
    // run and for later edits (tray > Settings...). Finish saves; Cancel or the
    // close button discards changes and hides the wizard.
    class WizardForm : Form
    {
        // Set by TrayApp.
        public Action<Settings> Finished;    // called after a successful save
        public Action<string> TestPopup;     // shows a short popup with the given message

        private Panel[] pages;
        private int page;
        private Button backButton;
        private Button nextButton;
        private Font titleFont;

        private ListBox timeList;
        private DateTimePicker timePicker;
        private TextBox messageBox;
        private Label previewLabel;
        private CheckBox startupBox;
        private CheckBox movieBox;
        private TextBox summaryBox;

        public WizardForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "TayanTime Settings";
            Font = new Font("Malgun Gothic", 9f);    // has Korean characters
            titleFont = new Font("Malgun Gothic", 12f, FontStyle.Bold);
            Icon = SystemIcons.Information;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(600, 420);

            // Left banner.
            Panel banner = new Panel();
            banner.BackColor = Color.FromArgb(0, 70, 140);
            banner.SetBounds(0, 0, 160, 364);
            Label bannerText = new Label();
            bannerText.Text = "TayanTime";
            bannerText.ForeColor = Color.White;
            bannerText.Font = new Font("Malgun Gothic", 14f, FontStyle.Bold);
            bannerText.AutoSize = true;
            bannerText.Location = new Point(14, 20);
            banner.Controls.Add(bannerText);
            Controls.Add(banner);

            // Divider and buttons.
            Label divider = new Label();
            divider.BorderStyle = BorderStyle.Fixed3D;
            divider.SetBounds(0, 364, 600, 2);
            Controls.Add(divider);

            backButton = AddButton(this, "< Back", 318, 378, 80);
            backButton.Click += delegate { ShowPage(page - 1); };
            nextButton = AddButton(this, "Next >", 400, 378, 80);
            nextButton.Click += OnNext;
            Button cancelButton = AddButton(this, "Cancel", 504, 378, 80);
            cancelButton.Click += delegate { Hide(); };
            CancelButton = cancelButton;   // Esc = Cancel

            pages = new Panel[] { BuildWelcome(), BuildTimes(), BuildMessage(), BuildOptions(), BuildSummary() };
            foreach (Panel p in pages)
            {
                p.SetBounds(176, 16, 408, 340);
                p.Visible = false;
                Controls.Add(p);
            }
            ResumeLayout(false);
        }

        // Fills the pages from saved settings and goes to the first page.
        public void LoadSettings(Settings s)
        {
            FillTimes(s.Times);
            messageBox.Text = s.Message.Replace("\n", "\r\n");
            startupBox.Checked = Settings.StartupEnabled;
            movieBox.Checked = s.MovieMode;
            ShowPage(0);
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

        // ---- Pages ----

        private Panel BuildWelcome()
        {
            Panel p = NewPage("Welcome to TayanTime");
            AddText(p,
                "TayanTime reminds you of the time with a short notice on top of " +
                "whatever you are doing, games included.\n\n" +
                "This wizard sets the reminder times, the message, and a few options. " +
                "You can open it again any time from the tray icon (Settings...).\n\n" +
                "Click Next to continue.",
                0, 40, 408, 200);
            return p;
        }

        private Panel BuildTimes()
        {
            Panel p = NewPage("Reminder times");
            AddText(p, "A reminder is shown at each of these times, every day.", 0, 32, 408, 20);

            timeList = new ListBox();
            timeList.SetBounds(0, 60, 200, 264);
            p.Controls.Add(timeList);

            timePicker = new DateTimePicker();
            timePicker.Format = DateTimePickerFormat.Custom;
            timePicker.CustomFormat = "h:mm tt";
            timePicker.ShowUpDown = true;
            timePicker.Value = DateTime.Today.AddHours(21);
            timePicker.SetBounds(216, 60, 130, 24);
            p.Controls.Add(timePicker);

            Button add = AddButton(p, "Add", 216, 92, 130);
            add.Click += delegate { AddTime(timePicker.Value.ToString("HH:mm", CultureInfo.InvariantCulture)); };

            Button remove = AddButton(p, "Remove", 216, 124, 130);
            remove.Click += delegate
            {
                if (timeList.SelectedIndex >= 0)
                {
                    timeList.Items.RemoveAt(timeList.SelectedIndex);
                }
            };

            Button reset = AddButton(p, "Reset to default", 216, 298, 130);
            reset.Click += delegate
            {
                if (Confirm("Replace the list with the default times?"))
                {
                    FillTimes(new List<string>(Defaults.Times));
                }
            };
            return p;
        }

        private Panel BuildMessage()
        {
            Panel p = NewPage("Message");
            AddText(p, "Use {time} where the current time should appear.", 0, 32, 408, 20);

            messageBox = new TextBox();
            messageBox.Multiline = true;
            messageBox.AcceptsReturn = true;
            messageBox.ScrollBars = ScrollBars.Vertical;
            messageBox.SetBounds(0, 60, 408, 100);
            messageBox.TextChanged += delegate { previewLabel.Text = PopupForm.FormatMessage(MessageText()); };
            p.Controls.Add(messageBox);

            AddText(p, "Preview:", 0, 170, 408, 20);
            previewLabel = new Label();
            previewLabel.BorderStyle = BorderStyle.FixedSingle;
            previewLabel.BackColor = SystemColors.Window;
            previewLabel.UseMnemonic = false;
            previewLabel.Padding = new Padding(4);
            previewLabel.SetBounds(0, 192, 408, 96);
            p.Controls.Add(previewLabel);

            Button test = AddButton(p, "Test popup", 0, 298, 120);
            test.Click += delegate
            {
                if (TestPopup != null)
                {
                    TestPopup(MessageText());
                }
            };

            Button reset = AddButton(p, "Reset to default", 130, 298, 130);
            reset.Click += delegate
            {
                if (Confirm("Replace the message with the default message?"))
                {
                    messageBox.Text = Defaults.Message.Replace("\n", "\r\n");
                }
            };
            return p;
        }

        private Panel BuildOptions()
        {
            Panel p = NewPage("Options");

            startupBox = new CheckBox();
            startupBox.Text = "Run at Windows startup";
            startupBox.AutoSize = true;
            startupBox.Location = new Point(0, 44);
            p.Controls.Add(startupBox);
            AddText(p, "TayanTime starts quietly in the tray when you sign in.", 18, 68, 390, 20);

            movieBox = new CheckBox();
            movieBox.Text = "Movie Mode";
            movieBox.AutoSize = true;
            movieBox.Location = new Point(0, 104);
            p.Controls.Add(movieBox);
            AddText(p,
                "Skip a reminder while VLC is fullscreen on the main monitor. " +
                "The reminder is skipped, not shown later.",
                18, 128, 390, 40);
            return p;
        }

        private Panel BuildSummary()
        {
            Panel p = NewPage("Summary");
            AddText(p, "Click Finish to save these settings.", 0, 32, 408, 20);
            summaryBox = new TextBox();
            summaryBox.Multiline = true;
            summaryBox.ReadOnly = true;
            summaryBox.ScrollBars = ScrollBars.Vertical;
            summaryBox.SetBounds(0, 60, 408, 264);
            p.Controls.Add(summaryBox);
            return p;
        }

        // ---- Navigation ----

        private void ShowPage(int index)
        {
            pages[page].Visible = false;
            page = index;
            pages[page].Visible = true;
            backButton.Enabled = page > 0;
            nextButton.Text = page == pages.Length - 1 ? "Finish" : "Next >";
            if (page == pages.Length - 1)
            {
                summaryBox.Text = BuildSummaryText();
            }
        }

        private void OnNext(object sender, EventArgs e)
        {
            if (page < pages.Length - 1)
            {
                ShowPage(page + 1);
                return;
            }

            Settings s = new Settings();
            s.Times = CurrentTimes();
            s.Message = MessageText();
            s.MovieMode = movieBox.Checked;
            try
            {
                s.Save();
                Settings.StartupEnabled = startupBox.Checked;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not save settings:\n" + ex.Message, "TayanTime",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Finished != null)
            {
                Finished(s);
            }
            Hide();
        }

        private string BuildSummaryText()
        {
            List<string> shown = new List<string>();
            foreach (TimeItem item in timeList.Items)
            {
                shown.Add(item.ToString());
            }
            return
                "Reminder times:\r\n" +
                (shown.Count > 0 ? string.Join(", ", shown.ToArray()) : "(none)") + "\r\n\r\n" +
                "Message:\r\n" + MessageText().Replace("\n", "\r\n") + "\r\n\r\n" +
                "Run at Windows startup: " + (startupBox.Checked ? "Yes" : "No") + "\r\n" +
                "Movie Mode: " + (movieBox.Checked ? "On" : "Off");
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
                    timeList.SelectedItem = item;   // already there: just select it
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
                timeList.SelectedItem = select;
            }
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

        private Panel NewPage(string title)
        {
            Panel p = new Panel();
            Label t = new Label();
            t.Text = title;
            t.Font = titleFont;
            t.AutoSize = true;
            t.Location = new Point(0, 0);
            p.Controls.Add(t);
            return p;
        }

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
