using System; using System.Drawing; using System.Windows.Forms;
class SillyScanner : Form {
  string[] steps = { "Counting pixels...", "Checking for ghosts in RAM...", "Sniffing the hard drive...", "Asking the CPU how it feels...",
    "Untangling the internet cables...", "Looking under the Recycle Bin...", "Bribing the firewall...", "Feeding the hamster that powers your PC...",
    "Scanning for bad vibes...", "Measuring keyboard crumbs..." };
  string[] finds = { "3 potatoes hiding in System32", "1 suspicious sock (left)", "47 unread vibes", "A pigeon named Gary",
    "Your browser history (we didn't look, promise)", "12 crumbs in the keyboard", "A very sleepy CPU", "1 tiny dragon (harmless)",
    "Way too many tabs open", "An emotional support spreadsheet", "Grandma's lost cookie recipe", "A frog. Just a frog." };
  string[] fixes = { "Gave the potatoes a new home.", "Reunited sock with its partner.", "Gary has been politely asked to leave.",
    "Hamster has been fed. PC is 3% faster.", "Dragon is now your PC's mascot.", "Frog has been promoted to Admin." };
  ProgressBar bar = new ProgressBar(); Label step = new Label(); ListBox log = new ListBox(); Button btn = new Button();
  Timer t = new Timer(); Random r = new Random(); int found = 0; bool fixing = false;
  SillyScanner() {
    Text = "SuperMega Silly Scanner 3000"; ClientSize = new Size(520, 380); StartPosition = FormStartPosition.CenterScreen;
    FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; BackColor = Color.FromArgb(20, 20, 40);
    var title = new Label { Text = "SILLY SCANNER 3000", ForeColor = Color.Lime, Font = new Font("Consolas", 20, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
    title.SetBounds(10, 10, 500, 40);
    step.ForeColor = Color.White; step.Font = new Font("Consolas", 10); step.SetBounds(10, 60, 500, 22); step.Text = "Ready to scan for silliness.";
    bar.SetBounds(10, 85, 500, 25);
    log.SetBounds(10, 120, 500, 200); log.BackColor = Color.Black; log.ForeColor = Color.Lime; log.Font = new Font("Consolas", 10);
    btn.SetBounds(160, 330, 200, 40); btn.Text = "START SCAN"; btn.BackColor = Color.Lime; btn.Font = new Font("Consolas", 12, FontStyle.Bold);
    Controls.AddRange(new Control[] { title, step, bar, log, btn });
    btn.Click += (s, e) => { if (fixing) Fix(); else Start(); };
    t.Interval = 120; t.Tick += Tick;
  }
  void Start() { log.Items.Clear(); bar.Value = 0; found = 0; btn.Enabled = false; t.Start(); }
  void Tick(object s, EventArgs e) {
    bar.Value = Math.Min(100, bar.Value + r.Next(0, 3));
    if (r.Next(8) == 0) step.Text = steps[r.Next(steps.Length)];
    if (r.Next(14) == 0) { found++; log.Items.Add("[!] Found: " + finds[r.Next(finds.Length)]); log.TopIndex = log.Items.Count - 1; System.Media.SystemSounds.Beep.Play(); }
    if (bar.Value == 97 && r.Next(3) != 0) { step.Text = "Almost there... (lol no)"; return; }
    if (bar.Value >= 100) { t.Stop(); step.Text = "Scan complete! " + found + " silly things found.";
      fixing = true; btn.Text = "FIX EVERYTHING"; btn.BackColor = Color.Orange; btn.Enabled = true; }
  }
  void Fix() {
    foreach (var f in fixes) log.Items.Add("[OK] " + f); log.TopIndex = log.Items.Count - 1;
    MessageBox.Show("All silliness removed!\n\nJust kidding. Your PC is perfectly fine.\nNothing was actually scanned. Have a great day :)", "Done!");
    fixing = false; btn.Text = "SCAN AGAIN"; btn.BackColor = Color.Lime; step.Text = "Your PC is now 200% sillier-free.";
  }
  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new SillyScanner()); }
}
