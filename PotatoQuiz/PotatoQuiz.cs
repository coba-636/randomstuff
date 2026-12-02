using System; using System.Drawing; using System.Windows.Forms;
class PotatoQuiz : Form {
  string[] questions = { "Are you secretly a potato?", "Do you agree that cats run the government?", "Is a hot dog a sandwich?",
    "Should I get a raise? (I am a computer program)", "Do you smell like cheese right now?", "Will you give me a gold star?" };
  string[] taunts = { "Nope!", "Too slow!", "Nice try", "Can't catch me", "lol", "Not today", "Whoosh!", "Almost!" };
  string[] wins = { "I KNEW IT.", "Correct answer. Obviously.", "Wise choice, friend.", "The council approves.", "Your answer has been saved forever." };
  Label label = new Label(), status = new Label(); Button yes = new Button(), no = new Button();
  int q = 0, dodges = 0; Random rand = new Random();
  PotatoQuiz() {
    Text = "Very Serious Quiz"; ClientSize = new Size(500, 350); StartPosition = FormStartPosition.CenterScreen;
    BackColor = Color.LightYellow; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
    label.Font = new Font("Comic Sans MS", 16, FontStyle.Bold); label.SetBounds(10, 20, 480, 80); label.TextAlign = ContentAlignment.MiddleCenter;
    status.Font = new Font("Comic Sans MS", 10, FontStyle.Italic); status.SetBounds(10, 310, 480, 30); status.TextAlign = ContentAlignment.MiddleCenter;
    yes.Text = "Yes"; yes.BackColor = Color.LightGreen; yes.Font = new Font("Comic Sans MS", 12);
    no.Font = new Font("Comic Sans MS", 12); no.BackColor = Color.LightCoral; no.Size = new Size(100, 45);
    Controls.AddRange(new Control[] { label, yes, no, status });
    MouseMove += (s, e) => { var c = new Point(no.Left + no.Width / 2, no.Top + no.Height / 2);
      if (Math.Abs(e.X - c.X) < 90 && Math.Abs(e.Y - c.Y) < 60) Flee(e.Location); };
    no.MouseEnter += (s, e) => Flee(PointToClient(Cursor.Position));
    no.Click += (s, e) => MessageBox.Show("How did you... fine. I'm telling your mom.", "Cheater detected");
    yes.Click += (s, e) => { MessageBox.Show(wins[rand.Next(wins.Length)], "Result"); q++;
      if (q >= questions.Length) { MessageBox.Show("Quiz complete! Score: 100%.\nThe No button dodged you " + dodges + " times.\nYou are officially a certified potato.", "Congratulations!"); Close(); }
      else Next(); };
    FormClosing += (s, e) => { if (q < questions.Length && e.CloseReason == CloseReason.UserClosing &&
      MessageBox.Show("Leaving already?? Are you SURE?", "Wait!", MessageBoxButtons.YesNo) == DialogResult.No) e.Cancel = true; };
    Next();
  }
  void Next() { label.Text = questions[q]; yes.Size = new Size(100, 45); yes.Location = new Point(110, 170); no.Location = new Point(290, 170); no.Text = "No"; }
  void Flee(Point m) { int x, y;
    do { x = rand.Next(0, ClientSize.Width - no.Width); y = rand.Next(100, ClientSize.Height - no.Height - 40); }
    while (Math.Abs(x - m.X) < 150 && Math.Abs(y - m.Y) < 100);
    no.Location = new Point(x, y); no.Text = taunts[rand.Next(taunts.Length)]; dodges++;
    status.Text = "The No button has dodged you " + dodges + " times.";
    if (yes.Width < 300) { yes.Width += 10; yes.Height += 4; } }
  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new PotatoQuiz()); }
}
