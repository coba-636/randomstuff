using System; using System.Drawing; using System.IO; using System.Collections.Generic; using System.Windows.Forms;
class PotatoFarm : Form {
  class Up { public string Name, Desc; public double Cost, Rate; public int Click, Owned; public Button B; }
  List<Up> ups = new List<Up> {
    new Up{Name="Bigger Fork",       Desc="+1 per click",      Cost=15,      Click=1},
    new Up{Name="Lazy Farmer",       Desc="+1 potato/sec",     Cost=50,      Rate=1},
    new Up{Name="Potato Cat",        Desc="+5/sec (it digs)",  Cost=300,     Rate=5},
    new Up{Name="Golden Shovel",     Desc="+10 per click",     Cost=1000,    Click=10},
    new Up{Name="Spud Factory",      Desc="+40/sec",           Cost=3000,    Rate=40},
    new Up{Name="Potato Wizard",     Desc="+200/sec (magic)",  Cost=20000,   Rate=200},
    new Up{Name="Moon Farm",         Desc="+1500/sec",         Cost=250000,  Rate=1500},
    new Up{Name="Potato Multiverse", Desc="+20000/sec",        Cost=5000000, Rate=20000},
  };
  string[] goals = { "100:First Fries", "1000:Hash Brown Hero", "10000:Spud Lord", "100000:Potato Tycoon", "1000000:Mashed Millionaire", "100000000:Emperor of Tubers" };
  string[] news = { "Local cat steals 4 potatoes. Police baffled.", "Scientists confirm: potatoes are just ground apples.", "Man marries potato. Guests bring sour cream.",
    "Potato prices skyrocket after one potato learns to talk.", "Breaking: your potatoes are judging you.", "Weather: 60% chance of potato rain.", "Wizard denies being a potato. Nobody believes him." };
  double potatoes, total; int perClick = 1, clicks; double rate; HashSet<string> got = new HashSet<string>();
  Label count = new Label(), rateL = new Label(), newsL = new Label(); Button big = new Button(), golden = new Button();
  Random r = new Random(); string save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PotatoFarm.sav");
  PotatoFarm() {
    Text = "Potato Farm"; ClientSize = new Size(640, 480); StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
    BackColor = Color.FromArgb(120, 170, 80);
    count.SetBounds(10, 10, 300, 40); count.Font = new Font("Comic Sans MS", 18, FontStyle.Bold); count.TextAlign = ContentAlignment.MiddleCenter;
    rateL.SetBounds(10, 50, 300, 20); rateL.Font = new Font("Comic Sans MS", 10); rateL.TextAlign = ContentAlignment.MiddleCenter;
    big.SetBounds(55, 90, 210, 210); big.Text = "POTATO\n(click me)"; big.Font = new Font("Comic Sans MS", 20, FontStyle.Bold);
    big.BackColor = Color.FromArgb(190, 140, 70); big.FlatStyle = FlatStyle.Flat;
    big.Click += (s, e) => { potatoes += perClick; total += perClick; clicks++; big.Font = new Font("Comic Sans MS", r.Next(18, 23), FontStyle.Bold); Refresh2(); };
    golden.Size = new Size(90, 40); golden.Text = "GOLDEN\nPOTATO!"; golden.BackColor = Color.Gold; golden.Visible = false;
    golden.Click += (s, e) => { double bonus = Math.Max(50, rate * 30 + perClick * 20); potatoes += bonus; total += bonus; golden.Visible = false;
      newsL.Text = "GOLDEN POTATO! +" + Fmt(bonus) + " potatoes!"; };
    newsL.SetBounds(10, 440, 620, 30); newsL.Font = new Font("Comic Sans MS", 10, FontStyle.Italic); newsL.BackColor = Color.Beige; newsL.TextAlign = ContentAlignment.MiddleCenter;
    var shop = new Label { Text = "SHOP", Font = new Font("Comic Sans MS", 14, FontStyle.Bold) }; shop.SetBounds(330, 5, 300, 30);
    Controls.AddRange(new Control[] { count, rateL, big, newsL, shop });
    for (int i = 0; i < ups.Count; i++) { var u = ups[i]; u.B = new Button(); u.B.SetBounds(330, 38 + i * 50, 300, 46);
      u.B.TextAlign = ContentAlignment.MiddleLeft; u.B.Font = new Font("Comic Sans MS", 9); u.B.BackColor = Color.Wheat;
      u.B.Click += (s, e) => Buy(u); Controls.Add(u.B); }
    var trophies = new Button { Text = "Trophies", BackColor = Color.Gold }; trophies.SetBounds(55, 310, 100, 35);
    trophies.Click += (s, e) => { var t = "Clicks: " + clicks + "\nTotal potatoes ever: " + Fmt(total) + "\n\n";
      foreach (var g in goals) { var p = g.Split(':'); t += (got.Contains(p[1]) ? "[X] " : "[ ] ") + p[1] + " (" + Fmt(double.Parse(p[0])) + ")\n"; }
      MessageBox.Show(t, "Trophies"); };
    var reset = new Button { Text = "Reset", BackColor = Color.IndianRed }; reset.SetBounds(165, 310, 100, 35);
    reset.Click += (s, e) => { if (MessageBox.Show("Burn the whole farm down and start over?", "Really?", MessageBoxButtons.YesNo) == DialogResult.Yes) {
      try { File.Delete(save); } catch {} Application.Restart(); Environment.Exit(0); } };
    Controls.AddRange(new Control[] { golden, trophies, reset });
    Load2();
    var tick = new Timer { Interval = 100 }; tick.Tick += (s, e) => { potatoes += rate / 10; total += rate / 10; Refresh2(); }; tick.Start();
    var ev = new Timer { Interval = 1000 }; int sec = 0;
    ev.Tick += (s, e) => { sec++;
      if (!golden.Visible && r.Next(40) == 0) { golden.Location = new Point(r.Next(10, 230), r.Next(350, 395)); golden.Visible = true; golden.BringToFront(); }
      else if (golden.Visible && r.Next(6) == 0) golden.Visible = false;
      if (sec % 12 == 0) newsL.Text = "NEWS: " + news[r.Next(news.Length)];
      if (sec % 15 == 0) Save(); };
    ev.Start();
    FormClosing += (s, e) => Save();
    newsL.Text = "Welcome to your farm! Click the potato.";
  }
  void Buy(Up u) { if (potatoes < u.Cost) { newsL.Text = "You can't afford that. You are potato-poor."; return; }
    potatoes -= u.Cost; u.Owned++; u.Cost = Math.Ceiling(u.Cost * 1.15); Recalc(); newsL.Text = "Bought a " + u.Name + "!"; Refresh2(); }
  void Recalc() { perClick = 1; rate = 0; foreach (var u in ups) { perClick += u.Click * u.Owned; rate += u.Rate * u.Owned; } }
  void Refresh2() {
    count.Text = Fmt(Math.Floor(potatoes)) + " potatoes"; rateL.Text = Fmt(rate) + " per second  |  " + perClick + " per click";
    foreach (var u in ups) { u.B.Text = u.Name + "  (x" + u.Owned + ")\n" + u.Desc + "  -  Cost: " + Fmt(u.Cost); u.B.Enabled = true;
      u.B.BackColor = potatoes >= u.Cost ? Color.LightGreen : Color.Wheat; }
    foreach (var g in goals) { var p = g.Split(':'); if (total >= double.Parse(p[0]) && got.Add(p[1]))
      MessageBox.Show("Trophy unlocked: " + p[1] + "!", "Achievement!"); }
  }
  static string Fmt(double n) { if (n >= 1e9) return (n / 1e9).ToString("0.##") + "B"; if (n >= 1e6) return (n / 1e6).ToString("0.##") + "M";
    if (n >= 1e4) return (n / 1e3).ToString("0.#") + "K"; return Math.Floor(n).ToString("0"); }
  void Save() { try { var l = new List<string> { potatoes.ToString("R"), total.ToString("R"), clicks.ToString(), string.Join("|", got) };
    foreach (var u in ups) l.Add(u.Owned + ":" + u.Cost.ToString("R")); File.WriteAllLines(save, l.ToArray()); } catch {} }
  void Load2() { try { if (!File.Exists(save)) return; var l = File.ReadAllLines(save);
    potatoes = double.Parse(l[0]); total = double.Parse(l[1]); clicks = int.Parse(l[2]);
    foreach (var g in l[3].Split('|')) if (g != "") got.Add(g);
    for (int i = 0; i < ups.Count && i + 4 < l.Length; i++) { var p = l[i + 4].Split(':'); ups[i].Owned = int.Parse(p[0]); ups[i].Cost = double.Parse(p[1]); }
    Recalc(); } catch {} }
  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new PotatoFarm()); }
}
