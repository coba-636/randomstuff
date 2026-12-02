using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Windows.Forms;

class Orbit : Form {
  enum S { Menu, Play, Over }
  class Haz { public int Ring; public float A, Len, T, Life; }
  class Dot { public float X, Y, VX, VY, L; public Color C; }
  const int W = 900, H = 640; static readonly float[] R = { 95, 165, 235 };
  static readonly Color Bg = Color.FromArgb(14, 14, 16), Line = Color.FromArgb(38, 38, 44), Fg = Color.FromArgb(240, 240, 242),
    Mute = Color.FromArgb(110, 110, 120), Accent = Color.FromArgb(79, 140, 255), Danger = Color.FromArgb(255, 77, 87);
  S st = S.Menu; Random rnd = new Random(); float cx = W / 2f, cy = H / 2f + 10;
  int ring = 1, score, best; float ang, dir = 1, rad = R[1], t, deathT, shake, flash; float pkA; int pkRing; float pkPulse;
  List<Haz> haz = new List<Haz>(); List<Dot> dots = new List<Dot>(); List<PointF> trail = new List<PointF>();
  string save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Orbit.best"); DateTime last = DateTime.Now;

  Orbit() {
    Text = "Orbit"; ClientSize = new Size(W, H); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
    StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; BackColor = Bg;
    try { best = int.Parse(File.ReadAllText(save)); } catch { }
    KeyDown += (s, e) => Key(e.KeyCode);
    MouseDown += (s, e) => Key(e.Button == MouseButtons.Right ? Keys.Up : Keys.Space);
    var tm = new Timer { Interval = 15 }; tm.Tick += (s, e) => { var n = DateTime.Now; Step(Math.Min(.04f, (float)(n - last).TotalSeconds)); last = n; Invalidate(); }; tm.Start();
  }

  void Key(Keys k) {
    if (st == S.Menu) { if (k == Keys.Space || k == Keys.Enter) Start(); if (k == Keys.Escape) Close(); return; }
    if (st == S.Over) { if (deathT > .6f && (k == Keys.Space || k == Keys.Enter)) Start(); if (k == Keys.Escape) st = S.Menu; return; }
    if (k == Keys.Space) dir = -dir;
    if ((k == Keys.Up || k == Keys.W) && ring < 2) ring++;
    if ((k == Keys.Down || k == Keys.S) && ring > 0) ring--;
    if (k == Keys.Escape) st = S.Menu;
  }

  void Start() { st = S.Play; score = 0; ring = 1; rad = R[1]; ang = -1.57f; dir = 1; haz.Clear(); dots.Clear(); trail.Clear(); NewPickup(); }

  void NewPickup() { do { pkRing = rnd.Next(3); pkA = (float)(rnd.NextDouble() * Math.PI * 2); } while (AngDist(pkA, ang) < 1.2f && pkRing == ring); pkPulse = 0; }
  static float AngDist(float a, float b) { float d = (float)Math.Abs(Math.IEEERemainder(a - b, Math.PI * 2)); return d; }

  void Step(float dt) {
    t += dt; flash = Math.Max(0, flash - dt * 3); shake = Math.Max(0, shake - dt * 40); pkPulse += dt;
    for (int i = dots.Count - 1; i >= 0; i--) { var d = dots[i]; d.X += d.VX * dt; d.Y += d.VY * dt; d.VX *= .95f; d.VY *= .95f; d.L -= dt * 1.6f; if (d.L <= 0) dots.RemoveAt(i); }
    if (st == S.Over) { deathT += dt; return; }
    if (st != S.Play) { ang += dt * .5f; rad = R[1]; return; }
    float speed = 230 + score * 7; ang += dir * speed / rad * dt; rad += (R[ring] - rad) * Math.Min(1, dt * 14);
    var p = Pos(rad, ang); trail.Add(p); if (trail.Count > 14) trail.RemoveAt(0);
    // pickup
    var pk = Pos(R[pkRing], pkA); if (Dist(p, pk) < 20) { score++; flash = 1; Burst(pk, Accent, 18); NewPickup(); AddHazard(); if (score % 4 == 0) AddHazard(); }
    // hazards
    for (int i = haz.Count - 1; i >= 0; i--) { var h = haz[i]; h.T += dt; if (h.T > h.Life) { haz.RemoveAt(i); continue; }
      if (h.T > 1f && h.T < h.Life - .3f && Math.Abs(rad - R[h.Ring]) < 14 && AngDist(ang, h.A) < h.Len / 2 + 9 / R[h.Ring]) { Die(p); return; } }
  }

  void AddHazard() {
    for (int tries = 0; tries < 20; tries++) { int rg = rnd.Next(3); float a = (float)(rnd.NextDouble() * Math.PI * 2), len = .35f + (float)rnd.NextDouble() * Math.Min(.6f, score * .03f);
      if (rg == ring && AngDist(a, ang) < 1.4f) continue; if (rg == pkRing && AngDist(a, pkA) < len / 2 + .25f) continue;
      haz.Add(new Haz { Ring = rg, A = a, Len = len, Life = 6 + (float)rnd.NextDouble() * 4 }); return; }
  }

  void Die(PointF p) { st = S.Over; deathT = 0; shake = 14; Burst(p, Fg, 40); Burst(p, Danger, 20);
    if (score > best) { best = score; try { File.WriteAllText(save, best.ToString()); } catch { } } }
  void Burst(PointF p, Color c, int n) { for (int i = 0; i < n; i++) { double a = rnd.NextDouble() * 6.283, s = 80 + rnd.Next(320);
    dots.Add(new Dot { X = p.X, Y = p.Y, VX = (float)(Math.Cos(a) * s), VY = (float)(Math.Sin(a) * s), L = 1, C = c }); } }
  PointF Pos(float r, float a) { return new PointF(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r); }
  static float Dist(PointF a, PointF b) { float x = a.X - b.X, y = a.Y - b.Y; return (float)Math.Sqrt(x * x + y * y); }
  static Color A(Color c, float a) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(a * 255))), c); }

  void Txt(Graphics g, string s, float size, Color c, float x, float y, FontStyle fs = FontStyle.Regular, string fam = "Segoe UI", float spacing = 0) {
    using (var f = new Font(fam, size, fs, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) {
      if (spacing == 0) { var sz = g.MeasureString(s, f, 2000, StringFormat.GenericTypographic); g.DrawString(s, f, b, x - sz.Width / 2, y, StringFormat.GenericTypographic); return; }
      float tw = 0; foreach (var ch in s) tw += g.MeasureString(ch.ToString(), f, 200, StringFormat.GenericTypographic).Width + spacing; tw -= spacing;
      float xx = x - tw / 2; foreach (var ch in s) { g.DrawString(ch.ToString(), f, b, xx, y, StringFormat.GenericTypographic); xx += g.MeasureString(ch.ToString(), f, 200, StringFormat.GenericTypographic).Width + spacing; } } }
  void Arc(Graphics g, Color c, float w, float r, float a, float len, bool cap = true) { using (var pen = new Pen(c, w)) { if (cap) { pen.StartCap = pen.EndCap = LineCap.Round; }
    g.DrawArc(pen, cx - r, cy - r, r * 2, r * 2, (float)((a - len / 2) * 180 / Math.PI), (float)(len * 180 / Math.PI)); } }

  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    g.Clear(Bg); if (shake > 0) g.TranslateTransform((float)(rnd.NextDouble() - .5) * shake, (float)(rnd.NextDouble() - .5) * shake);
    for (int i = 0; i < 3; i++) using (var pen = new Pen(st == S.Play && i == ring ? Color.FromArgb(58, 58, 66) : Line, 2)) g.DrawEllipse(pen, cx - R[i], cy - R[i], R[i] * 2, R[i] * 2);

    if (st == S.Menu) { DrawMenu(g); return; }
    // center score
    Txt(g, score.ToString(), 72, A(Fg, st == S.Over ? .15f : .9f), cx, cy - 46, FontStyle.Bold, "Segoe UI");
    if (flash > 0) using (var pen = new Pen(A(Accent, flash * .6f), 2)) { float fr = 40 + (1 - flash) * 30; g.DrawEllipse(pen, cx - fr, cy - fr, fr * 2, fr * 2); }
    // hazards
    foreach (var h in haz) { float r = R[h.Ring];
      if (h.T < 1f) { bool on = (int)(h.T * 8) % 2 == 0; Arc(g, A(Danger, on ? .45f : .2f), 3, r, h.A, h.Len); }
      else { float a = h.T > h.Life - .3f ? (h.Life - h.T) / .3f : Math.Min(1, (h.T - 1) * 6); Arc(g, A(Danger, a), 10, r, h.A, h.Len); } }
    // pickup
    var pk = Pos(R[pkRing], pkA); float pr = 7 + (float)Math.Sin(pkPulse * 5) * 1.2f;
    using (var b = new SolidBrush(A(Accent, .18f))) g.FillEllipse(b, pk.X - pr * 2.2f, pk.Y - pr * 2.2f, pr * 4.4f, pr * 4.4f);
    using (var b = new SolidBrush(Accent)) g.FillEllipse(b, pk.X - pr, pk.Y - pr, pr * 2, pr * 2);
    // player
    if (st == S.Play) { for (int i = 0; i < trail.Count; i++) { float k = (float)i / trail.Count, s = 3 + k * 5;
        using (var b = new SolidBrush(A(Fg, k * .25f))) g.FillEllipse(b, trail[i].X - s, trail[i].Y - s, s * 2, s * 2); }
      var p = Pos(rad, ang); using (var b = new SolidBrush(Fg)) g.FillEllipse(b, p.X - 9, p.Y - 9, 18, 18); }
    foreach (var d in dots) { float s = 2 + d.L * 2.5f; using (var b = new SolidBrush(A(d.C, d.L))) g.FillEllipse(b, d.X - s, d.Y - s, s * 2, s * 2); }
    // hud
    Txt(g, "BEST  " + best, 13, Mute, 70, 28, FontStyle.Bold, "Segoe UI", 1.5f);
    Txt(g, "ESC  MENU", 13, Mute, W - 70, 28, FontStyle.Bold, "Segoe UI", 1.5f);
    if (st == S.Over) { float a = Math.Min(1, deathT * 3);
      Txt(g, "GAME OVER", 14, A(Danger, a), cx, cy - 62, FontStyle.Bold, "Segoe UI", 4);
      Txt(g, score.ToString(), 72, A(Fg, a), cx, cy - 46, FontStyle.Bold);
      Txt(g, score >= best && score > 0 ? "NEW BEST" : "BEST " + best, 13, A(score >= best && score > 0 ? Accent : Mute, a), cx, cy + 40, FontStyle.Bold, "Segoe UI", 2);
      if (deathT > .6f) Txt(g, "SPACE TO RETRY", 13, A(Fg, .5f + .4f * (float)Math.Sin(t * 4)), cx, H - 50, FontStyle.Bold, "Segoe UI", 3); }
    else if (score == 0) Txt(g, "SPACE  reverse      W / S  switch ring", 14, Mute, cx, H - 50);
  }

  void DrawMenu(Graphics g) {
    var p = Pos(R[1], ang); for (int i = 1; i <= 12; i++) { var q = Pos(R[1], ang - i * .045f); float s = 9 - i * .5f; using (var b = new SolidBrush(A(Fg, .25f - i * .02f))) g.FillEllipse(b, q.X - s, q.Y - s, s * 2, s * 2); }
    using (var b = new SolidBrush(Fg)) g.FillEllipse(b, p.X - 9, p.Y - 9, 18, 18);
    var pk = Pos(R[2], ang * 0.6f + 2); using (var b = new SolidBrush(Accent)) g.FillEllipse(b, pk.X - 7, pk.Y - 7, 14, 14);
    Arc(g, Danger, 10, R[2], -ang * .8f + 1, .5f);
    Txt(g, "ORBIT", 44, Fg, cx, cy - 30, FontStyle.Bold, "Segoe UI", 14);
    Txt(g, "BEST " + best, 12, Mute, cx, cy + 24, FontStyle.Bold, "Segoe UI", 3);
    Txt(g, "PRESS SPACE", 13, A(Fg, .55f + .35f * (float)Math.Sin(t * 3)), cx, H - 60, FontStyle.Bold, "Segoe UI", 4);
    Txt(g, "Collect the blue.  Avoid the red.  Don't stop moving.", 14, Mute, cx, 40);
  }

  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new Orbit()); }
}
