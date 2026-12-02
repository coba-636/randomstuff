using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.IO; using System.Runtime.InteropServices; using System.Windows.Forms;

class Claim : Form {
  enum St { Menu, Play, Over }
  class Pl { public int Id, Kills; public float X, Y, A, TA; public string Name; public Color C; public bool Me, Alive = true; public List<PointF> Trail = new List<PointF>();
    public int Mode; public float ModeT, Leg1, Leg2, Turn, Respawn, HX, HY, HomeT, HomeA; }
  const int W = 1100, H = 700, WORLD = 2000, CELL = 2, G = WORLD / CELL; const float TILT = .6f, DEPTH = 14, SPEED = 150, HEAD = 9;
  static readonly Color Bg = Color.FromArgb(14, 14, 16), Floor = Color.FromArgb(28, 29, 34), FloorLine = Color.FromArgb(35, 36, 42), Fg = Color.FromArgb(240, 240, 242), Mute = Color.FromArgb(120, 120, 130);
  static readonly Color[] Pal = { Color.FromArgb(79, 140, 255), Color.FromArgb(255, 77, 87), Color.FromArgb(61, 220, 151), Color.FromArgb(255, 184, 76), Color.FromArgb(170, 120, 255), Color.FromArgb(255, 120, 190), Color.FromArgb(90, 210, 230), Color.FromArgb(200, 220, 90) };
  static readonly string[] Names = { "nova", "Blip", "orbitz", "Kepler", "pebble", "Grav", "Duskk", "tinyboss", "Mochi", "zz_top", "Lumen", "papercut" };
  St st = St.Menu; Random rnd = new Random(); int[] own = new int[G * G], trail = new int[G * G]; float[] stamp = new float[G * G];
  List<Pl> pls = new List<Pl>(); Pl me; float t, camX, camY, deadT, scale = 1.45f, mx = W / 2, my = H / 2; HashSet<Keys> keys = new HashSet<Keys>(); bool mouseMode = true;
  Bitmap topBmp = new Bitmap(G, G, PixelFormat.Format32bppPArgb), sideBmp = new Bitmap(G, G, PixelFormat.Format32bppPArgb); bool dirty = true; int[] counts = new int[256];
  float bestPct, lastPct, overPct; int overKills, nextId = 1; List<string> feed = new List<string>(); List<float> feedT = new List<float>();
  string save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Claim.best"); DateTime last = DateTime.Now;

  Claim() {
    Text = "Claim"; ClientSize = new Size(W, H); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
    DoubleBuffered = true; BackColor = Bg; KeyPreview = true;
    try { bestPct = float.Parse(File.ReadAllText(save), System.Globalization.CultureInfo.InvariantCulture); } catch { }
    KeyDown += (s, e) => { keys.Add(e.KeyCode); Key(e.KeyCode); }; KeyUp += (s, e) => keys.Remove(e.KeyCode);
    MouseMove += (s, e) => { if (Math.Abs(e.X - mx) + Math.Abs(e.Y - my) > 2) mouseMode = true; mx = e.X; my = e.Y; };
    MouseDown += (s, e) => { if (st != St.Play) NewGame(); };
    var tm = new Timer { Interval = 15 }; tm.Tick += (s, e) => { var n = DateTime.Now; Step(Math.Min(.033f, (float)(n - last).TotalSeconds)); last = n; Invalidate(); }; tm.Start();
    Reset(false);
  }
  void Key(Keys k) {
    if (k == Keys.A || k == Keys.D || k == Keys.Left || k == Keys.Right) mouseMode = false;
    if (st != St.Play) { if (k == Keys.Enter || k == Keys.Space) NewGame(); else if (k == Keys.Escape) { if (st == St.Menu) Close(); else st = St.Menu; } return; }
    if (k == Keys.Escape) st = St.Menu;
  }
  void Reset(bool withMe) { Array.Clear(own, 0, own.Length); Array.Clear(trail, 0, trail.Length); pls.Clear(); feed.Clear(); feedT.Clear(); me = null; dirty = true;
    if (withMe) me = Spawn("you", Pal[0], true, null); for (int i = 0; i < 9; i++) Spawn(FreeName(), Pal[1 + i % (Pal.Length - 1)], false, null);
    var f = me ?? pls[0]; camX = f.X; camY = f.Y; }
  void NewGame() { st = St.Play; Reset(true); deadT = 0; }
  string FreeName() { for (int i = 0; i < 50; i++) { var n = Names[rnd.Next(Names.Length)]; if (!pls.Exists(p => p.Name == n)) return n; } return "bot" + rnd.Next(99); }
  Pl ById(int id) { foreach (var p in pls) if (p.Id == id) return p; return null; }

  Pl Spawn(string name, Color c, bool mine, Pl reuse) {
    float x = 0, y = 0; for (int tries = 0; tries < 300; tries++) { x = 150 + rnd.Next(WORLD - 300); y = 150 + rnd.Next(WORLD - 300); bool ok = true;
      for (int i = -80 / CELL; i <= 80 / CELL && ok; i += 2) for (int j = -80 / CELL; j <= 80 / CELL; j += 2) { int ci = Ci(x / CELL + i, y / CELL + j); if (ci < 0 || own[ci] != 0 || trail[ci] != 0) { ok = false; break; } } if (ok) break; }
    var p = reuse ?? new Pl(); p.Id = nextId++; if (nextId > 250) nextId = 1; p.Name = name; p.C = c; p.Me = mine; p.X = x; p.Y = y; p.A = p.TA = (float)(rnd.NextDouble() * Math.PI * 2);
    p.Alive = true; p.Trail.Clear(); p.Kills = 0; p.Mode = 0; p.HX = x; p.HY = y; p.ModeT = 0;
    int R0 = 56 / CELL; for (int i = -R0; i <= R0; i++) for (int j = -R0; j <= R0; j++) if (i * i + j * j <= R0 * R0) { int ci = Ci(x / CELL + i, y / CELL + j); if (ci >= 0) own[ci] = p.Id; }
    dirty = true; if (reuse == null) pls.Add(p); return p; }
  static int Ci(float cx, float cy) { int x = (int)cx, y = (int)cy; if (x < 0 || y < 0 || x >= G || y >= G) return -1; return y * G + x; }

  void Step(float dt) {
    t += dt; for (int i = feedT.Count - 1; i >= 0; i--) { feedT[i] -= dt; if (feedT[i] <= 0) { feedT.RemoveAt(i); feed.RemoveAt(i); } }
    if (st == St.Over) deadT += dt;
    foreach (var p in pls.ToArray()) {
      if (!p.Alive) { if (!p.Me) { p.Respawn -= dt; if (p.Respawn <= 0) Spawn(FreeName(), p.C, false, p); } continue; }
      if (p.Me && st != St.Play) continue;
      // steering
      if (p.Me) { if (mouseMode) { float sx = SX(p.X), sy = SY(p.Y); if (Math.Abs(mx - sx) + Math.Abs(my - sy) > 12) p.TA = (float)Math.Atan2((my - sy) / TILT, mx - sx); }
        else { if (keys.Contains(Keys.A) || keys.Contains(Keys.Left)) p.TA = p.A - 1; else if (keys.Contains(Keys.D) || keys.Contains(Keys.Right)) p.TA = p.A + 1; else p.TA = p.A; } }
      else Think(p, dt);
      float diff = (float)Math.IEEERemainder(p.TA - p.A, Math.PI * 2), maxTurn = 4.2f * dt; p.A += Math.Max(-maxTurn, Math.Min(maxTurn, diff));
      // move in small substeps
      float dist = SPEED * dt; int sub = Math.Max(1, (int)(dist / 2));
      for (int s = 0; s < sub && p.Alive; s++) { p.X += (float)Math.Cos(p.A) * dist / sub; p.Y += (float)Math.Sin(p.A) * dist / sub; Move(p); }
    }
    var f = me != null && me.Alive ? me : pls.Find(q => q.Alive) ?? pls[0];
    camX += (f.X - camX) * Math.Min(1, dt * 8); camY += (f.Y - camY) * Math.Min(1, dt * 8);
  }

  void Move(Pl p) {
    if (p.X < 4 || p.Y < 4 || p.X > WORLD - 4 || p.Y > WORLD - 4) { Kill(p, null, "hit the wall"); return; }
    int ci = Ci(p.X / CELL, p.Y / CELL); bool inside = own[ci] == p.Id;
    // trail collisions (check a small disc around the head)
    for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) { int c2 = Ci(p.X / CELL + i, p.Y / CELL + j); if (c2 < 0) continue; int tr = trail[c2]; if (tr == 0) continue;
      if (tr == p.Id) { if (t - stamp[c2] > .35f && Math.Abs(i) + Math.Abs(j) <= 1) { Kill(p, null, "crossed own trail"); return; } }
      else { var v = ById(tr); if (v != null && v.Alive) Kill(v, p, null); } }
    // head-on
    foreach (var o in pls) if (o != p && o.Alive) { float dx = o.X - p.X, dy = o.Y - p.Y; if (dx * dx + dy * dy < HEAD * HEAD * 2) {
      if (inside) Kill(o, p, null); else if (own[Ci(o.X / CELL, o.Y / CELL)] == o.Id) { Kill(p, o, null); return; } else { Kill(o, p, null); Kill(p, o, null); return; } } }
    if (!inside) {
      var lp = p.Trail.Count > 0 ? p.Trail[p.Trail.Count - 1] : new PointF(-999, -999);
      if (p.Trail.Count == 0 || (p.X - lp.X) * (p.X - lp.X) + (p.Y - lp.Y) * (p.Y - lp.Y) > 16) p.Trail.Add(new PointF(p.X, p.Y));
      for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) { int c2 = Ci(p.X / CELL + i, p.Y / CELL + j); if (c2 >= 0 && own[c2] != p.Id && trail[c2] == 0) { trail[c2] = p.Id; stamp[c2] = t; } } }
    else if (p.Trail.Count > 0) Capture(p);
  }

  void Capture(Pl p) {
    for (int i = 0; i < trail.Length; i++) if (trail[i] == p.Id) { trail[i] = 0; own[i] = p.Id; }
    p.Trail.Clear();
    var vis = new bool[G * G]; var q = new int[G * G]; int qh = 0, qt = 0;
    for (int i = 0; i < G; i++) { foreach (int c in new[] { i, (G - 1) * G + i, i * G, i * G + G - 1 }) if (!vis[c] && own[c] != p.Id) { vis[c] = true; q[qt++] = c; } }
    while (qh < qt) { int c = q[qh++], x = c % G, y = c / G;
      if (x > 0 && !vis[c - 1] && own[c - 1] != p.Id) { vis[c - 1] = true; q[qt++] = c - 1; } if (x < G - 1 && !vis[c + 1] && own[c + 1] != p.Id) { vis[c + 1] = true; q[qt++] = c + 1; }
      if (y > 0 && !vis[c - G] && own[c - G] != p.Id) { vis[c - G] = true; q[qt++] = c - G; } if (y < G - 1 && !vis[c + G] && own[c + G] != p.Id) { vis[c + G] = true; q[qt++] = c + G; } }
    var hit = new HashSet<int>();
    for (int i = 0; i < own.Length; i++) if (!vis[i] && own[i] != p.Id) { own[i] = p.Id; if (trail[i] != 0 && trail[i] != p.Id) hit.Add(trail[i]); }
    foreach (var id in hit) { var v = ById(id); if (v != null) Kill(v, p, null); }
    dirty = true; Recount();
    foreach (var o in pls) if (o != p && o.Alive && counts[o.Id] == 0) Kill(o, p, null);
    if (p.Me) { float pc = counts[p.Id] * 100f / (G * G); if (pc > bestPct) { bestPct = pc; try { File.WriteAllText(save, bestPct.ToString(System.Globalization.CultureInfo.InvariantCulture)); } catch { } } }
  }
  long[] sx2 = new long[256], sy2 = new long[256];
  void Recount() { Array.Clear(counts, 0, counts.Length); Array.Clear(sx2, 0, 256); Array.Clear(sy2, 0, 256);
    for (int i = 0; i < own.Length; i++) { int o = own[i]; counts[o]++; if (o != 0) { sx2[o] += i % G; sy2[o] += i / G; } }
    foreach (var p in pls) if (p.Alive && counts[p.Id] > 0) { float cx = (float)sx2[p.Id] / counts[p.Id] * CELL, cy = (float)sy2[p.Id] / counts[p.Id] * CELL;
      int ci = Ci(cx / CELL, cy / CELL); if (ci >= 0 && own[ci] == p.Id) { p.HX = cx; p.HY = cy; } } }

  void Kill(Pl v, Pl by, string why) {
    if (!v.Alive) return; v.Alive = false; if (by != null) by.Kills++;
    for (int i = 0; i < own.Length; i++) { if (own[i] == v.Id) own[i] = 0; if (trail[i] == v.Id) trail[i] = 0; }
    v.Trail.Clear(); v.Respawn = 2.5f; dirty = true; Recount();
    feed.Insert(0, by != null ? by.Name + "  eliminated  " + v.Name : v.Name + "  " + why); feedT.Insert(0, 4); if (feed.Count > 4) { feed.RemoveAt(4); feedT.RemoveAt(4); }
    if (v.Me) { st = St.Over; deadT = 0; overPct = lastPct; overKills = v.Kills; }
  }

  // ---------- bots ----------
  bool Clear(Pl p, float ang) { for (float d = 8; d <= 74; d += 6) { float x = p.X + (float)Math.Cos(ang) * d, y = p.Y + (float)Math.Sin(ang) * d;
      if (x < 25 || y < 25 || x > WORLD - 25 || y > WORLD - 25) return false; if (OwnTrailNear(p, x, y, 4)) return false; } return true; }
  bool OwnTrailNear(Pl p, float x, float y, int r) { for (int i = -r; i <= r; i += 2) for (int j = -r; j <= r; j += 2) { int c = Ci(x / CELL + i, y / CELL + j); if (c >= 0 && trail[c] == p.Id && t - stamp[c] > .3f) return true; } return false; }
  void Think(Pl p, float dt) { Decide(p, dt); if (Clear(p, p.TA)) return;
    for (int k = 1; k <= 10; k++) foreach (int sg in new[] { 1, -1 }) { float a = p.TA + sg * k * .3f; if (Clear(p, a)) { p.TA = a; return; } } }
  void Decide(Pl p, float dt) {
    bool inside = own[Ci(p.X / CELL, p.Y / CELL)] == p.Id; p.ModeT += dt;
    // edge avoidance
    float m = 120; if (p.X < m || p.Y < m || p.X > WORLD - m || p.Y > WORLD - m) { if (inside || p.Mode != 3) { p.TA = (float)Math.Atan2(WORLD / 2 - p.Y, WORLD / 2 - p.X); if (!inside) p.Mode = 3; return; } }
    if (inside) { if (p.Mode != 0) { p.Mode = 0; p.ModeT = 0; }
      if (p.ModeT > .3f + (p.Id % 3) * .2f) { p.Mode = 1; p.ModeT = 0; p.Leg1 = .6f + (float)rnd.NextDouble() * .9f; p.Leg2 = .5f + (float)rnd.NextDouble() * .9f; p.Turn = rnd.Next(2) == 0 ? 1 : -1; p.TA = (float)Math.Atan2(p.Y - p.HY, p.X - p.HX) + (float)(rnd.NextDouble() - .5) * 1.2f; }
      else if (p.Mode == 0) p.TA = (float)Math.Atan2(p.Y - p.HY, p.X - p.HX) + .6f;
      return; }
    // danger: enemy close to trail or head
    foreach (var o in pls) { if (o == p || !o.Alive) continue; for (int i = 0; i < p.Trail.Count; i += 4) { float dx = o.X - p.Trail[i].X, dy = o.Y - p.Trail[i].Y; if (dx * dx + dy * dy < 140 * 140) { p.Mode = 3; break; } } }
    // hunt nearby enemy trail
    if (p.Mode != 3) foreach (var o in pls) { if (o == p || !o.Alive || o.Trail.Count < 3) continue; var tp = o.Trail[o.Trail.Count / 2]; float dx = tp.X - p.X, dy = tp.Y - p.Y;
      if (dx * dx + dy * dy < 160 * 160) { p.TA = (float)Math.Atan2(dy, dx); return; } }
    if (p.Mode == 1 && p.ModeT > p.Leg1) { p.Mode = 2; p.ModeT = 0; p.TA = p.A + p.Turn * 1.57f; }
    else if (p.Mode == 2 && p.ModeT > p.Leg2) p.Mode = 3;
    if (p.Mode == 3 || p.Trail.Count > 220) { p.Mode = 3; // steer home, curving the same way we turned to avoid own trail
      p.HomeT -= dt; if (p.HomeT > 0) { p.TA = p.HomeA; return; } p.HomeT = .15f;
      float bestD = 1e9f, bestA = (float)Math.Atan2(p.HY - p.Y, p.HX - p.X);
      for (int k = 0; k < 32; k++) { float a = k * 6.2832f / 32, turnCost = Math.Abs((float)Math.IEEERemainder(a - p.A, Math.PI * 2)) * 40;
        for (float d = 10; d < 900; d += 6) { float x = p.X + (float)Math.Cos(a) * d, y = p.Y + (float)Math.Sin(a) * d; int c = Ci(x / CELL, y / CELL);
          if (c < 0 || OwnTrailNear(p, x, y, 4)) break; if (own[c] == p.Id) { if (d + turnCost < bestD) { bestD = d + turnCost; bestA = a; } break; } } }
      p.TA = p.HomeA = bestA; }
  }

  // ---------- drawing ----------
  float SX(float x) { return W / 2 + (x - camX) * scale; } float SY(float y) { return H / 2 + 40 + (y - camY) * scale * TILT; }
  static Color A(Color c, float a) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(a * 255))), c); }
  static Color Dark(Color c, float k) { return Color.FromArgb(255, (int)(c.R * k), (int)(c.G * k), (int)(c.B * k)); }
  static Color Mix(Color a, Color b, float k) { return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k)); }
  void RebuildBitmaps() {
    var top = new int[256]; var side = new int[256]; foreach (var p in pls) { top[p.Id] = Mix(p.C, Bg, .1f).ToArgb(); side[p.Id] = Dark(p.C, .5f).ToArgb(); }
    var bt = new int[G * G]; var bs = new int[G * G]; for (int i = 0; i < own.Length; i++) { int o = own[i]; if (o != 0) { bt[i] = top[o]; bs[i] = side[o]; } }
    Blit(topBmp, bt); Blit(sideBmp, bs); dirty = false; }
  static void Blit(Bitmap b, int[] px) { var d = b.LockBits(new Rectangle(0, 0, G, G), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); }
  void Txt(Graphics g, string s, float size, Color c, float x, float y, int align = 1, FontStyle fs = FontStyle.Bold, float sp = 0) {
    using (var f = new Font("Segoe UI", size, fs, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) { var sf = StringFormat.GenericTypographic;
      float tw = 0; if (sp == 0) tw = g.MeasureString(s, f, 2000, sf).Width; else { foreach (var ch in s) tw += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; tw -= sp; }
      float xx = align == 1 ? x - tw / 2 : align == 2 ? x - tw : x; if (sp == 0) { g.DrawString(s, f, b, xx, y, sf); return; }
      foreach (var ch in s) { g.DrawString(ch.ToString(), f, b, xx, y, sf); xx += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; } } }
  static GraphicsPath Round(RectangleF r, float rad) { var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
    p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }

  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.Clear(Bg); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    if (dirty) RebuildBitmaps();
    // floor slab
    using (var b = new SolidBrush(Color.FromArgb(20, 21, 25))) g.FillRectangle(b, SX(0), SY(WORLD), WORLD * scale, 30);
    using (var b = new SolidBrush(Floor)) g.FillRectangle(b, SX(0), SY(0), WORLD * scale, WORLD * scale * TILT);
    using (var pen = new Pen(FloorLine)) for (int i = 0; i <= WORLD; i += 100) { g.DrawLine(pen, SX(i), SY(0), SX(i), SY(WORLD)); g.DrawLine(pen, SX(0), SY(i), SX(WORLD), SY(i)); }
    // territory: visible crop of bitmaps
    float wx0 = Math.Max(0, camX - W / 2 / scale - 20), wx1 = Math.Min(WORLD, camX + W / 2 / scale + 20), wy0 = Math.Max(0, camY - (H / 2 + 60) / (scale * TILT)), wy1 = Math.Min(WORLD, camY + (H / 2 + 20) / (scale * TILT));
    var src = RectangleF.FromLTRB(wx0 / CELL, wy0 / CELL, wx1 / CELL, wy1 / CELL);
    g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.Half;
    for (int k = (int)DEPTH; k > 0; k -= 3) { var dst = RectangleF.FromLTRB(SX(wx0), SY(wy0) - DEPTH + k, SX(wx1), SY(wy1) - DEPTH + k); g.DrawImage(sideBmp, dst, src, GraphicsUnit.Pixel); }
    g.DrawImage(topBmp, RectangleF.FromLTRB(SX(wx0), SY(wy0) - DEPTH, SX(wx1), SY(wy1) - DEPTH), src, GraphicsUnit.Pixel);
    g.PixelOffsetMode = PixelOffsetMode.Default; g.SmoothingMode = SmoothingMode.AntiAlias;
    // trails
    foreach (var p in pls) { if (!p.Alive || p.Trail.Count < 1) continue; var pts = new List<PointF>(); foreach (var q in p.Trail) pts.Add(new PointF(SX(q.X), SY(q.Y) - DEPTH * .3f)); pts.Add(new PointF(SX(p.X), SY(p.Y) - DEPTH * .3f));
      if (pts.Count < 2) continue; using (var pen = new Pen(A(p.C, .55f), 12 * scale * .7f)) { pen.StartCap = pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round; g.DrawLines(pen, pts.ToArray()); } }
    // players sorted by y
    var order = pls.FindAll(p => p.Alive); order.Sort((a, b) => a.Y.CompareTo(b.Y)); foreach (var p in order) DrawPuck(g, p);
    foreach (var p in order) Txt(g, p.Name, 12, p.Me ? Fg : A(Fg, .7f), SX(p.X), SY(p.Y) - DEPTH - 48, 1, FontStyle.Bold);
    if (st == St.Menu) { DrawMenu(g); return; }
    DrawHud(g); if (st == St.Over) DrawOver(g);
  }
  void DrawPuck(Graphics g, Pl p) {
    bool inside = own[Ci(p.X / CELL, p.Y / CELL)] == p.Id; float base0 = inside ? DEPTH : 0;
    float r = 13 * scale * .8f, cx = SX(p.X), cy = SY(p.Y) - base0, hgt = 14, bob = (float)Math.Abs(Math.Sin((t + p.Id) * 8)) * 2.5f;
    using (var b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillEllipse(b, cx - r, cy - r * TILT, r * 2, r * 2 * TILT);
    float topY = cy - hgt - bob;
    using (var b = new SolidBrush(Dark(p.C, .6f))) { g.FillRectangle(b, cx - r, topY, r * 2, hgt); g.FillEllipse(b, cx - r, cy - bob - r * TILT, r * 2, r * 2 * TILT); }
    using (var b = new SolidBrush(Mix(p.C, Color.White, .18f))) g.FillEllipse(b, cx - r, topY - r * TILT, r * 2, r * 2 * TILT);
    // direction nub + eyes on top
    float ex = (float)Math.Cos(p.A), ey = (float)Math.Sin(p.A) * TILT;
    using (var b = new SolidBrush(Color.White)) { g.FillEllipse(b, cx + ex * r * .45f - ey * 7 - 4, topY + ey * r * .45f + ex * 4 * TILT - 4, 8, 8); g.FillEllipse(b, cx + ex * r * .45f + ey * 7 - 4, topY + ey * r * .45f - ex * 4 * TILT - 4, 8, 8); }
    using (var b = new SolidBrush(Color.FromArgb(20, 20, 26))) { g.FillEllipse(b, cx + ex * r * .55f - ey * 7 - 2, topY + ey * r * .55f + ex * 4 * TILT - 2, 4, 4); g.FillEllipse(b, cx + ex * r * .55f + ey * 7 - 2, topY + ey * r * .55f - ex * 4 * TILT - 2, 4, 4); }
  }

  void DrawHud(Graphics g) {
    var alive = pls.FindAll(p => p.Alive); alive.Sort((a, b) => counts[b.Id].CompareTo(counts[a.Id])); float tot = G * G / 100f;
    if (me != null && me.Alive) lastPct = counts[me.Id] / tot;
    using (var p = Round(new RectangleF(W / 2 - 90, 10, 180, 66), 14)) using (var b = new SolidBrush(Color.FromArgb(215, 18, 18, 22))) g.FillPath(b, p);
    Txt(g, lastPct.ToString("0.00") + "%", 30, Fg, W / 2, 16, 1, FontStyle.Bold, 1); Txt(g, "TERRITORY", 11, Mute, W / 2, 54, 1, FontStyle.Bold, 3);
    using (var p = Round(new RectangleF(W - 230, 18, 212, 30 + Math.Min(6, alive.Count) * 26), 14)) using (var b = new SolidBrush(Color.FromArgb(215, 18, 18, 22))) g.FillPath(b, p);
    Txt(g, "LEADERBOARD", 11, Mute, W - 214, 30, 0, FontStyle.Bold, 2);
    for (int i = 0; i < Math.Min(6, alive.Count); i++) { var p = alive[i]; float y = 52 + i * 26, bw = 180f * counts[p.Id] / Math.Max(1, counts[alive[0].Id]);
      using (var b = new SolidBrush(p.C)) g.FillRectangle(b, W - 214, y + 17, bw, 3);
      Txt(g, (i + 1) + "  " + p.Name, 13, p.Me ? Fg : A(Fg, .75f), W - 208, y, 0, p.Me ? FontStyle.Bold : FontStyle.Regular);
      Txt(g, (counts[p.Id] / tot).ToString("0.0") + "%", 13, p.Me ? Fg : Mute, W - 32, y, 2, FontStyle.Bold); }
    if (feed.Count > 0) using (var p = Round(new RectangleF(12, 12, 280, 14 + feed.Count * 22), 12)) using (var b = new SolidBrush(Color.FromArgb(200, 18, 18, 22))) g.FillPath(b, p);
    for (int i = 0; i < feed.Count; i++) Txt(g, feed[i], 13, A(Fg, Math.Min(1, feedT[i]) * .8f), 24, 22 + i * 22, 0, FontStyle.Regular);
    var mm = new RectangleF(W - 140, H - 140, 122, 122); g.FillRectangle(new SolidBrush(Color.FromArgb(215, 18, 18, 22)), mm);
    g.InterpolationMode = InterpolationMode.Bilinear; g.DrawImage(topBmp, mm);
    if (me != null && me.Alive) using (var pen = new Pen(Color.White, 1.5f)) g.DrawEllipse(pen, mm.X + me.X / WORLD * mm.Width - 4, mm.Y + me.Y / WORLD * mm.Height - 4, 8, 8);
    if (st == St.Play && me != null && me.Trail.Count == 0 && lastPct < 0.8f) Txt(g, "Steer with the mouse (or A / D).  Leave your land, loop around, come back to claim it.", 14, Mute, W / 2, H - 46, 1, FontStyle.Regular);
  }
  void DrawOver(Graphics g) {
    using (var b = new SolidBrush(Color.FromArgb(Math.Min(215, (int)(deadT * 600)), 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H); if (deadT < .3f) return;
    Txt(g, "ELIMINATED", 13, Pal[1], W / 2, 200, 1, FontStyle.Bold, 5); Txt(g, overPct.ToString("0.00") + "%", 64, Fg, W / 2, 228, 1, FontStyle.Bold);
    Txt(g, overKills + " KILLS      " + (overPct >= bestPct - .001f && overPct > 0 ? "NEW BEST" : "BEST " + bestPct.ToString("0.00") + "%"), 14, Pal[0], W / 2, 320, 1, FontStyle.Bold, 2);
    Txt(g, "CLICK OR ENTER TO PLAY AGAIN", 12, A(Mute, .7f + .3f * (float)Math.Sin(t * 4)), W / 2, H - 80, 1, FontStyle.Bold, 3); }
  void DrawMenu(Graphics g) {
    using (var b = new SolidBrush(Color.FromArgb(170, 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
    Txt(g, "CLAIM", 68, Fg, W / 2, 210, 1, FontStyle.Bold, 24); Txt(g, "Draw loops. Take land. Cut their trails.", 15, Mute, W / 2, 300, 1, FontStyle.Regular);
    Txt(g, "BEST  " + bestPct.ToString("0.00") + "%", 12, Mute, W / 2, 340, 1, FontStyle.Bold, 3);
    Txt(g, "CLICK OR PRESS ENTER", 13, A(Fg, .55f + .35f * (float)Math.Sin(t * 3)), W / 2, H - 90, 1, FontStyle.Bold, 4); }

  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new Claim()); }
}
