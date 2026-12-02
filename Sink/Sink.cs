using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Windows.Forms;

class Sink : Form {
  enum St { Menu, Play, Over }
  class Obj { public float X, Y, S, Rot; public int K; public bool Gone; public float Fall; public Hole By; }
  class Hole { public string Name; public float X, Y, R, Score, VX, VY, Dead, Wander; public Color C; public bool Me; public Obj Target; public float Retarget; }
  const int W = 1100, H = 700, WORLD = 3400, ROUND = 120;
  static readonly Color Bg = Color.FromArgb(14, 14, 16), Ground = Color.FromArgb(26, 27, 31), Road = Color.FromArgb(19, 20, 23), Fg = Color.FromArgb(240, 240, 242), Mute = Color.FromArgb(120, 120, 130);
  static readonly Color[] Pal = { Color.FromArgb(79, 140, 255), Color.FromArgb(255, 77, 87), Color.FromArgb(61, 220, 151), Color.FromArgb(255, 184, 76), Color.FromArgb(170, 120, 255), Color.FromArgb(255, 120, 190), Color.FromArgb(90, 210, 230), Color.FromArgb(200, 220, 90) };
  static readonly string[] Names = { "nova", "Blip", "mr_round", "orbitz", "Kepler", "zz_top", "pebble", "Grav", "voidling", "Duskk", "tinyboss", "Mochi" };
  // kinds: 0 dot/person 1 bush 2 car 3 tree 4 kiosk 5 house 6 block 7 tower
  static readonly float[] KS = { 5, 9, 14, 13, 22, 38, 58, 85 };
  static readonly Color[] KC = { Color.FromArgb(200, 200, 210), Color.FromArgb(70, 140, 90), Color.FromArgb(79, 140, 255), Color.FromArgb(50, 120, 80), Color.FromArgb(255, 184, 76), Color.FromArgb(150, 150, 165), Color.FromArgb(110, 112, 128), Color.FromArgb(85, 88, 104) };
  St st = St.Menu; Random rnd = new Random(); float t, timeLeft, mx = W / 2, my = H / 2, camX, camY, zoom = 1; HashSet<Keys> keys = new HashSet<Keys>();
  List<Obj> objs = new List<Obj>(); List<Hole> holes = new List<Hole>(); Hole me; string myName = "you"; int best; List<string> feed = new List<string>(); List<float> feedT = new List<float>();
  string save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Sink.best"); DateTime last = DateTime.Now;

  Sink() {
    Text = "Sink"; ClientSize = new Size(W, H); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
    DoubleBuffered = true; BackColor = Bg; KeyPreview = true;
    try { best = int.Parse(File.ReadAllText(save)); } catch { }
    KeyDown += (s, e) => { keys.Add(e.KeyCode); if ((st == St.Menu || st == St.Over) && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)) NewGame(); if (e.KeyCode == Keys.Escape) { if (st == St.Play) st = St.Menu; else if (st == St.Menu) Close(); } };
    KeyUp += (s, e) => keys.Remove(e.KeyCode);
    MouseMove += (s, e) => { mx = e.X; my = e.Y; }; MouseDown += (s, e) => { if (st != St.Play) NewGame(); };
    var tm = new Timer { Interval = 15 }; tm.Tick += (s, e) => { var n = DateTime.Now; Step(Math.Min(.033f, (float)(n - last).TotalSeconds)); last = n; Invalidate(); }; tm.Start();
    BuildCity(); for (int i = 0; i < 8; i++) holes.Add(NewHole(Names[i], Pal[i % Pal.Length], false)); camX = WORLD / 2; camY = WORLD / 2;
  }

  void BuildCity() {
    objs.Clear(); int block = 340, road = 80;
    for (int bx = 0; bx < WORLD / block; bx++) for (int by = 0; by < WORLD / block; by++) {
      float x0 = bx * block + road / 2, y0 = by * block + road / 2, sz = block - road; int type = rnd.Next(10);
      if (type < 3) { // park
        for (int i = 0; i < 14; i++) Add(rnd.Next(2) == 0 ? 1 : 3, x0 + 12 + rnd.Next((int)sz - 24), y0 + 12 + rnd.Next((int)sz - 24));
        for (int i = 0; i < 10; i++) Add(0, x0 + rnd.Next((int)sz), y0 + rnd.Next((int)sz)); }
      else if (type < 7) { // houses
        for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) Add(5, x0 + 60 + i * 140, y0 + 60 + j * 140);
        Add(4, x0 + sz / 2, y0 + sz / 2); for (int i = 0; i < 6; i++) Add(1, x0 + rnd.Next((int)sz), y0 + rnd.Next((int)sz)); }
      else if (type < 9) { Add(6, x0 + 65, y0 + 65); Add(6, x0 + sz - 65, y0 + sz - 65); Add(4, x0 + sz - 50, y0 + 50); Add(4, x0 + 50, y0 + sz - 50); }
      else Add(7, x0 + sz / 2, y0 + sz / 2);
      // street stuff
      for (int i = 0; i < 3; i++) { Add(2, bx * block + rnd.Next(block), by * block + 14 + rnd.Next(10)); }
      for (int i = 0; i < 6; i++) Add(0, bx * block + rnd.Next(block), by * block + rnd.Next(road / 2));
    }
  }
  void Add(int k, float x, float y) { objs.Add(new Obj { K = k, X = x, Y = y, S = KS[k] * (.9f + (float)rnd.NextDouble() * .2f), Rot = k == 2 ? rnd.Next(2) * 90 : 0 }); }

  Hole NewHole(string n, Color c, bool mine) { var h = new Hole { Name = n, C = c, Me = mine, R = 22, X = 200 + rnd.Next(WORLD - 400), Y = 200 + rnd.Next(WORLD - 400), Wander = (float)rnd.NextDouble() * 6 }; return h; }
  void NewGame() { st = St.Play; timeLeft = ROUND; BuildCity(); holes.Clear(); feed.Clear(); feedT.Clear();
    me = NewHole(myName, Fg, true); holes.Add(me); for (int i = 0; i < 9; i++) holes.Add(NewHole(Names[(i + rnd.Next(12)) % 12] + (i >= 6 ? i.ToString() : ""), Pal[i % Pal.Length], false));
    camX = me.X; camY = me.Y; }

  void Step(float dt) {
    t += dt;
    if (st == St.Play) { timeLeft -= dt; if (timeLeft <= 0) { timeLeft = 0; st = St.Over; if ((int)me.Score > best) { best = (int)me.Score; try { File.WriteAllText(save, best.ToString()); } catch { } } } }
    for (int i = feedT.Count - 1; i >= 0; i--) { feedT[i] -= dt; if (feedT[i] <= 0) { feedT.RemoveAt(i); feed.RemoveAt(i); } }
    foreach (var h in holes) {
      if (h.Dead > 0) { h.Dead -= dt; if (h.Dead <= 0) { var n = NewHole(h.Name, h.C, h.Me); h.X = n.X; h.Y = n.Y; h.R = 22 + (float)Math.Sqrt(h.Score) * .15f; } continue; }
      float spd = Math.Max(150, 290 - h.R * .45f), tx = 0, ty = 0;
      if (h.Me && st == St.Play) {
        float dx = 0, dy = 0; if (keys.Contains(Keys.A) || keys.Contains(Keys.Left)) dx--; if (keys.Contains(Keys.D) || keys.Contains(Keys.Right)) dx++; if (keys.Contains(Keys.W) || keys.Contains(Keys.Up)) dy--; if (keys.Contains(Keys.S) || keys.Contains(Keys.Down)) dy++;
        if (dx == 0 && dy == 0) { dx = (mx - W / 2) / zoom; dy = (my - H / 2) / zoom; float l0 = (float)Math.Sqrt(dx * dx + dy * dy); float f = Math.Min(1, l0 / 120); if (l0 > 1) { dx = dx / l0 * f; dy = dy / l0 * f; } }
        else { float l0 = (float)Math.Sqrt(dx * dx + dy * dy); dx /= l0; dy /= l0; }
        tx = dx * spd; ty = dy * spd; }
      else if (!h.Me) Think(h, dt, spd, out tx, out ty);
      h.VX += (tx - h.VX) * Math.Min(1, dt * 6); h.VY += (ty - h.VY) * Math.Min(1, dt * 6);
      h.X = Math.Max(h.R, Math.Min(WORLD - h.R, h.X + h.VX * dt)); h.Y = Math.Max(h.R, Math.Min(WORLD - h.R, h.Y + h.VY * dt));
    }
    // swallow objects
    foreach (var o in objs) { if (o.Gone) continue;
      if (o.Fall > 0) { o.Fall += dt * 3.5f; o.X += (o.By.X - o.X) * Math.Min(1, dt * 10); o.Y += (o.By.Y - o.Y) * Math.Min(1, dt * 10);
        if (o.Fall >= 1) { o.Gone = true; o.By.Score += o.S * o.S * .1f; o.By.R = Grow(o.By); } continue; }
      foreach (var h in holes) { if (h.Dead > 0 || o.S > h.R * .92f) continue; float dx = o.X - h.X, dy = o.Y - h.Y;
        if (dx * dx + dy * dy < (h.R - o.S * .35f) * (h.R - o.S * .35f)) { o.Fall = .01f; o.By = h; break; } } }
    // holes eat holes
    foreach (var a in holes) foreach (var b in holes) { if (a == b || a.Dead > 0 || b.Dead > 0 || a.R < b.R * 1.15f) continue;
      float dx = a.X - b.X, dy = a.Y - b.Y; if (dx * dx + dy * dy < (a.R - b.R * .5f) * (a.R - b.R * .5f)) {
        a.Score += b.Score * .5f + 200; a.R = Grow(a); b.Score *= .5f; b.Dead = 3; b.R = 22;
        feed.Insert(0, a.Name + "  ate  " + b.Name); feedT.Insert(0, 4); if (feed.Count > 4) { feed.RemoveAt(4); feedT.RemoveAt(4); } } }
    // respawn some objects over time (keep city alive)
    if (rnd.Next(4) == 0) { var o = objs[rnd.Next(objs.Count)]; if (o.Gone && o.K <= 2) { bool near = false; foreach (var h in holes) if (Math.Abs(h.X - o.X) < 600 && Math.Abs(h.Y - o.Y) < 400) near = true; if (!near) { o.Gone = false; o.Fall = 0; } } }
    // camera
    var f2 = me ?? holes[0]; if (st == St.Menu) { f2 = holes[0]; } float tz = Math.Max(.32f, Math.Min(1.1f, 34f / (f2.R + 12)));
    zoom += (tz - zoom) * Math.Min(1, dt * 2); camX += (f2.X - camX) * Math.Min(1, dt * 6); camY += (f2.Y - camY) * Math.Min(1, dt * 6);
  }
  static float Grow(Hole h) { return 22 + (float)Math.Sqrt(h.Score) * .9f; }

  void Think(Hole h, float dt, float spd, out float tx, out float ty) {
    h.Retarget -= dt; tx = ty = 0;
    // flee from bigger nearby holes, chase smaller ones
    foreach (var o in holes) { if (o == h || o.Dead > 0) continue; float dx = o.X - h.X, dy = o.Y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy) + 1;
      if (o.R > h.R * 1.15f && d < o.R + 220) { tx = -dx / d * spd; ty = -dy / d * spd; return; }
      if (h.R > o.R * 1.25f && d < 300) { tx = dx / d * spd; ty = dy / d * spd; return; } }
    if (h.Target == null || h.Target.Gone || h.Target.Fall > 0 || h.Retarget <= 0) { h.Retarget = .6f; Obj bestO = null; float bs = 0;
      for (int i = 0; i < 70; i++) { var o = objs[rnd.Next(objs.Count)]; if (o.Gone || o.Fall > 0 || o.S > h.R * .9f) continue; float dx = o.X - h.X, dy = o.Y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy) + 30;
        if (d > 900) continue; float sc = o.S * o.S / d; if (sc > bs) { bs = sc; bestO = o; } } h.Target = bestO; }
    if (h.Target != null) { float dx = h.Target.X - h.X, dy = h.Target.Y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy) + 1; tx = dx / d * spd * .9f; ty = dy / d * spd * .9f; }
    else { h.Wander += dt * .5f; tx = (float)Math.Cos(h.Wander) * spd * .6f; ty = (float)Math.Sin(h.Wander) * spd * .6f; }
  }

  // ---------- drawing ----------
  static Color A(Color c, float a) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(a * 255))), c); }
  void Txt(Graphics g, string s, float size, Color c, float x, float y, int align = 1, FontStyle fs = FontStyle.Bold, float sp = 0) {
    using (var f = new Font("Segoe UI", size, fs, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) { var sf = StringFormat.GenericTypographic;
      float tw = 0; if (sp == 0) tw = g.MeasureString(s, f, 2000, sf).Width; else { foreach (var ch in s) tw += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; tw -= sp; }
      float xx = align == 1 ? x - tw / 2 : align == 2 ? x - tw : x; if (sp == 0) { g.DrawString(s, f, b, xx, y, sf); return; }
      foreach (var ch in s) { g.DrawString(ch.ToString(), f, b, xx, y, sf); xx += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; } } }
  static GraphicsPath Round(RectangleF r, float rad) { var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
    p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }

  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; g.Clear(Bg);
    var s0 = g.Save(); g.TranslateTransform(W / 2, H / 2); g.ScaleTransform(zoom, zoom); g.TranslateTransform(-camX, -camY);
    float vx0 = camX - W / 2 / zoom - 100, vx1 = camX + W / 2 / zoom + 100, vy0 = camY - H / 2 / zoom - 100, vy1 = camY + H / 2 / zoom + 100;
    using (var b = new SolidBrush(Road)) g.FillRectangle(b, 0, 0, WORLD, WORLD);
    using (var b = new SolidBrush(Ground)) for (int bx = 0; bx < WORLD / 340; bx++) for (int by = 0; by < WORLD / 340; by++) { var rc = new RectangleF(bx * 340 + 40, by * 340 + 40, 260, 260);
      if (rc.Right < vx0 || rc.X > vx1 || rc.Bottom < vy0 || rc.Y > vy1) continue; using (var p = Round(rc, 18)) g.FillPath(b, p); }
    using (var pen = new Pen(Color.FromArgb(34, 36, 42), 3) { DashPattern = new float[] { 6, 6 } })
      for (int i = 0; i <= WORLD / 340; i++) { g.DrawLine(pen, i * 340, vy0, i * 340, vy1); g.DrawLine(pen, vx0, i * 340, vx1, i * 340); }
    // holes (under objects)
    foreach (var h in holes) { if (h.Dead > 0) continue;
      using (var b = new SolidBrush(Color.FromArgb(4, 4, 6))) g.FillEllipse(b, h.X - h.R, h.Y - h.R, h.R * 2, h.R * 2);
      using (var pen = new Pen(h.C, Math.Max(3, h.R * .08f))) g.DrawEllipse(pen, h.X - h.R, h.Y - h.R, h.R * 2, h.R * 2);
      using (var b = new SolidBrush(A(h.C, .12f))) g.FillEllipse(b, h.X - h.R * .7f, h.Y - h.R * .7f, h.R * 1.4f, h.R * 1.4f); }
    // objects
    foreach (var o in objs) { if (o.Gone || o.X < vx0 || o.X > vx1 || o.Y < vy0 || o.Y > vy1) continue;
      float s = o.S * (o.Fall > 0 ? 1 - o.Fall * .8f : 1); var c = KC[o.K]; if (o.Fall > 0) c = A(c, 1 - o.Fall * .7f);
      using (var sh = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) using (var b = new SolidBrush(c)) {
        switch (o.K) {
          case 0: g.FillEllipse(b, o.X - s / 2, o.Y - s / 2, s, s); break;
          case 1: case 3: if (zoom > .6f) g.FillEllipse(sh, o.X - s + 3, o.Y - s + 4, s * 2, s * 2); g.FillEllipse(b, o.X - s, o.Y - s, s * 2, s * 2); break;
          case 2: { var rc = o.Rot == 0 ? new RectangleF(o.X - s, o.Y - s * .5f, s * 2, s) : new RectangleF(o.X - s * .5f, o.Y - s, s, s * 2); using (var p = Round(rc, s * .3f)) g.FillPath(b, p); } break;
          default: { var rc = new RectangleF(o.X - s, o.Y - s, s * 2, s * 2); if (zoom > .6f) using (var p = Round(new RectangleF(rc.X + 5, rc.Y + 7, rc.Width, rc.Height), s * .15f)) g.FillPath(sh, p);
            using (var p = Round(rc, s * .15f)) g.FillPath(b, p);
            if (o.K >= 5) using (var b2 = new SolidBrush(Color.FromArgb(30, 255, 255, 255))) using (var p = Round(new RectangleF(rc.X + s * .25f, rc.Y + s * .25f, s * 1.5f, s * 1.5f), s * .1f)) g.FillPath(b2, p); } break; } } }
    // names
    foreach (var h in holes) if (h.Dead <= 0) Txt(g, h.Name, Math.Max(13, 13 / zoom), h.Me ? Fg : A(Fg, .75f), h.X, h.Y - h.R - Math.Max(18, 18 / zoom), 1, FontStyle.Bold);
    g.Restore(s0);
    if (st == St.Menu) { DrawMenu(g); return; }
    DrawHud(g);
    if (st == St.Over) DrawOver(g);
  }

  void DrawHud(Graphics g) {
    int secs = (int)Math.Ceiling(timeLeft); Txt(g, (secs / 60) + ":" + (secs % 60).ToString("00"), 26, timeLeft < 10 ? Pal[1] : Fg, W / 2, 20, 1, FontStyle.Bold, 2);
    Txt(g, ((int)me.Score).ToString("N0") + " pts", 13, Mute, W / 2, 56, 1, FontStyle.Bold, 1);
    // leaderboard
    var sorted = new List<Hole>(holes); sorted.Sort((a, b) => b.Score.CompareTo(a.Score));
    using (var p = Round(new RectangleF(W - 230, 18, 212, 30 + 6 * 24), 14)) using (var b = new SolidBrush(Color.FromArgb(200, 18, 18, 22))) g.FillPath(b, p);
    Txt(g, "LEADERBOARD", 11, Mute, W - 214, 30, 0, FontStyle.Bold, 2);
    int myRank = sorted.IndexOf(me);
    for (int i = 0; i < 6; i++) { var h = i < 5 ? sorted[i] : (myRank >= 5 ? me : sorted[5]); int rank = i < 5 ? i : (myRank >= 5 ? myRank : 5); float y = 52 + i * 24;
      using (var b = new SolidBrush(h.C)) g.FillEllipse(b, W - 214, y + 4, 8, 8);
      Txt(g, (rank + 1) + "  " + h.Name, 13, h.Me ? Fg : A(Fg, .7f), W - 198, y, 0, h.Me ? FontStyle.Bold : FontStyle.Regular);
      Txt(g, ((int)h.Score).ToString("N0"), 13, h.Me ? Fg : Mute, W - 32, y, 2, FontStyle.Bold); }
    // feed
    for (int i = 0; i < feed.Count; i++) Txt(g, feed[i], 13, A(Fg, Math.Min(1, feedT[i]) * .8f), 24, 22 + i * 22, 0, FontStyle.Regular);
    // minimap
    var mm = new RectangleF(W - 150, H - 150, 132, 132); float k = mm.Width / WORLD;
    using (var p = Round(mm, 12)) { using (var b = new SolidBrush(Color.FromArgb(200, 18, 18, 22))) g.FillPath(b, p); using (var pen = new Pen(Color.FromArgb(40, 255, 255, 255))) g.DrawPath(pen, p); }
    foreach (var h in holes) if (h.Dead <= 0) { float r = Math.Max(2.5f, h.R * k * 1.3f); using (var b = new SolidBrush(h.C)) g.FillEllipse(b, mm.X + h.X * k - r, mm.Y + h.Y * k - r, r * 2, r * 2); }
    if (me.Dead > 0) { using (var b = new SolidBrush(Color.FromArgb(150, 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
      Txt(g, "SWALLOWED", 38, Pal[1], W / 2, H / 2 - 40, 1, FontStyle.Bold, 10); Txt(g, "respawning in " + Math.Ceiling(me.Dead), 14, Mute, W / 2, H / 2 + 16, 1, FontStyle.Regular); }
    if (t < 6 && st == St.Play && timeLeft > ROUND - 6) Txt(g, "Move with the mouse or WASD.  Swallow things smaller than you.  Eat smaller holes.", 14, A(Mute, Math.Min(1, (timeLeft - (ROUND - 6)))), W / 2, H - 50, 1, FontStyle.Regular);
  }

  void DrawOver(Graphics g) {
    using (var b = new SolidBrush(Color.FromArgb(215, 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
    var sorted = new List<Hole>(holes); sorted.Sort((a, b) => b.Score.CompareTo(a.Score)); int rank = sorted.IndexOf(me) + 1;
    Txt(g, "TIME'S UP", 13, Mute, W / 2, 130, 1, FontStyle.Bold, 5);
    Txt(g, rank == 1 ? "You won." : "#" + rank + " of " + holes.Count, 48, rank == 1 ? Pal[2] : Fg, W / 2, 158, 1, FontStyle.Bold);
    Txt(g, ((int)me.Score).ToString("N0") + " pts      " + ((int)me.Score >= best ? "NEW BEST" : "BEST " + best.ToString("N0")), 15, Pal[0], W / 2, 230, 1, FontStyle.Bold, 2);
    for (int i = 0; i < Math.Min(5, sorted.Count); i++) { var h = sorted[i]; float y = 290 + i * 34;
      using (var p = Round(new RectangleF(W / 2 - 180, y - 6, 360, 30), 10)) using (var b = new SolidBrush(h.Me ? Color.FromArgb(34, 36, 46) : Color.FromArgb(22, 22, 26))) g.FillPath(b, p);
      using (var b = new SolidBrush(h.C)) g.FillEllipse(b, W / 2 - 164, y + 4, 10, 10);
      Txt(g, (i + 1) + "   " + h.Name, 14, Fg, W / 2 - 144, y, 0, h.Me ? FontStyle.Bold : FontStyle.Regular); Txt(g, ((int)h.Score).ToString("N0"), 14, Mute, W / 2 + 166, y, 2, FontStyle.Bold); }
    Txt(g, "CLICK OR ENTER TO PLAY AGAIN", 12, A(Mute, .7f + .3f * (float)Math.Sin(t * 4)), W / 2, H - 70, 1, FontStyle.Bold, 3);
  }

  void DrawMenu(Graphics g) {
    using (var b = new SolidBrush(Color.FromArgb(170, 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
    float r = 46 + (float)Math.Sin(t * 2) * 4;
    using (var b = new SolidBrush(Color.FromArgb(4, 4, 6))) g.FillEllipse(b, W / 2 - r, 200 - r, r * 2, r * 2);
    using (var pen = new Pen(Fg, 4)) g.DrawEllipse(pen, W / 2 - r, 200 - r, r * 2, r * 2);
    Txt(g, "SINK", 64, Fg, W / 2, 280, 1, FontStyle.Bold, 24);
    Txt(g, "Swallow the city. Outgrow everyone. Two minutes.", 15, Mute, W / 2, 370, 1, FontStyle.Regular);
    Txt(g, "BEST  " + best.ToString("N0"), 12, Mute, W / 2, 410, 1, FontStyle.Bold, 3);
    Txt(g, "CLICK OR PRESS ENTER", 13, A(Fg, .55f + .35f * (float)Math.Sin(t * 3)), W / 2, H - 80, 1, FontStyle.Bold, 4);
  }

  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new Sink()); }
}
