using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Windows.Forms;

class Claim : Form {
  enum St { Menu, Play, Over }
  class Pl { public int Id, X, Y, DX, DY, NDX, NDY, Kills; public float Prog; public string Name; public Color C; public bool Me, Alive = true; public List<Point> Trail = new List<Point>();
    public int Mode, Steps, Leg; public float Respawn; }
  const int W = 1100, H = 700, N = 90, CS = 34; const float TILT = .55f, DEPTH = 16;
  static readonly Color Bg = Color.FromArgb(14, 14, 16), Floor = Color.FromArgb(28, 29, 34), FloorLine = Color.FromArgb(36, 37, 43), Fg = Color.FromArgb(240, 240, 242), Mute = Color.FromArgb(120, 120, 130);
  static readonly Color[] Pal = { Color.FromArgb(79, 140, 255), Color.FromArgb(255, 77, 87), Color.FromArgb(61, 220, 151), Color.FromArgb(255, 184, 76), Color.FromArgb(170, 120, 255), Color.FromArgb(255, 120, 190), Color.FromArgb(90, 210, 230), Color.FromArgb(200, 220, 90) };
  static readonly string[] Names = { "nova", "Blip", "orbitz", "Kepler", "pebble", "Grav", "Duskk", "tinyboss", "Mochi", "zz_top", "Lumen", "papercut" };
  St st = St.Menu; Random rnd = new Random(); int[,] own = new int[N, N], trail = new int[N, N]; List<Pl> pls = new List<Pl>(); Pl me; float t, camX, camY, deadT;
  float bestPct; List<string> feed = new List<string>(); List<float> feedT = new List<float>(); float speed = 7.5f;
  string save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Claim.best"); DateTime last = DateTime.Now;

  Claim() {
    Text = "Claim"; ClientSize = new Size(W, H); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
    DoubleBuffered = true; BackColor = Bg; KeyPreview = true;
    try { bestPct = float.Parse(File.ReadAllText(save), System.Globalization.CultureInfo.InvariantCulture); } catch { }
    KeyDown += (s, e) => Key(e.KeyCode); MouseDown += (s, e) => { if (st != St.Play) NewGame(); };
    var tm = new Timer { Interval = 15 }; tm.Tick += (s, e) => { var n = DateTime.Now; Step(Math.Min(.033f, (float)(n - last).TotalSeconds)); last = n; Invalidate(); }; tm.Start();
    Reset(false);
  }
  void Key(Keys k) {
    if (st != St.Play) { if (k == Keys.Enter || k == Keys.Space) NewGame(); if (k == Keys.Escape && st == St.Menu) Close(); if (k == Keys.Escape) st = St.Menu; return; }
    if (k == Keys.Escape) { st = St.Menu; return; }
    int dx = 0, dy = 0; if (k == Keys.A || k == Keys.Left) dx = -1; else if (k == Keys.D || k == Keys.Right) dx = 1; else if (k == Keys.W || k == Keys.Up) dy = -1; else if (k == Keys.S || k == Keys.Down) dy = 1; else return;
    if (me.Alive && !(dx == -me.DX && dy == -me.DY)) { me.NDX = dx; me.NDY = dy; }
  }
  void Reset(bool withMe) { own = new int[N, N]; trail = new int[N, N]; pls.Clear(); feed.Clear(); feedT.Clear(); me = null;
    if (withMe) { me = Spawn("you", Pal[0], true); } for (int i = 0; i < 9; i++) Spawn(FreeName(), Pal[1 + i % (Pal.Length - 1)], false);
    var f = me ?? pls[0]; camX = f.X; camY = f.Y; }
  void NewGame() { st = St.Play; Reset(true); deadT = 0; }
  int nextId = 1;
  Pl Spawn(string name, Color c, bool mine, Pl reuse = null) {
    int x = 0, y = 0; for (int tries = 0; tries < 200; tries++) { x = 4 + rnd.Next(N - 8); y = 4 + rnd.Next(N - 8); bool ok = true;
      for (int i = -3; i <= 3 && ok; i++) for (int j = -3; j <= 3; j++) if (own[x + i, y + j] != 0 || trail[x + i, y + j] != 0) { ok = false; break; } if (ok) break; }
    var p = reuse ?? new Pl(); p.Id = nextId++; p.Name = name; p.C = c; p.Me = mine; p.X = x; p.Y = y; p.Alive = true; p.Trail.Clear(); p.Prog = 0; p.Mode = 0; p.Kills = 0;
    int d = rnd.Next(4); p.DX = d == 0 ? 1 : d == 1 ? -1 : 0; p.DY = d == 2 ? 1 : d == 3 ? -1 : 0; p.NDX = p.DX; p.NDY = p.DY;
    for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) own[x + i, y + j] = p.Id;
    if (reuse == null) pls.Add(p); return p; }
  string FreeName() { for (int i = 0; i < 50; i++) { var n = Names[rnd.Next(Names.Length)]; if (!pls.Exists(p => p.Name == n)) return n; } return "bot" + rnd.Next(99); }
  Pl ById(int id) { foreach (var p in pls) if (p.Id == id) return p; return null; }

  void Step(float dt) {
    t += dt; for (int i = feedT.Count - 1; i >= 0; i--) { feedT[i] -= dt; if (feedT[i] <= 0) { feedT.RemoveAt(i); feed.RemoveAt(i); } }
    if (st == St.Over) { deadT += dt; }
    foreach (var p in pls.ToArray()) {
      if (!p.Alive) { if (!p.Me) { p.Respawn -= dt; if (p.Respawn <= 0) { p.Name = null; Spawn(FreeName(), p.C, false, p); } } continue; }
      if (p.Me && st != St.Play) continue;
      p.Prog += speed * dt;
      while (p.Prog >= 1 && p.Alive) { p.Prog -= 1; if (!p.Me) Think(p); p.DX = p.NDX; p.DY = p.NDY; Advance(p); }
    }
    var f = me != null && me.Alive ? me : pls.Find(q => q.Alive) ?? pls[0];
    float fx = f.X + f.DX * f.Prog, fy = f.Y + f.DY * f.Prog; camX += (fx - camX) * Math.Min(1, dt * 8); camY += (fy - camY) * Math.Min(1, dt * 8);
  }

  void Advance(Pl p) {
    int nx = p.X + p.DX, ny = p.Y + p.DY;
    if (nx < 0 || ny < 0 || nx >= N || ny >= N) { Kill(p, null, "hit the wall"); return; }
    int tr = trail[nx, ny];
    if (tr == p.Id) { Kill(p, null, "crossed own trail"); return; }
    if (tr != 0) { var v = ById(tr); if (v != null) Kill(v, p, null); }
    // head-on: someone else's head on this cell
    foreach (var o in pls) if (o != p && o.Alive && o.X == nx && o.Y == ny) { if (own[nx, ny] == p.Id) Kill(o, p, null); else if (own[nx, ny] == o.Id) { Kill(p, o, null); return; } }
    if (own[p.X, p.Y] != p.Id && trail[p.X, p.Y] == 0) { trail[p.X, p.Y] = p.Id; p.Trail.Add(new Point(p.X, p.Y)); }
    p.X = nx; p.Y = ny;
    if (own[nx, ny] == p.Id && p.Trail.Count > 0) Capture(p);
  }

  void Capture(Pl p) {
    foreach (var c in p.Trail) { own[c.X, c.Y] = p.Id; trail[c.X, c.Y] = 0; } p.Trail.Clear();
    // flood fill from outside through cells not owned by p
    var vis = new bool[N + 2, N + 2]; var q = new Queue<Point>(); q.Enqueue(new Point(0, 0)); vis[0, 0] = true;
    while (q.Count > 0) { var c = q.Dequeue(); for (int d = 0; d < 4; d++) { int x = c.X + (d == 0 ? 1 : d == 1 ? -1 : 0), y = c.Y + (d == 2 ? 1 : d == 3 ? -1 : 0);
      if (x < 0 || y < 0 || x > N + 1 || y > N + 1 || vis[x, y]) continue; if (x >= 1 && y >= 1 && x <= N && y <= N && own[x - 1, y - 1] == p.Id) continue; vis[x, y] = true; q.Enqueue(new Point(x, y)); } }
    for (int x = 0; x < N; x++) for (int y = 0; y < N; y++) if (!vis[x + 1, y + 1] && own[x, y] != p.Id) { own[x, y] = p.Id;
      if (trail[x, y] != 0 && trail[x, y] != p.Id) { var v = ById(trail[x, y]); if (v != null && v.Alive) Kill(v, p, null); } }
    // anyone whose head is now inside fully and has no land left dies
    foreach (var o in pls) if (o != p && o.Alive && Count(o) == 0) Kill(o, p, null);
    if (p.Me) { float pc = Pct(p); if (pc > bestPct) { bestPct = pc; SaveBest(); } }
  }
  void SaveBest() { try { File.WriteAllText(save, bestPct.ToString(System.Globalization.CultureInfo.InvariantCulture)); } catch { } }
  int Count(Pl p) { int n = 0; for (int x = 0; x < N; x++) for (int y = 0; y < N; y++) if (own[x, y] == p.Id) n++; return n; }
  float Pct(Pl p) { return Count(p) * 100f / (N * N); }

  void Kill(Pl v, Pl by, string why) {
    if (!v.Alive) return; v.Alive = false; if (by != null) by.Kills++;
    for (int x = 0; x < N; x++) for (int y = 0; y < N; y++) { if (own[x, y] == v.Id) own[x, y] = 0; if (trail[x, y] == v.Id) trail[x, y] = 0; }
    v.Trail.Clear(); v.Respawn = 2.5f;
    feed.Insert(0, by != null ? by.Name + "  eliminated  " + v.Name : v.Name + "  " + why); feedT.Insert(0, 4); if (feed.Count > 4) { feed.RemoveAt(4); feedT.RemoveAt(4); }
    if (v.Me) { st = St.Over; deadT = 0; overPct = lastPct; overKills = v.Kills; }
  }
  float lastPct, overPct; int overKills;

  // ---------- bots ----------
  bool Safe(Pl p, int dx, int dy) { int x = p.X + dx, y = p.Y + dy; if (x < 1 || y < 1 || x >= N - 1 || y >= N - 1) return false; if (dx == -p.DX && dy == -p.DY) return false; return trail[x, y] != p.Id; }
  void Think(Pl p) {
    bool home = own[p.X, p.Y] == p.Id;
    // danger: enemy near my trail -> go home
    bool danger = false; if (p.Trail.Count > 0) foreach (var o in pls) { if (o == p || !o.Alive) continue; foreach (var c in p.Trail) if (Math.Abs(o.X - c.X) + Math.Abs(o.Y - c.Y) < 5) { danger = true; break; } if (danger) break; }
    // hunt: enemy trail adjacent
    for (int d = 0; d < 4; d++) { int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dy = d == 2 ? 1 : d == 3 ? -1 : 0; int x = p.X + dx, y = p.Y + dy;
      if (x >= 0 && y >= 0 && x < N && y < N && trail[x, y] != 0 && trail[x, y] != p.Id && Safe(p, dx, dy)) { p.NDX = dx; p.NDY = dy; return; } }
    if (home) { p.Mode = 0; if (rnd.Next(5) == 0 || !Safe(p, p.DX, p.DY)) Turn(p); p.Steps = 0; p.Leg = 0; return; }
    p.Steps++;
    if (danger || p.Trail.Count > 26 || p.Mode == 2) { p.Mode = 2; GoHome(p); return; }
    int legLen = p.Leg == 0 ? 4 + p.Id % 5 : 5 + p.Id % 4;
    if (p.Steps >= legLen) { p.Steps = 0; p.Leg++; if (p.Leg >= 3) { p.Mode = 2; GoHome(p); return; }
      int cw = p.Id % 2 == 0 ? 1 : -1; int ndx = -p.DY * cw, ndy = p.DX * cw; if (Safe(p, ndx, ndy)) { p.NDX = ndx; p.NDY = ndy; return; } }
    if (!Safe(p, p.DX, p.DY)) Turn(p); else { p.NDX = p.DX; p.NDY = p.DY; }
  }
  void Turn(Pl p) { var opts = new List<int>(); for (int d = 0; d < 4; d++) { int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dy = d == 2 ? 1 : d == 3 ? -1 : 0; if (Safe(p, dx, dy)) opts.Add(d); }
    if (opts.Count == 0) { p.NDX = p.DX; p.NDY = p.DY; return; } int c = opts[rnd.Next(opts.Count)]; p.NDX = c == 0 ? 1 : c == 1 ? -1 : 0; p.NDY = c == 2 ? 1 : c == 3 ? -1 : 0; }
  void GoHome(Pl p) {
    // BFS to nearest own cell avoiding own trail
    var prev = new Dictionary<int, int>(); var q = new Queue<Point>(); q.Enqueue(new Point(p.X, p.Y)); prev[p.X * N + p.Y] = -1; Point goal = new Point(-1, -1);
    while (q.Count > 0 && prev.Count < 4000) { var c = q.Dequeue(); if (own[c.X, c.Y] == p.Id && (c.X != p.X || c.Y != p.Y)) { goal = c; break; }
      for (int d = 0; d < 4; d++) { int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dy = d == 2 ? 1 : d == 3 ? -1 : 0; int x = c.X + dx, y = c.Y + dy;
        if (x < 0 || y < 0 || x >= N || y >= N || trail[x, y] == p.Id || prev.ContainsKey(x * N + y)) continue; if (c.X == p.X && c.Y == p.Y && dx == -p.DX && dy == -p.DY) continue;
        prev[x * N + y] = c.X * N + c.Y; q.Enqueue(new Point(x, y)); } }
    if (goal.X < 0) { Turn(p); return; }
    int cur = goal.X * N + goal.Y; while (prev[cur] != p.X * N + p.Y) cur = prev[cur];
    p.NDX = cur / N - p.X; p.NDY = cur % N - p.Y; }

  // ---------- drawing (tilted pseudo-3D) ----------
  static Color A(Color c, float a) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(a * 255))), c); }
  static Color Dark(Color c, float k) { return Color.FromArgb(c.A, (int)(c.R * k), (int)(c.G * k), (int)(c.B * k)); }
  static Color Mix(Color a, Color b, float k) { return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k)); }
  float SX(float x) { return W / 2 + (x - camX) * CS; } float SY(float y) { return H / 2 + 30 + (y - camY) * CS * TILT; }
  void Txt(Graphics g, string s, float size, Color c, float x, float y, int align = 1, FontStyle fs = FontStyle.Bold, float sp = 0) {
    using (var f = new Font("Segoe UI", size, fs, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) { var sf = StringFormat.GenericTypographic;
      float tw = 0; if (sp == 0) tw = g.MeasureString(s, f, 2000, sf).Width; else { foreach (var ch in s) tw += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; tw -= sp; }
      float xx = align == 1 ? x - tw / 2 : align == 2 ? x - tw : x; if (sp == 0) { g.DrawString(s, f, b, xx, y, sf); return; }
      foreach (var ch in s) { g.DrawString(ch.ToString(), f, b, xx, y, sf); xx += g.MeasureString(ch.ToString(), f, 200, sf).Width + sp; } } }
  static GraphicsPath Round(RectangleF r, float rad) { var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
    p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }

  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.None; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; g.Clear(Bg);
    int x0 = Math.Max(0, (int)(camX - W / 2f / CS) - 1), x1 = Math.Min(N - 1, (int)(camX + W / 2f / CS) + 1);
    int y0 = Math.Max(0, (int)(camY - (H / 2f + 30) / (CS * TILT)) - 1), y1 = Math.Min(N - 1, (int)(camY + (H / 2f) / (CS * TILT)) + 2);
    float ch = CS * TILT;
    // floor + arena edge (thick slab)
    using (var b = new SolidBrush(Floor)) g.FillRectangle(b, SX(0), SY(0), N * CS, N * ch);
    using (var b = new SolidBrush(Color.FromArgb(20, 21, 25))) g.FillRectangle(b, SX(0), SY(N), N * CS, 26);
    using (var pen = new Pen(FloorLine)) { for (int x = x0; x <= x1 + 1; x++) g.DrawLine(pen, SX(x), SY(y0), SX(x), SY(y1 + 1)); for (int y = y0; y <= y1 + 1; y++) g.DrawLine(pen, SX(x0), SY(y), SX(x1 + 1), SY(y)); }
    var brushes = new Dictionary<int, SolidBrush[]>();
    Func<int, SolidBrush[]> BR = id => { SolidBrush[] v; if (!brushes.TryGetValue(id, out v)) { var p = ById(id); var c = p != null ? p.C : Color.Gray;
      v = new[] { new SolidBrush(Mix(c, Bg, .12f)), new SolidBrush(Dark(c, .5f)), new SolidBrush(A(c, .5f)), new SolidBrush(Mix(c, Color.White, .3f)), new SolidBrush(Mix(c, Bg, .2f)) }; brushes[id] = v; } return v; };
    // rows back-to-front so slab sides overlap correctly
    for (int y = y0; y <= y1; y++) {
      for (int x = x0; x <= x1; x++) { int tr = trail[x, y]; if (tr != 0 && own[x, y] == 0) g.FillRectangle(BR(tr)[2], SX(x) + 1, SY(y) + 1, CS - 2, ch - 2); }
      for (int x = x0; x <= x1; x++) { int o = own[x, y]; if (o == 0) continue; var b = BR(o);
        if (trail[x, y] != 0 && trail[x, y] != o) { } 
        float lift = DEPTH; g.FillRectangle((x + y) % 2 == 0 ? b[0] : b[4], SX(x), SY(y) - lift, CS + .5f, ch + .5f);
        if (y == N - 1 || own[x, y + 1] != o) g.FillRectangle(b[1], SX(x), SY(y + 1) - lift, CS + .5f, lift);
        if (y == 0 || own[x, y - 1] != o) g.FillRectangle(b[3], SX(x), SY(y) - lift, CS + .5f, 3);
        if (trail[x, y] != 0) g.FillRectangle(BR(trail[x, y])[2], SX(x) + 1, SY(y) - lift + 1, CS - 2, ch - 2); }
      // players in this row
      g.SmoothingMode = SmoothingMode.AntiAlias;
      foreach (var p in pls) { if (!p.Alive) continue; float px = p.X + p.DX * p.Prog, py = p.Y + p.DY * p.Prog; if ((int)Math.Floor(py + .5f) != y) continue; DrawCube(g, p, px, py); }
      g.SmoothingMode = SmoothingMode.None;
    }
    foreach (var v in brushes.Values) foreach (var b in v) b.Dispose();
    g.SmoothingMode = SmoothingMode.AntiAlias;
    foreach (var p in pls) if (p.Alive) { float px = p.X + p.DX * p.Prog, py = p.Y + p.DY * p.Prog; Txt(g, p.Name, 12, p.Me ? Fg : A(Fg, .7f), SX(px + .5f), SY(py) - 66, 1, FontStyle.Bold); }
    if (st == St.Menu) { DrawMenu(g); return; }
    DrawHud(g); if (st == St.Over) DrawOver(g);
  }
  void DrawCube(Graphics g, Pl p, float px, float py) {
    float s = CS * .78f, cx = SX(px + .5f), cy = SY(py + .5f), lift = DEPTH + 4 + (float)Math.Abs(Math.Sin((t + p.Id) * 9)) * 3, top = s * TILT, hgt = s * .8f;
    using (var b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillEllipse(b, cx - s * .55f, cy - DEPTH - top * .35f, s * 1.1f, top * .8f);
    var front = new RectangleF(cx - s / 2, cy - lift - hgt, s, hgt); var topR = new RectangleF(cx - s / 2, cy - lift - hgt - top, s, top);
    using (var b = new SolidBrush(Dark(p.C, .62f))) g.FillRectangle(b, front);
    using (var b = new SolidBrush(Mix(p.C, Color.White, .15f))) using (var path = Round(topR, 4)) g.FillPath(b, path);
    // eyes on front face, looking toward heading
    float ex = p.DX * 3; using (var b = new SolidBrush(Color.FromArgb(240, 255, 255, 255))) { g.FillEllipse(b, cx - 9 + ex, front.Y + 4, 7, 8); g.FillEllipse(b, cx + 2 + ex, front.Y + 4, 7, 8); }
    using (var b = new SolidBrush(Color.FromArgb(20, 20, 26))) { g.FillEllipse(b, cx - 7 + ex + p.DX, front.Y + 6 + p.DY, 3.5f, 4); g.FillEllipse(b, cx + 4 + ex + p.DX, front.Y + 6 + p.DY, 3.5f, 4); }
    
  }

  void DrawHud(Graphics g) {
    var sorted = pls.FindAll(p => p.Alive); var pc = new Dictionary<Pl, float>(); foreach (var p in sorted) pc[p] = Pct(p); sorted.Sort((a, b) => pc[b].CompareTo(pc[a]));
    if (me != null && me.Alive) lastPct = pc[me];
    using (var p = Round(new RectangleF(W / 2 - 90, 10, 180, 66), 14)) using (var b = new SolidBrush(Color.FromArgb(215, 18, 18, 22))) g.FillPath(b, p);
    Txt(g, lastPct.ToString("0.00") + "%", 30, Fg, W / 2, 16, 1, FontStyle.Bold, 1);
    Txt(g, "TERRITORY", 11, Mute, W / 2, 54, 1, FontStyle.Bold, 3);
    using (var p = Round(new RectangleF(W - 230, 18, 212, 30 + Math.Min(6, sorted.Count) * 26), 14)) using (var b = new SolidBrush(Color.FromArgb(215, 18, 18, 22))) g.FillPath(b, p);
    Txt(g, "LEADERBOARD", 11, Mute, W - 214, 30, 0, FontStyle.Bold, 2);
    for (int i = 0; i < Math.Min(6, sorted.Count); i++) { var p = sorted[i]; float y = 52 + i * 26, bw = 180 * Math.Min(1, pc[p] / Math.Max(1, pc[sorted[0]]));
      using (var b = new SolidBrush(p.C)) g.FillRectangle(b, W - 214, y + 17, bw, 3);
      Txt(g, (i + 1) + "  " + p.Name, 13, p.Me ? Fg : A(Fg, .75f), W - 208, y, 0, p.Me ? FontStyle.Bold : FontStyle.Regular);
      Txt(g, pc[p].ToString("0.0") + "%", 13, p.Me ? Fg : Mute, W - 32, y, 2, FontStyle.Bold); }
    if (feed.Count > 0) using (var p = Round(new RectangleF(12, 12, 280, 14 + feed.Count * 22), 12)) using (var b = new SolidBrush(Color.FromArgb(200, 18, 18, 22))) g.FillPath(b, p);
    for (int i = 0; i < feed.Count; i++) Txt(g, feed[i], 13, A(Fg, Math.Min(1, feedT[i]) * .8f), 24, 22 + i * 22, 0, FontStyle.Regular);
    // minimap
    var mm = new RectangleF(W - 140, H - 140, 122, 122); float k = mm.Width / N;
    using (var b = new SolidBrush(Color.FromArgb(215, 18, 18, 22))) g.FillRectangle(b, mm);
    var mb = new Dictionary<int, SolidBrush>(); for (int x = 0; x < N; x += 1) for (int y = 0; y < N; y += 1) { int o = own[x, y]; if (o == 0) continue; SolidBrush b; if (!mb.TryGetValue(o, out b)) { var pl = ById(o); b = new SolidBrush(pl != null ? pl.C : Color.Gray); mb[o] = b; } g.FillRectangle(b, mm.X + x * k, mm.Y + y * k, k + .4f, k + .4f); }
    foreach (var b in mb.Values) b.Dispose();
    if (me != null && me.Alive) using (var pen = new Pen(Color.White, 1.5f)) g.DrawEllipse(pen, mm.X + me.X * k - 4, mm.Y + me.Y * k - 4, 8, 8);
    if (lastPct == 0 && st == St.Play) { }
    if (t < 99999 && st == St.Play && me != null && me.Trail.Count == 0 && lastPct < 0.4f) Txt(g, "WASD / arrows to steer.  Leave your land, loop around, come back to claim it.  Don't let anyone touch your trail.", 14, Mute, W / 2, H - 46, 1, FontStyle.Regular);
  }
  void DrawOver(Graphics g) {
    using (var b = new SolidBrush(Color.FromArgb(Math.Min(215, (int)(deadT * 600)), 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
    if (deadT < .3f) return;
    Txt(g, "ELIMINATED", 13, Pal[1], W / 2, 200, 1, FontStyle.Bold, 5);
    Txt(g, overPct.ToString("0.00") + "%", 64, Fg, W / 2, 228, 1, FontStyle.Bold);
    Txt(g, overKills + " KILLS      " + (overPct >= bestPct - .001f && overPct > 0 ? "NEW BEST" : "BEST " + bestPct.ToString("0.00") + "%"), 14, Pal[0], W / 2, 320, 1, FontStyle.Bold, 2);
    Txt(g, "CLICK OR ENTER TO PLAY AGAIN", 12, A(Mute, .7f + .3f * (float)Math.Sin(t * 4)), W / 2, H - 80, 1, FontStyle.Bold, 3);
  }
  void DrawMenu(Graphics g) {
    using (var b = new SolidBrush(Color.FromArgb(170, 14, 14, 16))) g.FillRectangle(b, 0, 0, W, H);
    Txt(g, "CLAIM", 68, Fg, W / 2, 210, 1, FontStyle.Bold, 24);
    Txt(g, "Draw loops. Take land. Cut their trails.", 15, Mute, W / 2, 300, 1, FontStyle.Regular);
    Txt(g, "BEST  " + bestPct.ToString("0.00") + "%", 12, Mute, W / 2, 340, 1, FontStyle.Bold, 3);
    Txt(g, "CLICK OR PRESS ENTER", 13, A(Fg, .55f + .35f * (float)Math.Sin(t * 3)), W / 2, H - 90, 1, FontStyle.Bold, 4);
  }

  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new Claim()); }
}
