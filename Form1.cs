using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace SimpleICSMaker
{
    public class Form1 : Form
    {
        private TextBox txtTitle;
        private DateTimePicker dpStartDate;
        private TextBox txtStartTime; // HH:mm
        private DateTimePicker dpEndDate;
        private TextBox txtEndTime;   // HH:mm
        private TextBox txtLocation;
        private TextBox txtDescription;

        private TextBox txtFileName;  // event name (without or with .ics)
        private Label lblSavePath;    // shows "Downloads\filename.ics"

        private Button btnCreate;

        public Form1()
        {
            // Window
            Text = "Simple ICS Maker";
            Width = 520;
            Height = 560;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            int leftLabel = 20;
            int leftInput = 200;
            int row = 0;
            int rowH = 36;

            // Title
            var lblTitle = new Label { Text = "Title", Left = leftLabel, Top = 20 + row * rowH, Width = 160 };
            txtTitle = new TextBox { Left = leftInput, Top = 16 + row * rowH, Width = 280 };
            row++;

            // Start Date + Time
            var lblStart = new Label { Text = "Start (date + time)", Left = leftLabel, Top = 20 + row * rowH, Width = 160 };
            dpStartDate = new DateTimePicker
            {
                Left = leftInput,
                Top = 16 + row * rowH,
                Width = 160,
                Format = DateTimePickerFormat.Short
            };
            txtStartTime = new TextBox
            {
                Left = leftInput + 170,
                Top = 16 + row * rowH,
                Width = 110,
                Text = DateTime.Now.ToString("HH:mm")
            };
            row++;

            // End Date + Time
            var lblEnd = new Label { Text = "End (date + time)", Left = leftLabel, Top = 20 + row * rowH, Width = 160 };
            dpEndDate = new DateTimePicker
            {
                Left = leftInput,
                Top = 16 + row * rowH,
                Width = 160,
                Format = DateTimePickerFormat.Short
            };
            txtEndTime = new TextBox
            {
                Left = leftInput + 170,
                Top = 16 + row * rowH,
                Width = 110,
                Text = DateTime.Now.AddHours(1).ToString("HH:mm")
            };
            row++;

            // Location
            var lblLocation = new Label { Text = "Location", Left = leftLabel, Top = 20 + row * rowH, Width = 160 };
            txtLocation = new TextBox { Left = leftInput, Top = 16 + row * rowH, Width = 280 };
            row++;

            // Description (multi-line)
            var lblDescription = new Label { Text = "Description", Left = leftLabel, Top = 20 + row * rowH, Width = 160 };
            txtDescription = new TextBox
            {
                Left = leftInput,
                Top = 16 + row * rowH,
                Width = 280,
                Height = 100,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };
            row += 3;

            // File name
            var lblFileName = new Label { Text = "File name (.ics)", Left = leftLabel, Top = 20 + row * rowH, Width = 160 };
            txtFileName = new TextBox { Left = leftInput, Top = 16 + row * rowH, Width = 280, Text = "event.ics" };
            row++;

            // Save path preview
            lblSavePath = new Label { Left = leftInput, Top = 20 + row * rowH, Width = 420, Height = 40, Text = "" };
            row++;

            // Create button
            btnCreate = new Button { Left = leftInput, Top = 30 + row * rowH, Width = 120, Text = "Create ICS" };
            btnCreate.Click += BtnCreate_Click;

            // Add controls
            Controls.Add(lblTitle);
            Controls.Add(txtTitle);

            Controls.Add(lblStart);
            Controls.Add(dpStartDate);
            Controls.Add(txtStartTime);

            Controls.Add(lblEnd);
            Controls.Add(dpEndDate);
            Controls.Add(txtEndTime);

            Controls.Add(lblLocation);
            Controls.Add(txtLocation);

            Controls.Add(lblDescription);
            Controls.Add(txtDescription);

            Controls.Add(lblFileName);
            Controls.Add(txtFileName);
            Controls.Add(lblSavePath);
            Controls.Add(btnCreate);

            // Prefill dates to today
            dpStartDate.Value = DateTime.Today;
            dpEndDate.Value = DateTime.Today;

            // Update preview on filename change
            txtFileName.TextChanged += (s, e) => UpdateSavePathPreview();
            UpdateSavePathPreview();
        }

        private void UpdateSavePathPreview()
        {
            string downloads = GetDownloadsFolder();
            string file = NormalizeFileName(txtFileName.Text);
            lblSavePath.Text = Path.Combine(downloads, file);
        }

        private void BtnCreate_Click(object sender, EventArgs e)
        {
            // Validate title
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                MessageBox.Show("Please enter a title.", "Missing title", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Validate filename
            string fileName = NormalizeFileName(txtFileName.Text);
            if (!IsValidFileName(fileName))
            {
                MessageBox.Show("Invalid file name. Avoid characters like \\/:*?\"<>|",
                                "Invalid file name", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Parse times as HH:mm
            if (!TryParseHourMinute(txtStartTime.Text, out var startHm))
            {
                MessageBox.Show("Start time must be HH:mm (e.g., 09:30).", "Invalid time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!TryParseHourMinute(txtEndTime.Text, out var endHm))
            {
                MessageBox.Show("End time must be HH:mm (e.g., 10:30).", "Invalid time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Combine date + time (local)
            var startLocal = new DateTime( 
                dpStartDate.Value.Year, dpStartDate.Value.Month, dpStartDate.Value.Day,
                startHm.Hours, startHm.Minutes, 0, DateTimeKind.Local);

            var endLocal = new DateTime(
                dpEndDate.Value.Year, dpEndDate.Value.Month, dpEndDate.Value.Day,
                endHm.Hours, endHm.Minutes, 0, DateTimeKind.Local);

            if (endLocal <= startLocal)
            {
                MessageBox.Show("End must be after Start.", "Invalid date/time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // ICS values (floating local time: no 'Z', no TZID)
            string dtStart = startLocal.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);
            string dtEnd = endLocal.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);
            string dtStampUtc = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

            string ics =
                "BEGIN:VCALENDAR\r\n" +
                "VERSION:2.0\r\n" +
                "PRODID:-//SimpleICSMaker by Eurotypo//EN\r\n" +
                "BEGIN:VEVENT\r\n" +
                $"UID:{Guid.NewGuid()}@simple-ics-maker\r\n" +
                $"DTSTAMP:{dtStampUtc}\r\n" +
                $"SUMMARY:{Escape(txtTitle.Text)}\r\n" +
                $"DTSTART:{dtStart}\r\n" +
                $"DTEND:{dtEnd}\r\n" +
                (string.IsNullOrWhiteSpace(txtLocation.Text) ? "" : $"LOCATION:{Escape(txtLocation.Text)}\r\n") +
                (string.IsNullOrWhiteSpace(txtDescription.Text) ? "" : $"DESCRIPTION:{Escape(txtDescription.Text)}\r\n") +
                "END:VEVENT\r\n" +
                "END:VCALENDAR\r\n";

            try
            {
                string downloads = GetDownloadsFolder();
                Directory.CreateDirectory(downloads); // ensure exists
                string path = Path.Combine(downloads, fileName);
                File.WriteAllText(path, ics);
                MessageBox.Show($"ICS file created:\r\n{path}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error writing file: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Helpers ---

        // Parse "HH:mm" strictly
        private static bool TryParseHourMinute(string input, out (int Hours, int Minutes) hm)
        {
            hm = (0, 0);
            if (DateTime.TryParseExact(input.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                hm = (dt.Hour, dt.Minute);
                return true;
            }
            return false;
        }

        // Escape ICS text values (RFC5545 minimal)
        private static string Escape(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return input
                .Replace(@"\", @"\\")
                .Replace(";", @"\;")
                .Replace(",", @"\,")
                .Replace("\r\n", @"\n")
                .Replace("\n", @"\n");
        }

        // Always save into the user's Downloads folder.
        // obust method that works even if Environment.SpecialFolder.Downloads is not available.
        private static string GetDownloadsFolder()
        {
            // Prefer SpecialFolder.Downloads if available (in newer .NET versions).
            try
            {
                var downloads = Environment.GetFolderPath((Environment.SpecialFolder)0x0000011A); // Downloads enum value
                if (!string.IsNullOrWhiteSpace(downloads)) return downloads;
            }
            catch { /* fall back */ }

            // Fallback: %USERPROFILE%\Downloads
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, "Downloads");
        }

        // Normalize and validate the filename; ensure .ics extension
        private static string NormalizeFileName(string input)
        {
            string name = string.IsNullOrWhiteSpace(input) ? "event.ics" : input.Trim();

            // Remove directory parts if pasted
            name = Path.GetFileName(name);

            // Replace invalid chars
            var invalid = Path.GetInvalidFileNameChars();
            if (name.Any(c => invalid.Contains(c)))
            {
                foreach (var c in invalid)
                    name = name.Replace(c, '_');
            }

            // Ensure .ics extension
            if (!name.EndsWith(".ics", StringComparison.OrdinalIgnoreCase))
                name += ".ics";

            return name;
        }

        private static bool IsValidFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
            if (!name.EndsWith(".ics", StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }
    }
}