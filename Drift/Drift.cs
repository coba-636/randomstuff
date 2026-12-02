using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Windows.Forms;

class Drift : Form {
  enum St { Menu, Play, Pick, Pause, Over }
  class E { public int K; public float X, Y, VX, VY, Hp, Max, R, Spd, T, Hit; }
  class B { public float X, Y, VX, VY, Life; public bool Enemy; public int Pierce; public HashSet<E> Hits; }
  class P { public float X, Y, VX, VY, L, S; public Color C; }
  class Up { public string Name, Desc; public Action Do; }
  const int W = 960, H = 640;
  static readonly Color Bg = Color.FromArgb(14, 14, 16), Line = Color.FromArgb(32, 32, 38), Fg = Color.FromArgb(240, 240, 242), Mute = Color.FromArgb(110, 110, 120),
    Accent = Color.FromArgb(79, 140, 255), Danger = Color.FromArgb(255, 77, 87), Amber = Color.FromArgb(255, 184, 76), Mint = Color.FromArgb(61, 220, 151), Violet = Color.FromArgb(170, 120, 255);
  St st = St.Menu; Random rnd = new Random(); float t, shake, mx = W / 2, my = H / 2; bool fire; HashSet<Keys> keys = new HashSet<Keys>();
  float px, py, pvx, pvy, hp, maxHp, inv, dashT, dashCd, fireCd, dashX, dashY;
  float dmg, rate, speed, bspeed, dashMax; int shots, pierce, wave, kills, best, toSpawn; float spawnT, waveBanner, regen;
  List<E> es = new List<E>(); List<B> bs = new List<B>(); List<P> ps = new List<P>(); List<Up> choices = new List<Up>(); int hover = -1; List<string> taken = new List<string>();
  string save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Drift.best"); DateTime last = DateTime.Now;

  Drift() {
    Text = "Drift"; ClientSize = new Size(W, H); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
    DoubleBuffered = true; BackColor = Bg; KeyPreview = true; Cursor = Cursors.Cross;
    try { best = int.Parse(File.ReadAllText(save)); } catch { }
    KeyDown += (s, e) => { keys.Add(e.KeyCode); Press(e.KeyCode); }; KeyUp += (s, e) => keys.Remove(e.KeyCode);
    MouseMove += (s, e) => { mx = e.X; my = e.Y; if (st == St.Pick) hover = CardAt(e.X, e.Y); };
    MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { fire = true; Click2(e.X, e.Y); } if (e.Button == MouseButtons.Right) Dash(); };
    MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) fire = false; };
    Deactivate += (s, e) => { keys.Clear(); fire = false; if (st == St.Play) st = St.Pause; };
    var tm = new Timer { Interval = 15 }; tm.Tick += (s, e) => { var n = DateTime.Now; Step(Math.Min(.033f, (float)(n - last).TotalSeconds)); last = n; Invalidate(); }; tm.Start();
  }

  void Press(Keys k) {
    if (st == St.Menu) { if (k == Keys.Enter || k == Keys.Space) NewGame(); if (k == Keys.Escape) Close(); return; }
    if (st == St.Over) { if (k == Keys.Enter || k == Keys.Space) NewGame(); if (k == Keys.Escape) st = St.Menu; return; }
    if (st == St.Pause) { if (k == Keys.Escape || k == Keys.Enter) st = St.Play; if (k == Keys.Q) st = St.Menu; return; }
    if (st == St.Pick) { if (k == Keys.D1) Pick(0); if (k == Keys.D2) Pick(1); if (k == Keys.D3) Pick(2); return; }
    if (k == Keys.Space || k == Keys.ShiftKey) Dash(); if (k == Keys.Escape) st = St.Pause;
  }
  void Click2(int x, int y) { if (st == St.Pick) { int c = CardAt(x, y); if (c >= 0) Pick(c); } else if (st == St.Menu || st == St.Over) Press(Keys.Enter); }

  void NewGame() { st = St.Play; px = W / 2; py = H / 2; pvx = pvy = 0; maxHp = hp = 5; inv = 0; dashT = 0; dashCd = 0;
    dmg = 1; rate = 5; speed = 290; bspeed = 720; dashMax = 1.2f; shots = 1; pierce = 0; regen = 0; wave = 0; kills = 0; taken.Clear();
    es.Clear(); bs.Clear(); ps.Clear(); NextWave(); }
  void NextWave() { wave++; toSpawn = 5 + wave * 3; spawnT = 1f; waveBanner = 2f; hp = Math.Min(maxHp, hp + regen); }

  void Dash() { if (st != St.Play || dashCd > 0) return; float dx = 0, dy = 0; Move(out dx, out dy); if (dx == 0 && dy == 0) { dx = mx - px; dy = my - py; }
    float l = (float)Math.Sqrt(dx * dx + dy * dy); if (l < .01f) return; dashX = dx / l; dashY = dy / l; dashT = .16f; dashCd = dashMax; inv = Math.Max(inv, .25f);
    Burst(px, py, Fg, 10, 140); }
  void Move(out float dx, out float dy) { dx = 0; dy = 0; if (keys.Contains(Keys.A) || keys.Contains(Keys.Left)) dx--; if (keys.Contains(Keys.D) || keys.Contains(Keys.Right)) dx++;
    if (keys.Contains(Keys.W) || keys.Contains(Keys.Up)) dy--; if (keys.Contains(Keys.S) || keys.Contains(Keys.Down)) dy++; }

  void Spawn() {
    int k = 0; int roll = rnd.Next(100);
    if (wave >= 2 && roll < 25) k = 1; if (wave >= 3 && roll >= 25 && roll < 45) k = 2; if (wave >= 4 && roll >= 45 && roll < 60) k = 3;
    float x, y; int side = rnd.Next(4); if (side == 0) { x = -20; y = rnd.Next(H); } else if (side == 1) { x = W + 20; y = rnd.Next(H); } else if (side == 2) { x = rnd.Next(W); y = -20; } else { x = rnd.Next(W); y = H + 20; }
    float sc = 1 + (wave - 1) * .12f; var e = new E { K = k, X = x, Y = y, T = (float)rnd.NextDouble() * 2 };
    if (k == 0) { e.R = 13; e.Max = 2 * sc; e.Spd = 120 + wave * 4; }
    if (k == 1) { e.R = 24; e.Max = 9 * sc; e.Spd = 60 + wave * 2; }
    if (k == 2) { e.R = 10; e.Max = 1.5f * sc; e.Spd = 90; }
    if (k == 3) { e.R = 16; e.Max = 4 * sc; e.Spd = 70; }
    e.Hp = e.Max; es.Add(e);
  }

  void Step(float dt) {
    t += dt; shake = Math.Max(0, shake - dt * 40);
    for (int i = ps.Count - 1; i >= 0; i--) { var p = ps[i]; p.X += p.VX * dt; p.Y += p.VY * dt; p.VX *= .92f; p.VY *= .92f; p.L -= dt * 2; if (p.L <= 0) ps.RemoveAt(i); }
    if (st != St.Play) return;
    waveBanner -= dt; inv -= dt; dashCd -= dt; fireCd -= dt;
    // move
    float dx, dy; Move(out dx, out dy); float l = (float)Math.Sqrt(dx * dx + dy * dy); if (l > 0) { dx /= l; dy /= l; }
    if (dashT > 0) { dashT -= dt; pvx = dashX * 1100; pvy = dashY * 1100; if (rnd.Next(2) == 0) ps.Add(new P { X = px, Y = py, L = .5f, S = 7, C = Fg }); }
    else { pvx += (dx * speed - pvx) * Math.Min(1, dt * 14); pvy += (dy * speed - pvy) * Math.Min(1, dt * 14); }
    px = Math.Max(14, Math.Min(W - 14, px + pvx * dt)); py = Math.Max(14, Math.Min(H - 14, py + pvy * dt));
    // shoot
    if ((fire || keys.Contains(Keys.J)) && fireCd <= 0) { fireCd = 1 / rate; float a = (float)Math.Atan2(my - py, mx - px);
      for (int i = 0; i < shots; i++) { float aa = a + (i - (shots - 1) / 2f) * .13f;
        bs.Add(new B { X = px + (float)Math.Cos(aa) * 16, Y = py + (float)Math.Sin(aa) * 16, VX = (float)Math.Cos(aa) * bspeed, VY = (float)Math.Sin(aa) * bspeed, Life = 1.2f, Pierce = pierce, Hits = new HashSet<E>() }); }
      pvx -= (float)Math.Cos(a) * 20; pvy -= (float)Math.Sin(a) * 20; }
    // spawn
    if (toSpawn > 0) { spawnT -= dt; if (spawnT <= 0) { Spawn(); toSpawn--; spawnT = Math.Max(.18f, .8f - wave * .05f); } }
    // enemies
    foreach (var e in es) { e.T += dt; e.Hit -= dt; float ex = px - e.X, ey = py - e.Y, d = (float)Math.Sqrt(ex * ex + ey * ey) + .01f;
      if (e.K == 2) { if (e.T % 2.2f < 1.4f) { e.VX *= .9f; e.VY *= .9f; } else if (e.T % 2.2f < 1.45f) { e.VX = ex / d * 620; e.VY = ey / d * 620; } }
      else if (e.K == 3) { float want = d > 260 ? 1 : d < 200 ? -1 : 0; e.VX = ex / d * e.Spd * want + -ey / d * 40; e.VY = ey / d * e.Spd * want + ex / d * 40;
        if (e.T > 2.4f) { e.T = 0; bs.Add(new B { X = e.X, Y = e.Y, VX = ex / d * 260, VY = ey / d * 260, Life = 3, Enemy = true }); } }
      else { e.VX += (ex / d * e.Spd - e.VX) * Math.Min(1, dt * 4); e.VY += (ey / d * e.Spd - e.VY) * Math.Min(1, dt * 4); }
      e.X += e.VX * dt; e.Y += e.VY * dt;
      if (d < e.R + 11) Hurt(); }
    // separation
    for (int i = 0; i < es.Count; i++) for (int j = i + 1; j < es.Count; j++) { var a = es[i]; var b = es[j]; float ddx = b.X - a.X, ddy = b.Y - a.Y, dd = (float)Math.Sqrt(ddx * ddx + ddy * ddy) + .01f, m = a.R + b.R;
      if (dd < m) { float push = (m - dd) / 2; a.X -= ddx / dd * push; a.Y -= ddy / dd * push; b.X += ddx / dd * push; b.Y += ddy / dd * push; } }
    // bullets
    for (int i = bs.Count - 1; i >= 0; i--) { var b = bs[i]; b.X += b.VX * dt; b.Y += b.VY * dt; b.Life -= dt;
      if (b.Life <= 0 || b.X < -30 || b.X > W + 30 || b.Y < -30 || b.Y > H + 30) { bs.RemoveAt(i); continue; }
      if (b.Enemy) { float ddx = b.X - px, ddy = b.Y - py; if (ddx * ddx + ddy * ddy < 15 * 15) { Hurt(); bs.RemoveAt(i); } continue; }
      foreach (var e in es) { if (b.Hits.Contains(e)) continue; float ddx = b.X - e.X, ddy = b.Y - e.Y;
        if (ddx * ddx + ddy * ddy < (e.R + 4) * (e.R + 4)) { e.Hp -= dmg; e.Hit = .08f; b.Hits.Add(e); e.X += b.VX * .012f; e.Y += b.VY * .012f;
          Burst(b.X, b.Y, Col(e.K), 3, 160); if (b.Pierce-- <= 0) { b.Life = 0; break; } } } }
    for (int i = es.Count - 1; i >= 0; i--) if (es[i].Hp <= 0) { var e = es[i]; Burst(e.X, e.Y, Col(e.K), 14 + (int)e.R, 280); shake = Math.Max(shake, 4); kills++; es.RemoveAt(i); }
    // wave done
    if (toSpawn == 0 && es.Count == 0) { bs.RemoveAll(b => b.Enemy); OfferUpgrades(); }
  }

  void Hurt() { if (inv > 0 || dashT > 0) return; hp--; inv = 1f; shake = 14; Burst(px, py, Danger, 24, 300);
    if (hp <= 0) { st = St.Over; Burst(px, py, Fg, 50, 400); if (wave > best) { best = wave; try { File.WriteAllText(save, best.ToString()); } catch { } } } }
  static Color Col(int k) { return k == 0 ? Danger : k == 1 ? Amber : k == 2 ? Violet : Mint; }
  void Burst(float x, float y, Color c, int n, float sp) { for (int i = 0; i < n; i++) { double a = rnd.NextDouble() * 6.283, s = sp * (.3 + rnd.NextDouble());
    ps.Add(new P { X = x, Y = y, VX = (float)(Math.Cos(a) * s), VY = (float)(Math.Sin(a) * s), L = 1, S = 2 + (float)rnd.NextDouble() * 2, C = c }); } }

  void OfferUpgrades() {
    var all = new List<Up> {
      new Up { Name = "Power", Desc = "+40% damage", Do = () => dmg *= 1.4f },
      new Up { Name = "Rapid", Desc = "+30% fire rate", Do = () => rate *= 1.3f },
      new Up { Name = "Split", Desc = "+1 projectile", Do = () => shots++ },
      new Up { Name = "Pierce", Desc = "Shots pass through +1 enemy", Do = () => pierce++ },
      new Up { Name = "Swift", Desc = "+15% move speed", Do = () => speed *= 1.15f },
      new Up { Name = "Vitality", Desc = "+1 max health, full heal", Do = () => { maxHp++; hp = maxHp; } },
      new Up { Name = "Blink", Desc = "Dash recharges 30% faster", Do = () => dashMax *= .7f },
      new Up { Name = "Velocity", Desc = "+35% shot speed", Do = () => bspeed *= 1.35f },
      new Up { Name = "Mend", Desc = "Heal 1 after every wave", Do = () => regen++ },
    };
    choices.Clear(); while (choices.Count < 3) { var u = all[rnd.Next(all.Count)]; if (!choices.Contains(u)) choices.Add(u); }
    st = St.Pick; hover = -1; fire = false;
  }
  void Pick(int i) { if (i < 0 || i >= choices.Count) return; choices[i].Do(); taken.Add(choices[i].Name); st = St.Play; NextWave(); }
  RectangleF Card(int i) { return new RectangleF(W / 2 - 330 + i * 230, 230, 200, 230); }
  int CardAt(float x, float y) { for (int i = 0; i < 3; i++) if (Card(i).Contains(x, y)) return i; return -1; }

  // ---------- drawing ----------
  static Color A(Color c, float a) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(a * 255))), c); }
  void Txt(Graphics g, string s, float size, Color c, float x, float y, bool center = true, FontStyle fs = FontStyle.Bold, float sp = 0) {
    using (var f = new Font("Segoe UI", size, fs, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) { var sf = StringFormat.GenericTypographic;
      float tw = 0; foreach (var ch in s) tw += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; tw -= sp; if (sp == 0) tw = g.MeasureString(s, f, 2000, sf).Width;
      float xx = center ? x - tw / 2 : x; if (sp == 0) { g.DrawString(s, f, b, xx, y, sf); return; }
      foreach (var ch in s) { g.DrawString(ch.ToString(), f, b, xx, y, sf); xx += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; } } }
  static GraphicsPath Round(RectangleF r, float rad) { var p = new GraphicsPath(); float d = rad * 2;
    p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
  static PointF[] Poly(float x, float y, float r, int n, float rot) { var pts = new PointF[n]; for (int i = 0; i < n; i++) { double a = rot + i * Math.PI * 2 / n; pts[i] = new PointF(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r); } return pts; }

  protected override void OnPaint(PaintEventArgs ev) {
    var g = ev.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; g.Clear(Bg);
    if (shake > 0) g.TranslateTransform((float)(rnd.NextDouble() - .5) * shake, (float)(rnd.NextDouble() - .5) * shake);
    using (var pen = new Pen(Line, 1)) { for (int x = 0; x <= W; x += 48) g.DrawLine(pen, x, 0, x, H); for (int y = 0; y <= H; y += 48) g.DrawLine(pen, 0, y, W, y); }
    if (st == St.Menu) { DrawMenu(g); return; }
    foreach (var p in ps) using (var b = new SolidBrush(A(p.C, p.L))) g.FillEllipse(b, p.X - p.S, p.Y - p.S, p.S * 2, p.S * 2);
    foreach (var e in es) { var c = e.Hit > 0 ? Fg : Col(e.K); float rot = e.T * (e.K == 1 ? .6f : 2);
      if (e.K == 0) { float a = (float)Math.Atan2(py - e.Y, px - e.X); using (var b = new SolidBrush(c)) g.FillPolygon(b, Poly(e.X, e.Y, e.R + 2, 3, a)); }
      if (e.K == 1) using (var pen = new Pen(c, 4)) { pen.LineJoin = LineJoin.Round; g.DrawPolygon(pen, Poly(e.X, e.Y, e.R, 4, rot)); using (var b = new SolidBrush(A(c, .25f + .5f * (1 - e.Hp / e.Max)))) g.FillPolygon(b, Poly(e.X, e.Y, e.R * .5f, 4, rot)); }
      if (e.K == 2) using (var b = new SolidBrush(c)) g.FillPolygon(b, Poly(e.X, e.Y, e.R + 3, 4, 0));
      if (e.K == 3) using (var pen = new Pen(c, 3)) { g.DrawPolygon(pen, Poly(e.X, e.Y, e.R, 6, rot)); using (var b = new SolidBrush(c)) g.FillEllipse(b, e.X - 4, e.Y - 4, 8, 8); } }
    foreach (var b in bs) { var c = b.Enemy ? Mint : Fg; float r = b.Enemy ? 6 : 3.5f;
      using (var pen = new Pen(A(c, .35f), r * 1.6f)) { pen.StartCap = pen.EndCap = LineCap.Round; g.DrawLine(pen, b.X, b.Y, b.X - b.VX * .025f, b.Y - b.VY * .025f); }
      using (var br = new SolidBrush(c)) g.FillEllipse(br, b.X - r, b.Y - r, r * 2, r * 2); }
    if (st != St.Over && !(inv > 0 && (int)(inv * 14) % 2 == 0)) {
      float a = (float)Math.Atan2(my - py, mx - px);
      using (var b = new SolidBrush(Fg)) g.FillEllipse(b, px - 11, py - 11, 22, 22);
      using (var pen = new Pen(Accent, 4)) { pen.StartCap = pen.EndCap = LineCap.Round; g.DrawLine(pen, px + (float)Math.Cos(a) * 15, py + (float)Math.Sin(a) * 15, px + (float)Math.Cos(a) * 22, py + (float)Math.Sin(a) * 22); }
      if (dashCd > 0) using (var pen = new Pen(A(Accent, .6f), 2)) g.DrawArc(pen, px - 18, py - 18, 36, 36, -90, 360 * (1 - dashCd / dashMax)); }
    // crosshair
    using (var pen = new Pen(A(Fg, .7f), 1.5f)) { g.DrawEllipse(pen, mx - 8, my - 8, 16, 16); g.DrawLine(pen, mx - 13, my, mx - 5, my); g.DrawLine(pen, mx + 5, my, mx + 13, my); }
    DrawHud(g);
    if (st == St.Pick) DrawPick(g);
    if (st == St.Pause) Overlay(g, "PAUSED", null, "ENTER  resume      Q  menu");
    if (st == St.Over) Overlay(g, "GAME OVER", "WAVE " + wave + "      " + kills + " KILLS      " + (wave >= best ? "NEW BEST" : "BEST " + best), "CLICK OR ENTER TO RETRY");
  }

  void DrawHud(Graphics g) {
    for (int i = 0; i < (int)maxHp; i++) { var rc = new RectangleF(28 + i * 26, 26, 18, 18); using (var p = Round(rc, 5)) {
      if (i < hp) using (var b = new SolidBrush(Fg)) g.FillPath(b, p); else using (var pen = new Pen(Mute, 2)) g.DrawPath(pen, p); } }
    Txt(g, "WAVE " + wave, 14, Fg, W / 2, 26, true, FontStyle.Bold, 4);
    int left = toSpawn + es.Count; Txt(g, left + " LEFT", 11, Mute, W / 2, 48, true, FontStyle.Bold, 2);
    Txt(g, kills + " KILLS", 13, Mute, W - 28 - 90, 28, false, FontStyle.Bold, 2);
    if (waveBanner > 0 && st == St.Play) { float a = Math.Min(1, waveBanner); Txt(g, "WAVE " + wave, 48, A(Fg, a * .9f), W / 2, H / 2 - 80, true, FontStyle.Bold, 12);
      if (wave == 1) Txt(g, "WASD move      MOUSE aim      HOLD CLICK shoot      SPACE dash", 14, A(Mute, a), W / 2, H / 2 - 10, true, FontStyle.Regular); }
  }

  void DrawPick(Graphics g) {
    using (var b = new SolidBrush(Color.FromArgb(215, 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
    Txt(g, "WAVE " + wave + " CLEAR", 13, Mint, W / 2, 140, true, FontStyle.Bold, 4);
    Txt(g, "Choose an upgrade", 30, Fg, W / 2, 166, true, FontStyle.Bold);
    for (int i = 0; i < 3; i++) { var rc = Card(i); bool h = hover == i; if (h) rc.Y -= 6;
      using (var p = Round(rc, 16)) { using (var b = new SolidBrush(h ? Color.FromArgb(30, 32, 42) : Color.FromArgb(22, 22, 26))) g.FillPath(b, p); using (var pen = new Pen(h ? Accent : Line, 2)) g.DrawPath(pen, p); }
      Txt(g, (i + 1).ToString(), 12, h ? Accent : Mute, rc.X + 24, rc.Y + 22, false, FontStyle.Bold);
      int n = taken.FindAll(s => s == choices[i].Name).Count; if (n > 0) Txt(g, "LV " + (n + 1), 11, Mute, rc.Right - 50, rc.Y + 23, false, FontStyle.Bold, 1);
      DrawIcon(g, choices[i].Name, rc.X + rc.Width / 2, rc.Y + 90, h ? Accent : Fg);
      Txt(g, choices[i].Name.ToUpper(), 18, Fg, rc.X + rc.Width / 2, rc.Y + 140, true, FontStyle.Bold, 3);
      using (var f = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Mute))
        g.DrawString(choices[i].Desc, f, b, new RectangleF(rc.X + 20, rc.Y + 172, rc.Width - 40, 50), new StringFormat { Alignment = StringAlignment.Center }); }
    Txt(g, "CLICK A CARD  OR PRESS 1 / 2 / 3", 12, Mute, W / 2, 500, true, FontStyle.Bold, 2);
  }
  void DrawIcon(Graphics g, string n, float x, float y, Color c) { using (var pen = new Pen(c, 3)) using (var b = new SolidBrush(c)) { pen.StartCap = pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
    switch (n) {
      case "Power": g.FillPolygon(b, new[] { new PointF(x + 4, y - 22), new PointF(x - 12, y + 3), new PointF(x, y + 3), new PointF(x - 4, y + 22), new PointF(x + 12, y - 3), new PointF(x, y - 3) }); break;
      case "Rapid": for (int i = 0; i < 3; i++) g.FillEllipse(b, x - 20 + i * 15, y - 5, 10, 10); break;
      case "Split": for (int i = -1; i <= 1; i++) g.DrawLine(pen, x - 16, y + 10, x + 16, y + 10 - 14 + i * 14 - 6); break;
      case "Pierce": g.DrawLine(pen, x - 22, y, x + 22, y); g.DrawEllipse(pen, x - 8, y - 8, 16, 16); break;
      case "Swift": for (int i = 0; i < 3; i++) g.DrawLines(pen, new[] { new PointF(x - 18 + i * 12, y - 10), new PointF(x - 10 + i * 12, y), new PointF(x - 18 + i * 12, y + 10) }); break;
      case "Vitality": g.FillRectangle(b, x - 5, y - 18, 10, 36); g.FillRectangle(b, x - 18, y - 5, 36, 10); break;
      case "Blink": g.DrawArc(pen, x - 18, y - 18, 36, 36, -90, 270); g.FillEllipse(b, x - 5, y - 5, 10, 10); break;
      case "Velocity": g.DrawLine(pen, x - 20, y, x + 16, y); g.DrawLines(pen, new[] { new PointF(x + 6, y - 10), new PointF(x + 18, y), new PointF(x + 6, y + 10) }); break;
      case "Mend": g.DrawEllipse(pen, x - 18, y - 18, 36, 36); g.DrawLine(pen, x, y - 9, x, y + 9); g.DrawLine(pen, x - 9, y, x + 9, y); break; } } }

  void Overlay(Graphics g, string title, string stats, string hint) {
    using (var b = new SolidBrush(Color.FromArgb(200, 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
    Txt(g, title, 40, Fg, W / 2, H / 2 - 60, true, FontStyle.Bold, 10);
    if (stats != null) Txt(g, stats, 15, Accent, W / 2, H / 2 + 6, true, FontStyle.Bold, 2);
    Txt(g, hint, 12, A(Mute, .7f + .3f * (float)Math.Sin(t * 4)), W / 2, H / 2 + 70, true, FontStyle.Bold, 2);
  }
  void DrawMenu(Graphics g) {
    for (int i = 0; i < 4; i++) { float a = t * .4f + i * 1.57f, r = 150; float x = W / 2 + (float)Math.Cos(a) * r * 1.6f, y = H / 2 - 30 + (float)Math.Sin(a) * r;
      using (var b = new SolidBrush(A(Col(i), .9f))) g.FillPolygon(b, Poly(x, y, 12, i == 0 ? 3 : i == 2 ? 4 : 6, t * 2)); }
    using (var b = new SolidBrush(Fg)) g.FillEllipse(b, W / 2 - 11, H / 2 + 40, 22, 22);
    Txt(g, "DRIFT", 64, Fg, W / 2, H / 2 - 110, true, FontStyle.Bold, 22);
    Txt(g, "Survive the waves. Build your loadout.", 15, Mute, W / 2, H / 2 - 20, true, FontStyle.Regular);
    Txt(g, "BEST  WAVE " + best, 12, Mute, W / 2, H / 2 + 90, true, FontStyle.Bold, 3);
    Txt(g, "CLICK OR PRESS ENTER", 13, A(Fg, .55f + .35f * (float)Math.Sin(t * 3)), W / 2, H - 70, true, FontStyle.Bold, 4);
  }

  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new Drift()); }
}
