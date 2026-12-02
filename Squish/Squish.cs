using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Windows.Forms;

class Squish : Form {
  // ---------- levels ----------  # wall  ^ spike up  v spike down  o gem  P start  E exit
  static string[][] Levels = {
    new[] { "FIRST STEPS",
      "", "", "", "", "", "", "", "", "", "", "", "", "",
      "                    ############",
      "                    ############",
      "               #    ############          o",
      "  P           ##  o ############",
      "             ###                      ###      E",
      "##################################################" },
    new[] { "SPRING",
      "", "", "", "", "", "", "", "", "", "", "", "",
      "                            o",
      "                         #######",
      "                         #######",
      "                         #######",
      "                         #######",
      "  P                      #######",
      "          ^^^      o     #######          E",
      "##############################################" },
    new[] { "MIND THE GAP",
      "", "", "", "", "", "", "", "", "", "", "",
      "                                     ##########",
      "                                     ##########",
      "                     ###             ##########",
      "                                     ##########",
      "              ###           o        ##########     o",
      "                                     ##########",
      "  P    ###                           ##########   ###     E",
      "                                                  ###",
      "##########^^^^^^^^^^^^^^^^^^^^##########################" },
    new[] { "PRESSURE",
      "", "", "", "", "", "", "", "", "", "", "", "",
      "                                         o",
      "          ############              #######",
      "          ############              #######",
      "          ############              #######",
      "          ############    o         #######",
      "  P       vvvvvvvvvvvv              #######",
      "                          ^^^       #######   ^^      E",
      "##########################################################" },
  };

  enum St { Menu, Play, Pause, Clear, Win }
  class P { public float X, Y, VX, VY, L; public Color C; }
  const int W = 960, H = 640, T = 32;
  static readonly Color Bg = Color.FromArgb(14, 14, 16), Wall = Color.FromArgb(30, 30, 36), Edge = Color.FromArgb(58, 58, 68),
    Fg = Color.FromArgb(240, 240, 242), Mute = Color.FromArgb(110, 110, 120), Slime = Color.FromArgb(61, 220, 151),
    Gem = Color.FromArgb(79, 140, 255), Danger = Color.FromArgb(255, 77, 87);
  const float NW = 34, NH = 38, SW = 50, SH = 14;

  St st = St.Menu; int lvl, unlocked = 1, menuSel; char[][] map; int mw; List<Point> gems = new List<Point>(); int gemTotal, gemGot;
  float x, y, vx, vy, w = NW, h = NH; bool ground, squished, face = true; float coyote, buffer, charge, deadT, t, levelT, totalT, squashV, camX;
  int deaths, totalDeaths, totalGems; float sx, sy; Point exit; HashSet<Keys> keys = new HashSet<Keys>(); List<P> parts = new List<P>(); Random rnd = new Random();
  string save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Squish.save"); DateTime last = DateTime.Now;

  Squish() {
    Text = "Squish"; ClientSize = new Size(W, H); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
    StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; BackColor = Bg; KeyPreview = true;
    try { unlocked = Math.Max(1, Math.Min(Levels.Length, int.Parse(File.ReadAllText(save)))); } catch { }
    KeyDown += (s, e) => { if (!keys.Contains(e.KeyCode)) { keys.Add(e.KeyCode); Press(e.KeyCode); } };
    KeyUp += (s, e) => { keys.Remove(e.KeyCode); if (IsJump(e.KeyCode) && vy < -300 && !superJ) vy *= .5f; };
    Deactivate += (s, e) => { keys.Clear(); if (st == St.Play) st = St.Pause; };
    var tm = new Timer { Interval = 15 }; tm.Tick += (s, e) => { var n = DateTime.Now; Step(Math.Min(.033f, (float)(n - last).TotalSeconds)); last = n; Invalidate(); }; tm.Start();
  }
  bool superJ, holdLock;
  static bool IsJump(Keys k) { return k == Keys.Space || k == Keys.W || k == Keys.Up || k == Keys.Z; }
  bool Down() { return keys.Contains(Keys.S) || keys.Contains(Keys.Down) || keys.Contains(Keys.ShiftKey); }

  void Press(Keys k) {
    if (st == St.Menu) {
      if (k == Keys.Left || k == Keys.A) menuSel = Math.Max(0, menuSel - 1);
      if (k == Keys.Right || k == Keys.D) menuSel = Math.Min(unlocked - 1, menuSel + 1);
      if (k == Keys.Enter || k == Keys.Space) { totalT = 0; totalDeaths = 0; totalGems = 0; Load(menuSel); }
      if (k == Keys.Escape) Close(); return; }
    if (st == St.Pause) { if (k == Keys.Escape || k == Keys.Enter) st = St.Play; if (k == Keys.Q) st = St.Menu; if (k == Keys.R) Load(lvl); return; }
    if (st == St.Clear) { if (k == Keys.Enter || k == Keys.Space) { if (lvl + 1 < Levels.Length) Load(lvl + 1); else st = St.Win; } return; }
    if (st == St.Win) { if (k == Keys.Enter || k == Keys.Space || k == Keys.Escape) st = St.Menu; return; }
    if (k == Keys.Escape) st = St.Pause;
    if (k == Keys.R) Kill();
    if (IsJump(k)) buffer = .12f;
  }

  void Load(int i) {
    lvl = i; var L = Levels[i]; int rows = L.Length - 1; mw = 0; for (int r = 1; r < L.Length; r++) mw = Math.Max(mw, L[r].Length);
    map = new char[rows][]; gems.Clear();
    for (int r = 0; r < rows; r++) { map[r] = L[r + 1].PadRight(mw).ToCharArray();
      for (int c = 0; c < mw; c++) { char ch = map[r][c];
        if (ch == 'P') { sx = c * T + T / 2f; sy = (r + 1) * T; map[r][c] = ' '; }
        if (ch == 'E') { exit = new Point(c, r); map[r][c] = ' '; }
        if (ch == 'o') { gems.Add(new Point(c, r)); map[r][c] = ' '; } } }
    gemTotal = gems.Count; gemGot = 0; deaths = 0; levelT = 0; parts.Clear(); Spawn(); st = St.Play; camX = Math.Max(0, Math.Min(mw * T - W, x - W / 2));
  }
  void Spawn() { holdLock = false; w = NW; h = NH; x = sx - w / 2; y = sy - h; vx = vy = 0; squished = false; charge = 0; deadT = 0; squashV = 0; }

  char Tile(int c, int r) { if (c < 0 || c >= mw) return '#'; if (r < 0) return ' '; if (r >= map.Length) return ' '; return map[r][c]; }
  bool Solid(float ax, float ay, float aw, float ah) {
    for (int r = (int)Math.Floor(ay / T); r <= (int)Math.Floor((ay + ah - .01f) / T); r++)
      for (int c = (int)Math.Floor(ax / T); c <= (int)Math.Floor((ax + aw - .01f) / T); c++) if (Tile(c, r) == '#') return true;
    return false; }

  void Step(float dt) {
    t += dt;
    for (int i = parts.Count - 1; i >= 0; i--) { var p = parts[i]; p.X += p.VX * dt; p.Y += p.VY * dt; p.VY += 900 * dt; p.L -= dt * 1.5f; if (p.L <= 0) parts.RemoveAt(i); }
    if (st != St.Play) return;
    levelT += dt;
    if (deadT > 0) { deadT -= dt; if (deadT <= 0) Spawn(); return; }

    // squish / unsquish (keeps feet planted)
    bool want = Down() && !holdLock; if (!Down()) holdLock = false;
    if (want && !squished) { float cxp = x + w / 2, by = y + h; w = SW; h = SH; x = cxp - w / 2; y = by - h; squished = true; squashV = .35f; FixX(); }
    if (!want && squished) { float cxp = x + w / 2, by = y + h; if (!Solid(cxp - NW / 2, by - NH, NW, NH)) { w = NW; h = NH; x = cxp - w / 2; y = by - h; squished = false; squashV = -.3f; } }
    if (squished && ground) charge = Math.Min(1, charge + dt / .6f); else if (!squished) charge = 0;

    // horizontal
    float dir = 0; if (keys.Contains(Keys.Left) || keys.Contains(Keys.A)) dir -= 1; if (keys.Contains(Keys.Right) || keys.Contains(Keys.D)) dir += 1;
    if (dir != 0) face = dir > 0;
    float max = squished ? 170 : 300, acc = ground ? 3200 : 1900;
    if (dir != 0) vx += dir * acc * dt; else vx -= Math.Sign(vx) * Math.Min(Math.Abs(vx), (ground ? 2800 : 900) * dt);
    vx = Math.Max(-max, Math.Min(max, vx));

    // jump
    coyote = ground ? .1f : coyote - dt; buffer -= dt;
    if (buffer > 0 && coyote > 0) {
      if (squished) { float cxp = x + w / 2, by = y + h;
        if (!Solid(cxp - NW / 2, by - NH, NW, NH)) { w = NW; h = NH; x = cxp - w / 2; y = by - h; squished = false;
          vy = -(760 + 520 * charge); superJ = charge > .3f; holdLock = true; if (superJ) Burst(cxp, by, Slime, 16); charge = 0; buffer = 0; coyote = 0; squashV = -.5f; } }
      else { vy = -760; superJ = false; buffer = 0; coyote = 0; squashV = -.35f; } }

    vy = Math.Min(1100, vy + 2200 * dt);
    // move X
    x += vx * dt; FixX();
    // move Y
    bool wasGround = ground; ground = false; y += vy * dt;
    if (Solid(x, y, w, h)) { if (vy > 0) { y = (float)Math.Floor((y + h) / T) * T - h; ground = true; if (!wasGround && vy > 500) squashV = Math.Min(.5f, vy / 2400); }
      else y = (float)Math.Ceiling(y / T) * T; vy = 0; }
    else if (Solid(x, y + 1, w, h)) ground = true;
    squashV *= (float)Math.Pow(.0005, dt);

    // camera
    float tx = Math.Max(0, Math.Min(Math.Max(0, mw * T - W), x + w / 2 - W / 2)); camX += (tx - camX) * Math.Min(1, dt * 8);

    // hazards, gems, exit
    if (y > map.Length * T + 40) { Kill(); return; }
    for (int r = (int)(y / T) - 1; r <= (int)((y + h) / T) + 1; r++) for (int c = (int)(x / T) - 1; c <= (int)((x + w) / T) + 1; c++) {
      char ch = Tile(c, r); RectangleF hb;
      if (ch == '^') hb = new RectangleF(c * T + 6, r * T + 14, T - 12, T - 14); else if (ch == 'v') hb = new RectangleF(c * T + 6, r * T, T - 12, T - 14); else continue;
      if (hb.IntersectsWith(new RectangleF(x + 3, y + 2, w - 6, h - 2))) { Kill(); return; } }
    var me = new RectangleF(x, y, w, h);
    for (int i = gems.Count - 1; i >= 0; i--) if (new RectangleF(gems[i].X * T + 6, gems[i].Y * T + 6, T - 12, T - 12).IntersectsWith(me)) {
      Burst(gems[i].X * T + T / 2, gems[i].Y * T + T / 2, Gem, 14); gems.RemoveAt(i); gemGot++; }
    if (new RectangleF(exit.X * T + 4, exit.Y * T - T, T - 8, T * 2).IntersectsWith(me)) {
      st = St.Clear; totalT += levelT; totalDeaths += deaths; totalGems += gemGot; Burst(x + w / 2, y + h / 2, Fg, 30);
      if (lvl + 2 > unlocked) { unlocked = Math.Min(Levels.Length, lvl + 2); try { File.WriteAllText(save, unlocked.ToString()); } catch { } } }
  }
  void FixX() { if (!Solid(x, y, w, h)) return;
    if (vx > 0 || Solid(x, y, 1, h) == false) { float nx = (float)Math.Floor((x + w) / T) * T - w; if (!Solid(nx, y, w, h)) { x = nx; vx = 0; return; } }
    float px2 = (float)Math.Ceiling(x / T) * T; if (!Solid(px2, y, w, h)) { x = px2; vx = 0; return; }
    for (int i = 1; i < 40; i++) { if (!Solid(x - i, y, w, h)) { x -= i; break; } if (!Solid(x + i, y, w, h)) { x += i; break; } } vx = 0; }
  void Kill() { if (deadT > 0) return; deaths++; deadT = .7f; Burst(x + w / 2, y + h / 2, Slime, 36); }
  void Burst(float bx, float by, Color c, int n) { for (int i = 0; i < n; i++) { double a = rnd.NextDouble() * 6.283, s = 60 + rnd.Next(300);
    parts.Add(new P { X = bx, Y = by, VX = (float)(Math.Cos(a) * s), VY = (float)(Math.Sin(a) * s) - 150, L = 1, C = c }); } }

  // ---------- drawing ----------
  static Color A(Color c, float a) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(a * 255))), c); }
  void Txt(Graphics g, string s, float size, Color c, float x0, float y0, bool center = true, FontStyle fs = FontStyle.Bold, float sp = 0) {
    using (var f = new Font("Segoe UI", size, fs, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) { var sf = StringFormat.GenericTypographic;
      float tw = 0; foreach (var ch in s) tw += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; tw -= sp; if (ch0(s)) tw = g.MeasureString(s, f, 2000, sf).Width;
      float xx = center ? x0 - tw / 2 : x0; if (sp == 0) { g.DrawString(s, f, b, xx, y0, sf); return; }
      foreach (var ch in s) { g.DrawString(ch.ToString(), f, b, xx, y0, sf); xx += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; } } }
  static bool ch0(string s) { return false; }
  static GraphicsPath Round(RectangleF r, float rad) { var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
    p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }

  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; g.Clear(Bg);
    if (st == St.Menu) { DrawMenu(g); return; }
    var s0 = g.Save(); g.TranslateTransform(-(float)Math.Round(camX), 0);
    // dot grid
    using (var b = new SolidBrush(Color.FromArgb(24, 24, 28))) for (int c = (int)(camX / T); c <= (int)((camX + W) / T) + 1; c++) for (int r = 0; r < map.Length; r++) g.FillRectangle(b, c * T - 1, r * T - 1, 2, 2);
    // tiles
    using (var wb = new SolidBrush(Wall)) using (var ep = new Pen(Edge, 2)) using (var sb = new SolidBrush(Danger))
    for (int r = 0; r < map.Length; r++) for (int c = (int)(camX / T) - 1; c <= (int)((camX + W) / T) + 1; c++) { char ch = Tile(c, r); if (c < 0 || c >= mw) continue;
      if (ch == '#') { g.FillRectangle(wb, c * T, r * T, T, T);
        if (Tile(c, r - 1) != '#') g.DrawLine(ep, c * T, r * T + 1, c * T + T, r * T + 1); }
      if (ch == '^') g.FillPolygon(sb, new[] { new PointF(c * T + 4, r * T + T), new PointF(c * T + T / 2f, r * T + 10), new PointF(c * T + T - 4, r * T + T) });
      if (ch == 'v') g.FillPolygon(sb, new[] { new PointF(c * T + 4, r * T), new PointF(c * T + T / 2f, r * T + T - 10), new PointF(c * T + T - 4, r * T) }); }
    // gems
    foreach (var gp in gems) { float gx = gp.X * T + T / 2f, gy = gp.Y * T + T / 2f + (float)Math.Sin(t * 3 + gp.X) * 3;
      using (var b = new SolidBrush(A(Gem, .16f))) g.FillEllipse(b, gx - 16, gy - 16, 32, 32);
      using (var b = new SolidBrush(Gem)) g.FillPolygon(b, new[] { new PointF(gx, gy - 8), new PointF(gx + 7, gy), new PointF(gx, gy + 8), new PointF(gx - 7, gy) }); }
    // exit
    { float ex = exit.X * T + T / 2f, ey = exit.Y * T; float pr = 1 + (float)Math.Sin(t * 3) * .08f;
      using (var pen = new Pen(Fg, 3)) g.DrawEllipse(pen, ex - 14 * pr, ey - 4 - 14 * pr, 28 * pr, 28 * pr);
      using (var pen = new Pen(A(Fg, .25f), 2)) g.DrawEllipse(pen, ex - 22 * pr, ey - 4 - 22 * pr, 44 * pr, 44 * pr);
      using (var b = new SolidBrush(Fg)) g.FillEllipse(b, ex - 4, ey - 8, 8, 8); }
    // slime
    if (deadT <= 0 && st != St.Clear) DrawSlime(g);
    foreach (var p in parts) { float s = 2 + p.L * 3; using (var b = new SolidBrush(A(p.C, p.L))) g.FillEllipse(b, p.X - s, p.Y - s, s * 2, s * 2); }
    g.Restore(s0);
    // HUD
    Txt(g, (lvl + 1).ToString("00") + "  " + Levels[lvl][0], 13, Mute, 28, 24, false, FontStyle.Bold, 2);
    string hud = "◆ " + gemGot + "/" + gemTotal + "     ✕ " + deaths + "     " + Fmt(levelT);
    Txt(g, hud, 13, Mute, W - 28 - Measure(g, hud, 13), 24, false, FontStyle.Bold, 0);
    if (lvl == 0 && levelT < 12) Txt(g, "A / D  move      SPACE  jump      S  squish", 14, A(Mute, Math.Min(1, (12 - levelT) / 2)), W / 2, H - 120, true, FontStyle.Regular);
    if (lvl == 1 && levelT < 12) Txt(g, "Hold S to charge, then SPACE for a super jump", 14, A(Mute, Math.Min(1, (12 - levelT) / 2)), W / 2, H - 120, true, FontStyle.Regular);
    if (st == St.Pause) Overlay(g, "PAUSED", "ENTER  resume      R  restart      Q  menu", null);
    if (st == St.Clear) Overlay(g, "LEVEL CLEAR", "ENTER  continue", Fmt(levelT) + "      ◆ " + gemGot + "/" + gemTotal + "      ✕ " + deaths);
    if (st == St.Win) Overlay(g, "ALL LEVELS CLEAR", "ENTER  menu", Fmt(totalT) + "      ◆ " + totalGems + "      ✕ " + totalDeaths);
  }
  float Measure(Graphics g, string s, float size) { using (var f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel)) return g.MeasureString(s, f, 2000, StringFormat.GenericTypographic).Width; }
  static string Fmt(float s) { return ((int)s / 60) + ":" + ((int)s % 60).ToString("00") + "." + ((int)(s * 10) % 10); }

  void Overlay(Graphics g, string title, string hint, string stats) {
    using (var b = new SolidBrush(Color.FromArgb(200, 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
    Txt(g, title, 34, Fg, W / 2, H / 2 - 50, true, FontStyle.Bold, 8);
    if (stats != null) Txt(g, stats, 16, Slime, W / 2, H / 2 + 10, true, FontStyle.Bold, 1);
    Txt(g, hint, 13, A(Mute, .7f + .3f * (float)Math.Sin(t * 4)), W / 2, H / 2 + 70, true, FontStyle.Bold, 2);
  }

  void DrawSlime(Graphics g) {
    float sq = squashV; float dw = w * (1 + sq * .5f), dh = h * (1 - sq * .5f); if (!ground && !squished) { float st2 = Math.Min(.18f, Math.Abs(vy) / 5000); dw *= 1 - st2; dh *= 1 + st2; }
    float wob = squished ? 0 : (float)Math.Sin(t * 6) * 1.2f; dh += wob;
    float cxp = x + w / 2, by = y + h; var rc = new RectangleF(cxp - dw / 2, by - dh, dw, dh);
    using (var b = new SolidBrush(A(Slime, .12f))) g.FillEllipse(b, cxp - dw * .7f, by - 4, dw * 1.4f, 8);
    using (var p = Round(rc, Math.Min(dw, dh) * .48f)) { using (var b = new SolidBrush(Slime)) g.FillPath(b, p); }
    using (var b = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillEllipse(b, rc.X + dw * .18f, rc.Y + dh * .14f, dw * .22f, Math.Max(3, dh * .16f));
    // eyes
    float ey = rc.Y + dh * (squished ? .35f : .38f), lk = face ? 3 : -3, es = squished ? 3.5f : 4.5f, eh = squished ? 3 : 7;
    if ((int)(t * 10) % 40 == 0) eh = 1.5f;
    using (var b = new SolidBrush(Color.FromArgb(20, 40, 32))) { g.FillEllipse(b, cxp - 9 + lk - es / 2, ey, es, eh); g.FillEllipse(b, cxp + 6 + lk - es / 2, ey, es, eh); }
    if (squished && charge > .05f) using (var pen = new Pen(A(Fg, .8f), 2.5f)) { pen.StartCap = pen.EndCap = LineCap.Round; g.DrawArc(pen, cxp - 16, rc.Y - 30, 32, 32, -90, 360 * charge); }
  }

  void DrawMenu(Graphics g) {
    // demo slime bouncing
    float bt = (float)Math.Abs(Math.Sin(t * 2.2)); float sw = 60 * (1 + (1 - bt) * .35f), sh = 54 * (1 - (1 - bt) * .3f); float by = 250 - bt * 50;
    using (var b = new SolidBrush(A(Slime, .12f))) g.FillEllipse(b, W / 2 - 45, 256, 90, 10);
    using (var p = Round(new RectangleF(W / 2 - sw / 2, by - sh, sw, sh), 24)) using (var b = new SolidBrush(Slime)) g.FillPath(b, p);
    using (var b = new SolidBrush(Color.FromArgb(20, 40, 32))) { g.FillEllipse(b, W / 2 - 13, by - sh * .65f, 6, 10); g.FillEllipse(b, W / 2 + 7, by - sh * .65f, 6, 10); }
    using (var pen = new Pen(Edge, 2)) g.DrawLine(pen, W / 2 - 140, 262, W / 2 + 140, 262);
    Txt(g, "SQUISH", 52, Fg, W / 2, 300, true, FontStyle.Bold, 16);
    Txt(g, "SELECT LEVEL", 12, Mute, W / 2, 400, true, FontStyle.Bold, 4);
    float total = Levels.Length * 64 - 14, x0 = W / 2 - total / 2;
    for (int i = 0; i < Levels.Length; i++) { var rc = new RectangleF(x0 + i * 64, 430, 50, 50); bool lockd = i >= unlocked, sel = i == menuSel;
      using (var p = Round(rc, 12)) { if (sel) using (var b = new SolidBrush(Fg)) g.FillPath(b, p); else using (var pen = new Pen(lockd ? Color.FromArgb(36, 36, 42) : Edge, 2)) g.DrawPath(pen, p); }
      Txt(g, lockd ? "—" : (i + 1).ToString(), 18, sel ? Bg : lockd ? Color.FromArgb(60, 60, 68) : Fg, rc.X + 25, rc.Y + 13, true); }
    Txt(g, Levels[menuSel][0], 13, Slime, W / 2, 500, true, FontStyle.Bold, 3);
    Txt(g, "← →  choose      ENTER  play", 13, A(Mute, .7f + .3f * (float)Math.Sin(t * 3)), W / 2, H - 60, true, FontStyle.Bold, 2);
  }
  protected override void OnMouseClick(MouseEventArgs e) { if (st != St.Menu) return; float total = Levels.Length * 64 - 14, x0 = W / 2 - total / 2;
    for (int i = 0; i < unlocked; i++) if (e.X >= x0 + i * 64 && e.X <= x0 + i * 64 + 50 && e.Y >= 430 && e.Y <= 480) { menuSel = i; Press(Keys.Enter); } }

  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new Squish()); }
}
