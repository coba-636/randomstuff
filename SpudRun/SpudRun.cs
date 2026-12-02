using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Windows.Forms;

class SpudRun : Form {
  enum State { Menu, Play, Pause, Over }
  class Item { public float X, Y, VY, Spin; public int Kind; } // 0 fry,1 fork,2 heart,3 shield,4 slow,5 bomb-fork
  class Part { public float X, Y, VX, VY, Life; public Color C; }
  class Pop { public float X, Y, Life; public string T; public Color C; }

  const int W = 800, H = 600;
  State state = State.Menu; Random r = new Random();
  float px = W / 2, py = H - 90, pvx, pvy, wobble; int lives, score, best, combo, level; float levelTime, spawnT, shield, slow, shake, hurt, time;
  List<Item> items = new List<Item>(); List<Part> parts = new List<Part>(); List<Pop> pops = new List<Pop>();
  HashSet<Keys> keys = new HashSet<Keys>(); int menuSel = 0; string[] menu = { "PLAY", "HOW TO PLAY", "QUIT" }; bool showHelp;
  string saveFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpudRun.best");
  PointF[] stars; DateTime last = DateTime.Now;
  string[] deathLines = { "You have been mashed.", "Fork: 1, Potato: 0", "Rest in fries.", "That fork had a family too.", "Peeled. Absolutely peeled." };
  string deathLine = "";

  SpudRun() {
    Text = "Spud Run"; ClientSize = new Size(W, H); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
    StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; KeyPreview = true;
    try { best = int.Parse(File.ReadAllText(saveFile)); } catch { }
    stars = new PointF[60]; for (int i = 0; i < stars.Length; i++) stars[i] = new PointF(r.Next(W), r.Next(H));
    KeyDown += (s, e) => { keys.Add(e.KeyCode); OnKey(e.KeyCode); };
    KeyUp += (s, e) => keys.Remove(e.KeyCode);
    Deactivate += (s, e) => { keys.Clear(); if (state == State.Play) state = State.Pause; };
    var t = new Timer { Interval = 15 }; t.Tick += (s, e) => { var now = DateTime.Now; float dt = Math.Min(0.05f, (float)(now - last).TotalSeconds); last = now; Step(dt); Invalidate(); }; t.Start();
  }

  void OnKey(Keys k) {
    if (state == State.Menu) {
      if (showHelp) { showHelp = false; return; }
      if (k == Keys.Up || k == Keys.W) menuSel = (menuSel + 2) % 3;
      if (k == Keys.Down || k == Keys.S) menuSel = (menuSel + 1) % 3;
      if (k == Keys.Enter || k == Keys.Space) { if (menuSel == 0) NewGame(); else if (menuSel == 1) showHelp = true; else Close(); }
    } else if (state == State.Play) { if (k == Keys.Escape || k == Keys.P) state = State.Pause; }
    else if (state == State.Pause) { if (k == Keys.Escape || k == Keys.P || k == Keys.Enter) state = State.Play; if (k == Keys.Q) state = State.Menu; }
    else if (state == State.Over && time > 0.8f) { if (k == Keys.Enter || k == Keys.Space) NewGame(); if (k == Keys.Escape) state = State.Menu; }
  }

  void NewGame() { state = State.Play; lives = 3; score = 0; combo = 0; level = 1; levelTime = 0; spawnT = 0; shield = 0; slow = 0; hurt = 0;
    items.Clear(); parts.Clear(); pops.Clear(); px = W / 2; py = H - 90; pvx = pvy = 0; time = 0; }

  void Step(float dt) {
    time += dt;
    for (int i = 0; i < stars.Length; i++) { stars[i].Y += (20 + i % 5 * 15) * dt * (state == State.Play ? 1 + level * 0.2f : 0.5f); if (stars[i].Y > H) stars[i] = new PointF(r.Next(W), 0); }
    UpdateFx(dt);
    if (state != State.Play) return;
    // player movement with smooth accel
    float ax = 0, ay = 0;
    if (keys.Contains(Keys.Left) || keys.Contains(Keys.A)) ax -= 1; if (keys.Contains(Keys.Right) || keys.Contains(Keys.D)) ax += 1;
    if (keys.Contains(Keys.Up) || keys.Contains(Keys.W)) ay -= 1; if (keys.Contains(Keys.Down) || keys.Contains(Keys.S)) ay += 1;
    pvx += ax * 2600 * dt; pvy += ay * 2600 * dt; pvx *= (float)Math.Pow(0.0008, dt); pvy *= (float)Math.Pow(0.0008, dt);
    px = Math.Max(28, Math.Min(W - 28, px + pvx * dt)); py = Math.Max(H * 0.45f, Math.Min(H - 40, py + pvy * dt));
    wobble += (Math.Abs(pvx) + Math.Abs(pvy)) * dt * 0.05f;
    shield = Math.Max(0, shield - dt); slow = Math.Max(0, slow - dt); hurt = Math.Max(0, hurt - dt); shake = Math.Max(0, shake - dt * 30);
    // levels
    levelTime += dt; if (levelTime > 20) { levelTime = 0; level++; Popup(W / 2, H / 2 - 60, "LEVEL " + level + "!", Color.Gold, 2f); }
    // spawning
    spawnT -= dt; if (spawnT <= 0) { spawnT = Math.Max(0.18f, 0.9f - level * 0.07f); Spawn(); if (level > 3 && r.Next(3) == 0) Spawn(); }
    float sp = slow > 0 ? 0.45f : 1f;
    for (int i = items.Count - 1; i >= 0; i--) { var it = items[i]; it.Y += it.VY * sp * dt; it.Spin += dt * 4;
      if (it.Kind == 5) it.X += (float)Math.Sin(it.Y / 40) * 120 * dt;
      float dx = it.X - px, dy = it.Y - py;
      if (dx * dx + dy * dy < 34 * 34) { Collect(it); items.RemoveAt(i); continue; }
      if (it.Y > H + 30) { if (it.Kind == 0) { if (combo >= 5) Popup(it.X, H - 30, "combo lost", Color.Gray, 1f); combo = 0; } items.RemoveAt(i); } }
  }

  void Spawn() {
    int roll = r.Next(100), kind; int forkChance = Math.Min(55, 22 + level * 4);
    if (roll < forkChance) kind = level >= 3 && r.Next(4) == 0 ? 5 : 1; else if (roll < forkChance + 4) kind = 2; else if (roll < forkChance + 8) kind = 3; else if (roll < forkChance + 11) kind = 4; else kind = 0;
    items.Add(new Item { X = r.Next(30, W - 30), Y = -30, VY = 150 + level * 25 + r.Next(80), Kind = kind, Spin = r.Next(10) });
  }

  void Collect(Item it) {
    switch (it.Kind) {
      case 0: combo++; int mult = 1 + combo / 5; score += 10 * mult; Burst(it.X, it.Y, Color.Gold, 10);
        Popup(it.X, it.Y, "+" + 10 * mult + (mult > 1 ? " x" + mult : ""), Color.Yellow, 0.8f); break;
      case 2: lives = Math.Min(5, lives + 1); Burst(it.X, it.Y, Color.HotPink, 16); Popup(it.X, it.Y, "+1 LIFE", Color.HotPink, 1f); break;
      case 3: shield = 6; Burst(it.X, it.Y, Color.Cyan, 16); Popup(it.X, it.Y, "SHIELD!", Color.Cyan, 1f); break;
      case 4: slow = 5; Burst(it.X, it.Y, Color.MediumPurple, 16); Popup(it.X, it.Y, "SLOW-MO!", Color.MediumPurple, 1f); break;
      default:
        if (shield > 0) { Burst(it.X, it.Y, Color.Cyan, 20); Popup(it.X, it.Y, "BLOCKED", Color.Cyan, 0.8f); score += 5; break; }
        if (hurt > 0) break;
        lives--; combo = 0; hurt = 1.2f; shake = 12; Burst(px, py, Color.OrangeRed, 30); Popup(px, py - 30, "OUCH!", Color.OrangeRed, 1f);
        if (lives <= 0) { state = State.Over; time = 0; deathLine = deathLines[r.Next(deathLines.Length)]; Burst(px, py, Color.SaddleBrown, 60);
          if (score > best) { best = score; try { File.WriteAllText(saveFile, best.ToString()); } catch { } } }
        break;
    }
  }

  void Burst(float x, float y, Color c, int n) { for (int i = 0; i < n; i++) { double a = r.NextDouble() * Math.PI * 2, s = 60 + r.Next(220);
    parts.Add(new Part { X = x, Y = y, VX = (float)(Math.Cos(a) * s), VY = (float)(Math.Sin(a) * s), Life = 0.5f + (float)r.NextDouble() * 0.5f, C = c }); } }
  void Popup(float x, float y, string t, Color c, float life) { pops.Add(new Pop { X = x, Y = y, T = t, C = c, Life = life }); }
  void UpdateFx(float dt) {
    for (int i = parts.Count - 1; i >= 0; i--) { var p = parts[i]; p.X += p.VX * dt; p.Y += p.VY * dt; p.VY += 300 * dt; p.Life -= dt; if (p.Life <= 0) parts.RemoveAt(i); }
    for (int i = pops.Count - 1; i >= 0; i--) { pops[i].Y -= 40 * dt; pops[i].Life -= dt; if (pops[i].Life <= 0) pops.RemoveAt(i); }
  }

  // ---------- drawing ----------
  static GraphicsPath Round(RectangleF r, float rad) { var p = new GraphicsPath(); float d = rad * 2;
    p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
  void Panel(Graphics g, RectangleF rc) { using (var p = Round(rc, 18)) { using (var b = new SolidBrush(Color.FromArgb(200, 20, 18, 40))) g.FillPath(b, p);
    using (var pen = new Pen(Color.FromArgb(180, 255, 200, 90), 3)) g.DrawPath(pen, p); } }
  void Txt(Graphics g, string s, float size, Color c, float x, float y, bool center = true, FontStyle st = FontStyle.Bold) {
    using (var f = new Font("Segoe UI", size, st)) { var sz = g.MeasureString(s, f); float tx = center ? x - sz.Width / 2 : x;
      using (var sh = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.DrawString(s, f, sh, tx + 2, y + 2);
      using (var b = new SolidBrush(c)) g.DrawString(s, f, b, tx, y); } }

  void DrawSpud(Graphics g, float x, float y, float scale, bool happy) {
    var st = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(scale, scale);
    float bob = (float)Math.Sin(wobble) * 3;
    using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(b, -24, 24, 48, 10);
    using (var pen = new Pen(Color.FromArgb(90, 60, 30), 4)) { g.DrawLine(pen, -10, 18, -12 + bob, 30); g.DrawLine(pen, 10, 18, 12 - bob, 30); }
    var body = new RectangleF(-26, -30, 52, 56);
    using (var b = new LinearGradientBrush(body, Color.FromArgb(225, 175, 105), Color.FromArgb(160, 110, 55), 60f)) g.FillEllipse(b, body);
    using (var b = new SolidBrush(Color.FromArgb(130, 90, 45))) { g.FillEllipse(b, -14, -18, 5, 4); g.FillEllipse(b, 12, 4, 6, 4); g.FillEllipse(b, -16, 10, 4, 4); }
    g.FillEllipse(Brushes.White, -13, -12, 11, 12); g.FillEllipse(Brushes.White, 3, -12, 11, 12);
    float lx = Math.Max(-1.5f, Math.Min(1.5f, pvx / 150)); g.FillEllipse(Brushes.Black, -10 + lx, -8, 5, 6); g.FillEllipse(Brushes.Black, 6 + lx, -8, 5, 6);
    using (var pen = new Pen(Color.FromArgb(90, 50, 20), 2.5f)) { if (happy) g.DrawArc(pen, -8, 0, 16, 10, 10, 160); else g.DrawArc(pen, -7, 6, 14, 8, 190, 160); }
    g.Restore(st);
  }

  void DrawItem(Graphics g, Item it) {
    var st = g.Save(); g.TranslateTransform(it.X, it.Y);
    switch (it.Kind) {
      case 0: g.RotateTransform((float)Math.Sin(it.Spin) * 20);
        using (var b = new SolidBrush(Color.FromArgb(220, 40, 40))) g.FillRectangle(b, -12, 0, 24, 14);
        using (var b = new SolidBrush(Color.Gold)) { g.FillRectangle(b, -10, -14, 5, 16); g.FillRectangle(b, -3, -18, 5, 20); g.FillRectangle(b, 4, -13, 5, 15); } break;
      case 1: case 5: g.RotateTransform(180 + (float)Math.Sin(it.Spin) * 10);
        var col = it.Kind == 5 ? Color.FromArgb(255, 120, 120) : Color.Silver;
        using (var b = new SolidBrush(col)) { g.FillRectangle(b, -3, -4, 6, 26); g.FillRectangle(b, -10, -10, 20, 7);
          for (int i = 0; i < 4; i++) g.FillRectangle(b, -10 + i * 6, -24, 3, 16); }
        using (var pen = new Pen(Color.FromArgb(120, 0, 0, 0))) g.DrawRectangle(pen, -3, -4, 6, 26); break;
      case 2: g.ScaleTransform(1 + (float)Math.Sin(it.Spin * 2) * 0.1f, 1 + (float)Math.Sin(it.Spin * 2) * 0.1f);
        using (var b = new SolidBrush(Color.HotPink)) { g.FillEllipse(b, -12, -10, 13, 13); g.FillEllipse(b, -1, -10, 13, 13); g.FillPolygon(b, new[] { new PointF(-11, -1), new PointF(11, -1), new PointF(0, 13) }); } break;
      case 3: using (var b = new SolidBrush(Color.FromArgb(120, 0, 255, 255))) g.FillEllipse(b, -15, -15, 30, 30);
        using (var pen = new Pen(Color.Cyan, 3)) g.DrawEllipse(pen, -15, -15, 30, 30); Txt(g, "S", 11, Color.White, 0, -11); break;
      case 4: using (var b = new SolidBrush(Color.MediumPurple)) g.FillEllipse(b, -14, -14, 28, 28);
        using (var pen = new Pen(Color.White, 2)) { g.DrawEllipse(pen, -9, -9, 18, 18); g.DrawLine(pen, 0, 0, 0, -6); g.DrawLine(pen, 0, 0, 4, 2); } break;
    }
    g.Restore(st);
  }

  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
    if (shake > 0) g.TranslateTransform((float)(r.NextDouble() - 0.5) * shake, (float)(r.NextDouble() - 0.5) * shake);
    using (var b = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(30, 20, 70), Color.FromArgb(200, 90, 60), 90f)) g.FillRectangle(b, -20, -20, W + 40, H + 40);
    for (int i = 0; i < stars.Length; i++) using (var b = new SolidBrush(Color.FromArgb(80 + i % 4 * 40, 255, 255, 220))) g.FillEllipse(b, stars[i].X, stars[i].Y, 2 + i % 3, 2 + i % 3);
    using (var b = new SolidBrush(Color.FromArgb(70, 140, 60))) g.FillRectangle(b, -20, H - 25, W + 40, 50);
    if (slow > 0) using (var b = new SolidBrush(Color.FromArgb(40, 150, 100, 255))) g.FillRectangle(b, 0, 0, W, H);

    if (state == State.Menu) DrawMenu(g);
    else {
      foreach (var it in items) DrawItem(g, it);
      if (state != State.Over && !(hurt > 0 && (int)(hurt * 12) % 2 == 0)) {
        DrawSpud(g, px, py, 1f, hurt <= 0);
        if (shield > 0) using (var pen = new Pen(Color.FromArgb(shield < 1.5f && (int)(shield * 8) % 2 == 0 ? 60 : 200, 0, 255, 255), 3)) g.DrawEllipse(pen, px - 38, py - 40, 76, 76);
      }
      foreach (var p in parts) using (var b = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1, p.Life)), p.C))) g.FillEllipse(b, p.X - 3, p.Y - 3, 6, 6);
      foreach (var p in pops) Txt(g, p.T, 14, Color.FromArgb((int)(255 * Math.Min(1, p.Life)), p.C), p.X, p.Y);
      DrawHud(g);
      if (state == State.Pause) { Panel(g, new RectangleF(250, 200, 300, 180)); Txt(g, "PAUSED", 30, Color.Gold, W / 2, 220);
        Txt(g, "Enter / Esc - resume", 12, Color.White, W / 2, 290, true, FontStyle.Regular); Txt(g, "Q - quit to menu", 12, Color.White, W / 2, 318, true, FontStyle.Regular); }
      if (state == State.Over) { using (var b = new SolidBrush(Color.FromArgb(Math.Min(150, (int)(time * 300)), 0, 0, 0))) g.FillRectangle(b, 0, 0, W, H);
        Panel(g, new RectangleF(200, 150, 400, 300)); Txt(g, "GAME OVER", 34, Color.OrangeRed, W / 2, 170);
        Txt(g, deathLine, 13, Color.White, W / 2, 230, true, FontStyle.Italic);
        Txt(g, "Score: " + score, 22, Color.Gold, W / 2, 270); Txt(g, score >= best && score > 0 ? "NEW BEST!" : "Best: " + best, 16, score >= best && score > 0 ? Color.Lime : Color.LightGray, W / 2, 312);
        Txt(g, "Level reached: " + level, 12, Color.White, W / 2, 348, true, FontStyle.Regular);
        if (time > 0.8f) Txt(g, "Enter - play again   |   Esc - menu", 12, Color.FromArgb((int)(180 + 75 * Math.Sin(time * 5)), 255, 255, 255), W / 2, 395, true, FontStyle.Regular); }
    }
  }

  void DrawHud(Graphics g) {
    Panel(g, new RectangleF(10, 10, 230, 60)); Txt(g, "SCORE " + score, 16, Color.White, 22, 14, false); Txt(g, "Best " + best, 10, Color.LightGray, 24, 44, false, FontStyle.Regular);
    Panel(g, new RectangleF(W - 210, 10, 200, 60));
    for (int i = 0; i < 5; i++) using (var b = new SolidBrush(i < lives ? Color.HotPink : Color.FromArgb(60, 255, 255, 255))) {
      float x = W - 195 + i * 36, y = 24; g.FillEllipse(b, x, y, 14, 14); g.FillEllipse(b, x + 11, y, 14, 14); g.FillPolygon(b, new[] { new PointF(x + 1, y + 9), new PointF(x + 24, y + 9), new PointF(x + 12.5f, y + 26) }); }
    Panel(g, new RectangleF(W / 2 - 80, 10, 160, 60)); Txt(g, "LEVEL " + level, 16, Color.Gold, W / 2, 14);
    using (var b = new SolidBrush(Color.FromArgb(80, 255, 255, 255))) g.FillRectangle(b, W / 2 - 60, 50, 120, 8);
    using (var b = new SolidBrush(Color.Gold)) g.FillRectangle(b, W / 2 - 60, 50, 120 * levelTime / 20, 8);
    if (combo >= 5) Txt(g, "COMBO x" + (1 + combo / 5) + "  (" + combo + ")", 14, Color.FromArgb(255, 255, 200 - Math.Min(200, combo * 4), 0), W / 2, 78);
    float y2 = 80; if (shield > 0) { Txt(g, "SHIELD " + shield.ToString("0.0"), 11, Color.Cyan, 20, y2, false); y2 += 20; }
    if (slow > 0) Txt(g, "SLOW-MO " + slow.ToString("0.0"), 11, Color.MediumPurple, 20, y2, false);
  }

  void DrawMenu(Graphics g) {
    float bounce = (float)Math.Sin(time * 3) * 8;
    Txt(g, "SPUD RUN", 54, Color.Gold, W / 2, 50 + bounce);
    Txt(g, "a potato's desperate struggle against cutlery", 13, Color.White, W / 2, 135, true, FontStyle.Italic);
    wobble = time * 4; DrawSpud(g, W / 2, 215, 1.6f, true);
    if (showHelp) {
      Panel(g, new RectangleF(150, 270, 500, 290));
      string[] lines = { "Move: Arrow keys or WASD", "Catch FRIES for points. Chain them for combos!", "Dodge FORKS (red ones wiggle!)", "Heart = extra life   |   S = shield   |   Clock = slow-mo",
        "Missing a fry breaks your combo", "Every 20 seconds things get faster", "P / Esc = pause", "", "Press any key to go back" };
      for (int i = 0; i < lines.Length; i++) Txt(g, lines[i], 12, i == lines.Length - 1 ? Color.Gold : Color.White, W / 2, 285 + i * 29, true, FontStyle.Regular);
      return;
    }
    for (int i = 0; i < menu.Length; i++) { var rc = new RectangleF(W / 2 - 140, 300 + i * 75, 280, 58); bool sel = i == menuSel;
      using (var p = Round(rc, 16)) { using (var b = new LinearGradientBrush(rc, sel ? Color.Gold : Color.FromArgb(70, 60, 110), sel ? Color.DarkOrange : Color.FromArgb(40, 30, 70), 90f)) g.FillPath(b, p);
        using (var pen = new Pen(sel ? Color.White : Color.FromArgb(120, 255, 255, 255), sel ? 3 : 1.5f)) g.DrawPath(pen, p); }
      Txt(g, menu[i], 18, sel ? Color.FromArgb(40, 20, 10) : Color.White, W / 2, rc.Y + 13); }
    Txt(g, "Best score: " + best + "      Up/Down + Enter", 11, Color.FromArgb(220, 255, 255, 255), W / 2, 560, true, FontStyle.Regular);
  }

  protected override void OnMouseMove(MouseEventArgs e) { if (state == State.Menu && !showHelp) for (int i = 0; i < 3; i++) if (e.Y > 300 + i * 75 && e.Y < 358 + i * 75 && Math.Abs(e.X - W / 2) < 140) menuSel = i; }
  protected override void OnMouseClick(MouseEventArgs e) {
    if (state == State.Menu) { if (showHelp) { showHelp = false; return; } for (int i = 0; i < 3; i++) if (e.Y > 300 + i * 75 && e.Y < 358 + i * 75 && Math.Abs(e.X - W / 2) < 140) { menuSel = i; OnKey(Keys.Enter); } }
    else if (state == State.Over) OnKey(Keys.Enter); }

  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new SpudRun()); }
}
