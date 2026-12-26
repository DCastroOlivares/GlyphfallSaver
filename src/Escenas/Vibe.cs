using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

// Somebody asks an invented assistant for changes, and the program beside the conversation obeys.
public class Vibe : Desktop
{
    class Line { public int[] Cells; public int Back, Pause; public bool Slow; }
    class Act { public char Kind; public string Text; public Line Line; }

    static readonly string[] Cloud = { "............", "....####....", "..########..", ".##########.", "############", "##.####.####", "############", ".##########." };
    static readonly string[] SmallCloud = { "...#####....", ".##########.", "###.####.###", ".##########." };
    static readonly string[] Cat = { "..#......#..", ".###....###.", ".##########.", ".#o####o###.", ".##########.", ".####nn####.", "..########..", "..#########.", ".##########.", ".##########.#", ".##########.#", ".#.##..##.##." };

    readonly string[] stories, source;
    readonly List<Act> acts = new List<Act>();
    readonly List<Line> said = new List<Line>();
    readonly Dictionary<string, Mask> masks = new Dictionary<string, Mask>();
    class Mask { public int[] Data; public int Width, Height; }

    int story, next, act, wait, app, stage, stageAt, thinkAt, added, removed, done;
    string asking, thinking, counted;
    float typed, shown;
    bool ending;
    string[] plan = new string[0], counts;
    readonly List<string> files = new List<string>();

    public Vibe(int width, int height, Settings s, int size, int seed) : base(width, height, s, size, seed)
    {
        stories = Stories.All;
        source = s.TextMode == 8 ? null : s.Paragraphs();
        story = rnd.Next(stories.Length);
        next = rnd.Next(1000);
        SetColors();
        FillDesktop(0, 0, width, height);
        Begin();
    }

    protected override Color[] Palette(Color main)
    {
        Color grey = Color.FromArgb(120, 113, 146), blue = Color.FromArgb(110, 190, 255), gold = Color.FromArgb(255, 206, 110);
        return new[] { Color.FromArgb(214, 210, 228), blue, gold, grey, main, blue, main, Color.FromArgb(255, 110, 125), grey, gold, Color.FromArgb(248, 246, 255), Color.FromArgb(74, 68, 98), Color.FromArgb(94, 230, 190) };
    }

    // ---- The script ----

    void Begin()
    {
        phase = clock = act = wait = stage = added = removed = done = 0;
        stageAt = tick;
        typed = shown = 0;
        ending = false;
        asking = thinking = null;
        plan = new string[0];
        said.Clear();
        acts.Clear();
        files.Clear();
        windows.Clear();
        masks.Clear();
        Arrange(Math.Max(1, Math.Min(4, settings.Windows)));
        app = story++ % stories.Length;
        string[] lines = stories[app].Split('\n'), head = lines[0].Substring(1).Split('|');
        counted = head[1];
        counts = head[2].Split(',');
        windows[0].Title = "nimbo - ~/" + head[0];
        Greet();
        if (settings.TextMode == 8) for (int i = 1; i < lines.Length; i++) Read(lines[i][0], lines[i].Substring(1));
        else Improvise();
        wait = 24;
    }

    void Greet()
    {
        if (windows[0].Rows < 8) return;
        for (int r = 0; r < 2; r++)
        {
            var row = new List<int>();
            Mosaic(row, Cloud, r * 4, Good, false);
            Add(row, "  " + (r == 0 ? "Nimbo" : Language.T("t\u00FA lo sue\u00F1as, yo lo tecleo", "you dream it, I type it")), r == 0 ? Bright : Dim, r);
            said.Add(new Line { Cells = row.ToArray() });
        }
        said.Add(new Line { Cells = new int[0] });
    }

    // Any other text: some lines are requests and the rest, answers.
    void Improvise()
    {
        string[] thoughts = { Language.T("Pensando en voz baja", "Thinking quietly"), Language.T("Ordenando las letras", "Sorting the letters"), Language.T("Mirando por la ventana", "Looking out of the window"), Language.T("Afilando el cursor", "Sharpening the cursor") };
        for (int i = 0; i < 5; i++)
        {
            Read('>', Phrase(48));
            Read('~', thoughts[rnd.Next(thoughts.Length)]);
            Read('[', Phrase(28) + "|" + Phrase(28));
            Read('<', Phrase(170));
            Read('x', "");
            if (i > 0) Read('*', i.ToString());
            Read('<', Phrase(170));
            Read('x', "");
        }
    }

    string Phrase(int most)
    {
        string text = source == null ? RandomText(rnd, characters) : source[next++ % source.Length].TrimStart('>');
        if (settings.TextMode == 3 || settings.TextMode == 5) text = Reports.Fill(text, rnd);
        text = text.Replace('|', ' ').Trim();
        if (text.Length > most)
        {
            int space = text.LastIndexOf(' ', most);
            int from = source != null && source.Length == 1 ? rnd.Next(text.Length - most) : 0; // a single long paragraph: a piece of it
            if (from > 0) { from = text.IndexOf(' ', from) + 1; space = text.LastIndexOf(' ', Math.Min(text.Length - 1, from + most)); }
            text = text.Substring(from, space > from ? space - from : Math.Min(most, text.Length - from));
        }
        return text == "" ? "..." : text;
    }

    void Read(char kind, string text)
    {
        bool own = settings.TextMode == 8;
        if (kind == '<') { Say("nimbo  ", Good, text, Plain, 0, 17, true); return; }
        if (kind == '?')
        {
            string[] parts = text.Split('|');
            Say(Language.T("leer ", "read "), Keyword, parts[0] + " - " + parts[1], Plain, 0, 20, false);
            return;
        }
        if (kind == '@') { Say(Language.T("cambiar ", "change "), Quote, text, Plain, 0, 8, false); acts.Add(new Act { Kind = 'f', Text = text }); return; }
        if (kind == '+' || kind == '-') { Say("  " + kind + "  ", kind == '+' ? Busy : Bad, text, kind == '+' ? Busy : Bad, kind == '+' ? 3 : 4, 5, true); acts.Add(new Act { Kind = kind }); return; }
        if (kind == 'T') { Say(Language.T("probar", "test"), Keyword, "", Plain, 0, 9, false); return; }
        if (kind == 'v') { Say(Language.T("  bien  ", "  pass  "), Busy, text, Plain, 0, 10, false); return; }
        if (kind == '!') { Say(Language.T("  mal   ", "  fail  "), Bad, text, Bad, 0, 18, false); return; }
        acts.Add(new Act { Kind = kind, Text = own ? text : text.Trim() });
    }

    // Prepares some lines, cut to the width of the window; the following ones start under the text.
    void Say(string label, int labelKind, string text, int kind, int back, int pause, bool slow)
    {
        int columns = windows[0].Columns, number = acts.Count;
        foreach (var cells in Cut(label, labelKind, text, kind, columns, number)) acts.Add(new Act { Kind = 'r', Line = new Line { Cells = cells, Back = back, Slow = slow } });
        acts[acts.Count - 1].Line.Pause = pause;
    }

    List<int[]> Cut(string label, int labelKind, string text, int kind, int columns, int number)
    {
        var rows = new List<int[]>();
        var row = new List<int>();
        Add(row, label, labelKind, number);
        int indent = Math.Min(row.Count, Math.Max(0, columns - 8)), start = row.Count;
        int lead = text.Length - text.TrimStart(' ').Length;
        for (int i = 0; i < lead; i++) row.Add(' ');
        foreach (string word in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string ready = settings.TextMode == 0 ? word : Shown(word);
            if (row.Count > start && row.Count + 1 + ready.Length > columns)
            {
                rows.Add(row.ToArray());
                row.Clear();
                for (int i = 0; i < indent; i++) row.Add(' ');
                start = row.Count;
            }
            if (row.Count > start + (rows.Count == 0 ? lead : 0)) row.Add(' ');
            foreach (char c in ready) row.Add(Ink(c, kind, number * 97 + row.Count));
        }
        rows.Add(row.ToArray());
        return rows;
    }

    void Arrange(int count)
    {
        int margin = Math.Max(3, (int)(Math.Min(width, height) * 0.028f)), gap = Math.Max(2, margin * 4 / 5);
        int across = width - 2 * margin, down = height - 2 * margin;
        bool swapped = rnd.Next(2) == 0;
        if (count == 1) { Open(Tool.Chat, margin, margin, across, down, 0); return; }
        if (width > height * 11 / 10)
        {
            int main = (int)(across * (0.55 + rnd.NextDouble() * 0.05)), rest = across - main - gap, side = swapped ? margin : margin + main + gap;
            Open(Tool.Chat, swapped ? margin + rest + gap : margin, margin, main, down, 0);
            int first = count == 2 ? down : (int)((down - gap) * (count == 3 ? 0.69 : 0.55)), y = margin + first + gap, low = down - first - gap;
            Open(Tool.Preview, side, margin, rest, first, 10);
            if (count == 3) Open(Tool.Plan, side, y, rest, low, 19);
            if (count < 4) return;
            int half = (low - gap) * 56 / 100;
            Open(Tool.Plan, side, y, rest, half, 19);
            Open(Tool.Console, side, y + half + gap, rest, low - gap - half, 28);
            return;
        }
        int tall = (int)(down * 0.54), other = down - tall - gap, from = swapped ? margin : margin + tall + gap;
        Open(Tool.Chat, margin, swapped ? margin + other + gap : margin, across, tall, 0);
        int wide = count == 2 ? across : (across - gap) * 56 / 100, right = margin + wide + gap, narrow = across - wide - gap;
        Open(Tool.Preview, margin, from, wide, other, 10);
        if (count == 3) Open(Tool.Plan, right, from, narrow, other, 19);
        if (count < 4) return;
        int upper = (other - gap) * 58 / 100;
        Open(Tool.Plan, right, from, narrow, upper, 19);
        Open(Tool.Console, right, from + upper + gap, narrow, other - gap - upper, 28);
    }

    protected override string Name(Tool tool)
    {
        return tool == Tool.Preview ? Language.T("vista previa", "preview") : tool == Tool.Console ? Language.T("consola", "console") : tool.ToString().ToLowerInvariant();
    }

    // Moves the conversation forward; false when it is over.
    bool Talk()
    {
        if (wait > 0) { wait--; return true; }
        if (act >= acts.Count) return false;
        var now = acts[act];
        if (now.Kind == '>')
        {
            if (asking == null) { asking = Shown(now.Text); typed = 0; wait = Pause(14); return true; }
            if (typed < asking.Length) { typed = Math.Min(asking.Length, typed + 0.8f * rate); if (typed >= asking.Length) wait = Pause(11); return true; }
            said.Add(new Line { Cells = new int[0] });
            foreach (var cells in Cut(Language.T("t\u00FA  ", "you  "), Busy, now.Text, Bright, windows[0].Columns, act)) said.Add(new Line { Cells = cells, Back = 2 });
            said.Add(new Line { Cells = new int[0] });
            asking = null;
            wait = Pause(8);
        }
        else if (now.Kind == '~')
        {
            if (thinking == null) { thinking = Shown(now.Text); thinkAt = tick; wait = Pause(38 + rnd.Next(14)); return true; }
            thinking = null;
        }
        else if (now.Kind == 'r')
        {
            if (shown == 0) said.Add(now.Line);
            shown += now.Line.Slow ? 3.2f * rate : 1000;
            if (shown < now.Line.Cells.Length) return true;
            shown = 0;
            wait = now.Line.Pause == 0 ? 0 : Pause(now.Line.Pause);
        }
        else if (now.Kind == '*') { stage = Math.Min(4, int.Parse(now.Text)); stageAt = tick; wait = Pause(14); }
        else if (now.Kind == '[') { plan = now.Text.Split('|'); done = 0; wait = Pause(10); }
        else if (now.Kind == 'x') { done++; wait = Pause(5); }
        else if (now.Kind == '+') added++;
        else if (now.Kind == '-') removed++;
        else if (now.Kind == 'f' && !files.Contains(now.Text)) files.Add(now.Text);
        act++;
        while (said.Count > 400) said.RemoveAt(0);
        return true;
    }

    // ---- The windows with text ----

    // Two by four dots in each cell.
    void Mosaic(List<int> row, string[] art, int top, int kind, bool blink)
    {
        for (int c = 0; c < art[0].Length; c += 2)
        {
            int bits = 0;
            for (int i = 0; i < 8; i++)
            {
                int y = top + i / 2, x = c + i % 2;
                bool hole = art[y][x] == '.', eye = hole && x > 1 && x < 10 && y > 0 && art[y][x - 1] == '#' && art[y][x + 1] == '#';
                if (!hole || (eye && blink)) bits |= 1 << i;
            }
            row.Add(Dots + bits | (settings.ColorMode == 2 ? Rainbow + c * 2 : kind) << 16);
        }
    }

    void ShowChat(Window w)
    {
        Array.Clear(w.Cells, 0, w.Cells.Length);
        Array.Clear(w.Backs, 0, w.Backs.Length);
        bool full = w.Rows >= 8;
        int input = full ? w.Rows - 2 : w.Rows - 1, room = full ? w.Rows - 5 : w.Rows - 1, first = Math.Max(0, said.Count - room);
        for (int r = 0; r < room && first + r < said.Count; r++)
        {
            var line = said[first + r];
            bool last = first + r == said.Count - 1 && shown > 0;
            w.Backs[r] = line.Back;
            PutRow(w, r, line.Cells, last ? (int)shown : line.Cells.Length);
        }
        var row = new List<int>();
        if (full)
        {
            if (thinking != null)
            {
                Mosaic(row, SmallCloud, 0, Good, tick / 5 % 9 == 0);
                Add(row, "  ", Good, 0);
                int light = (tick - thinkAt) % 40;
                string text = thinking + new string('.', tick / 8 % 4);
                for (int i = 0; i < text.Length; i++) row.Add(Ink(text[i], Math.Abs(i - light) < 3 ? Bright : Good, i));
                Add(row, "  " + ((tick - thinkAt) / 30f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s", Faint, 1);
                PutRow(w, input - 2, row.ToArray(), row.Count);
                row.Clear();
                for (int c = 0; c < 6; c++) // it rains while it thinks
                {
                    int drop = (tick / 3 + c * 5) % 7, bits = drop < 4 ? 1 << (drop * 2 + c % 2) : 0;
                    row.Add(bits == 0 || c == 0 ? ' ' : Dots + bits | Keyword << 16);
                }
                PutRow(w, input - 1, row.ToArray(), row.Count);
                row.Clear();
            }
            else if (asking == null && said.Count > 3)
            {
                Add(row, ending ? Language.T("todo tranquilo por aqu\u00ED", "all quiet here") : Language.T("trabajando", "working") + new string('.', tick / 8 % 4), Faint, 2);
                PutRow(w, input - 2, row.ToArray(), row.Count);
                row.Clear();
            }
            string count = counted + ": " + counts[Math.Min(stage, counts.Length - 1)];
            Add(row, Language.T("archivos: ", "files: ") + files.Count + Language.T("   l\u00EDneas: +", "   lines: +") + added + " -" + removed, Dim, 3);
            var right = new List<int>();
            Add(right, count, Warn, 4);
            if (row.Count + 2 + right.Count <= w.Columns) { while (row.Count + right.Count < w.Columns) row.Add(' '); row.AddRange(right); }
            PutRow(w, w.Rows - 1, row.ToArray(), row.Count);
            row.Clear();
        }
        w.Backs[input] = 5;
        Add(row, "> ", Busy, 5);
        string now = asking == null ? "" : asking.Substring(0, Math.Min(asking.Length, (int)typed));
        int space = Math.Max(1, w.Columns - 4);
        if (now.Length > space) now = now.Substring(now.Length - space);
        for (int i = 0; i < now.Length; i++) row.Add(Ink(now[i], Bright, i));
        row.Add(now != "" || tick / 14 % 2 == 0 ? Block | Busy << 16 : ' ');
        if (asking == null) Add(row, Language.T(" pide algo", " ask for something"), Faint, 6);
        PutRow(w, input, row.ToArray(), row.Count);
    }

    void ShowPlan(Window w)
    {
        Array.Clear(w.Cells, 0, w.Cells.Length);
        if (plan.Length == 0) return;
        int bar = w.Rows > plan.Length + 1 ? w.Rows - 1 : w.Rows, each = plan.Length * 2 <= bar ? 2 : 1;
        for (int i = 0; i < plan.Length && i * each < bar; i++)
        {
            var row = new List<int>();
            row.Add((i < done ? Ticked : Unticked) | (i < done ? Busy : i == done ? Good : Faint) << 16);
            row.Add(' ');
            row.Add(' ');
            Add(row, plan[i], i < done ? Dim : i == done ? Bright : Plain, i);
            PutRow(w, i * each, row.ToArray(), row.Count);
        }
        if (bar == w.Rows) return;
        for (int c = 0; c < w.Columns; c++)
        {
            bool full = c * plan.Length < done * w.Columns;
            w.Cells[bar * w.Columns + c] = (full ? Full : Empty) | (full ? Busy : Faint) << 16;
        }
    }

    void ShowConsole(Window w)
    {
        if (w.Next-- > 0) return;
        w.Next = Pause(8 + rnd.Next(50));
        var row = new List<int>();
        int n = w.Logged++, kind = rnd.Next(9);
        string[] notes = { Language.T("aviso: el caf\u00E9 se enfr\u00EDa", "warning: the coffee is getting cold"), Language.T("cach\u00E9 vac\u00EDa y feliz", "cache empty and happy"), Language.T("nadie mira el registro", "nobody reads the log"), Language.T("aviso: demasiado optimismo", "warning: too much optimism") };
        if (kind == 0) Add(row, notes[rnd.Next(notes.Length)], Warn, n);
        else if (kind < 3) { Add(row, Language.T("recargado ", "reloaded "), Busy, n); Add(row, rnd.Next(20, 90) + " ms", Dim, n); }
        else
        {
            Add(row, "200 ", Busy, n);
            Add(row, "GET /" + (files.Count == 0 || kind < 6 ? "" : files[rnd.Next(files.Count)]), Plain, n);
            Add(row, "  " + rnd.Next(1, 30) + " ms", Dim, n);
        }
        w.Log.Add(row.ToArray());
        while (w.Log.Count > w.Rows) w.Log.RemoveAt(0);
        Array.Clear(w.Cells, 0, w.Cells.Length);
        for (int r = 0; r < w.Log.Count; r++) PutRow(w, r, w.Log[r], w.Log[r].Length);
    }

    void PutRow(Window w, int row, int[] cells, int count)
    {
        for (int i = 0; i < Math.Min(w.Columns, Math.Min(count, cells.Length)); i++) Put(w, row * w.Columns + i, cells[i]);
    }

    // ---- The program that changes. Drawn on a page of 715 x 622, fitted to its window ----

    Graphics g;
    Rectangle page;
    float ox, oy, k, now, since;

    void ShowPreview(Window w)
    {
        int bar = TitleHeight, pad = line + Math.Max(1, (int)(8 * unit));
        page = Rectangle.Intersect(new Rectangle(w.X + pad, w.Y + bar + pad, w.Width - 2 * pad, w.Height - bar - 2 * pad), new Rectangle(0, 0, width, height));
        if (page.Width < 8 || page.Height < 8) return;
        k = Math.Min(page.Width / 715f, page.Height / 622f);
        ox = page.X + (page.Width - 715 * k) / 2;
        oy = page.Y + (page.Height - 622 * k) / 2;
        now = tick / 30f;
        since = (tick - stageAt) / 30f;
        using (g = Graphics.FromImage(Frame))
        {
            g.SetClip(page);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            if (app == 0) Shop(); else if (app == 1) Clock(); else if (app == 2) Tasks(); else Weather();
            g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
        }
        g = null;
    }

    static Color Rgb(int r, int green, int b) { return Color.FromArgb(r, green, b); }

    // The colors of the program follow the color options too.
    Color Tone(Color c)
    {
        if (settings.VariedColors) return settings.ColorMode == 1 ? Turn(c, cycle) : c;
        Color main = settings.ColorMode == 0 ? settings.Color : FromHue(settings.ColorMode == 1 ? cycle : 140);
        float light = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255;
        return light < 0.8f ? Blend(Color.Black, main, 0.08f + light * 0.95f) : Blend(Blend(Color.Black, main, 0.84f), Color.White, (light - 0.8f) / 0.2f * 0.8f);
    }

    void Paper(Color c) { using (var b = new SolidBrush(Tone(c))) g.FillRectangle(b, page); }
    void Box(float x, float y, float w, float h, Color c) { using (var b = new SolidBrush(Tone(c))) g.FillRectangle(b, ox + x * k, oy + y * k, w * k, h * k); }
    // As wide as the page, whatever its shape.
    void Band(float y, float h, Color c) { using (var b = new SolidBrush(Tone(c))) g.FillRectangle(b, page.X, oy + y * k, page.Width, h * k + (y + h >= 622 ? page.Bottom - oy - 622 * k + 1 : 0)); }
    void Oval(float x, float y, float rx, float ry, Color c) { using (var b = new SolidBrush(Tone(c))) g.FillEllipse(b, ox + (x - rx) * k, oy + (y - ry) * k, 2 * rx * k, 2 * ry * k); }

    void Poly(Color c, params float[] at)
    {
        var points = new PointF[at.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new PointF(ox + at[2 * i] * k, oy + at[2 * i + 1] * k);
        using (var b = new SolidBrush(Tone(c))) g.FillPolygon(b, points);
    }

    void Stroke(float x0, float y0, float x1, float y1, float thick, Color c)
    {
        using (var p = new Pen(Tone(c), Math.Max(1, thick * k)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, ox + x0 * k, oy + y0 * k, ox + x1 * k, oy + y1 * k);
    }

    GraphicsPath Rounded(float x, float y, float w, float h, float r)
    {
        var path = new GraphicsPath();
        float d = Math.Max(0.1f, Math.Min(2 * r, Math.Min(w, h))) * k, l = ox + x * k, t = oy + y * k, right = l + w * k - d, bottom = t + h * k - d;
        path.AddArc(l, t, d, d, 180, 90);
        path.AddArc(right, t, d, d, 270, 90);
        path.AddArc(right, bottom, d, d, 0, 90);
        path.AddArc(l, bottom, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    void Round(float x, float y, float w, float h, float r, Color c)
    {
        using (var path = Rounded(x, y, w, h, r))
        using (var b = new SolidBrush(Tone(c))) g.FillPath(b, path);
    }

    // align: 0 from the left, 1 centered. Returns the width.
    float Label(string text, float x, float y, float size, Color c, int align, bool bold)
    {
        text = Shown(text);
        int points = (int)Math.Round(size * k);
        if (points < 4 || text == "") return 0;
        string key = points + (bold ? "b" : "n") + text;
        Mask mask;
        if (!masks.TryGetValue(key, out mask))
        {
            if (masks.Count > 80) masks.Clear();
            int[] ends = Fonts.LetterEnds(face, text, points, bold, settings.Italic);
            mask = new Mask { Width = ends[ends.Length - 1] + points, Height = points * 2 };
            mask.Data = Fonts.Raster(face, text, points, bold, settings.Italic, mask.Width, mask.Height, points / 2);
            masks[key] = mask;
        }
        g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); // the letters go straight to the pixels
        int color = Tone(c).ToArgb(), left = (int)(ox + x * k) - (align == 1 ? mask.Width / 2 : points / 2), top = (int)(oy + y * k) - points * 6 / 10;
        for (int r = Math.Max(0, page.Y - top); r < mask.Height && top + r < page.Bottom; r++)
            for (int i = Math.Max(0, page.X - left); i < mask.Width && left + i < page.Right; i++)
                if (mask.Data[r * mask.Width + i] != 0) pixels[(top + r) * width + left + i] = Mix(pixels[(top + r) * width + left + i], color, mask.Data[r * mask.Width + i]);
        return (mask.Width - points) / k;
    }

    float Measure(string text, float size) { return Fonts.LetterEnds(face, Shown(text) + " ", Math.Max(4, (int)Math.Round(size * k)), settings.Bold, settings.Italic)[Shown(text).Length] / k; }

    // Speech; the tail points down and to the left of x, y.
    void Bubble(string text, float x, float y)
    {
        if (k * 20 < 4) return;
        float w = Measure(text, 20) + 24;
        x = Math.Min(x, (page.Right - ox) / k - w - 6);
        Round(x - 2, y - 2, w + 4, 46, 15, Rgb(70, 60, 90));
        Poly(Rgb(70, 60, 90), x + 10, y + 38, x + 34, y + 38, x, y + 60);
        Round(x, y, w, 42, 13, Color.White);
        Poly(Color.White, x + 13, y + 38, x + 30, y + 38, x + 5, y + 55);
        Label(text, x + w / 2, y + 12, 20, Rgb(56, 48, 74), 1, settings.Bold);
    }

    void Pixels(string[] art, float x, float y, float size, Color body, bool blink)
    {
        int dot = Math.Max(1, (int)Math.Round(size * k)), left = (int)(ox + x * k), top = (int)(oy + y * k);
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.None;
        using (var fur = new SolidBrush(Tone(body)))
        using (var eye = new SolidBrush(Tone(Rgb(30, 24, 44))))
        using (var nose = new SolidBrush(Tone(Rgb(255, 140, 160))))
            for (int r = 0; r < art.Length; r++)
                for (int c = 0; c < art[r].Length; c++)
                    if (art[r][c] != '.') g.FillRectangle(art[r][c] == 'n' ? nose : art[r][c] == 'o' && !blink ? eye : fur, left + c * dot, top + r * dot, dot, dot);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
    }

    static float Sin(double a) { return (float)Math.Sin(a); }
    static float Cos(double a) { return (float)Math.Cos(a); }
    static float Ease(float t) { t = Math.Max(0, Math.Min(1, t)); return 1 - (1 - t) * (1 - t) * (1 - t); }

    void Shop()
    {
        Paper(Rgb(244, 240, 232));
        Label(Language.T("Macetas P\u00E9rez", "Potts & Pots"), 28, 28, 34, Rgb(56, 74, 62), 0, true);
        Label(Language.T("plantas que casi se cuidan solas", "plants that almost look after themselves"), 30, 72, 18, Rgb(128, 136, 124), 0, settings.Bold);
        Color green = Rgb(92, 160, 104), leaf = Rgb(74, 142, 96), petal = Rgb(236, 132, 156);
        string[] names = { Language.T("Cactus  7 \u20AC", "Cactus  7"), Language.T("Aloe  9 \u20AC", "Aloe  9"), Language.T("Margarita  5 \u20AC", "Daisy  5") };
        for (int i = 0; i < 3; i++)
        {
            float x = 28 + i * 224, m = x + 105, y = 104, sway = 3 * Sin(now * 1.6 + i * 2);
            Round(x, y, 211, 184, 8, Rgb(228, 226, 212));
            if (i == 0) { Stroke(m, y + 42, m, y + 88, 28, green); Stroke(m - 28, y + 54, m - 28, y + 70, 12, green); Stroke(m - 28, y + 70, m, y + 70, 9, green); }
            else if (i == 1) for (int a = -50; a <= 50; a += 25) { double q = (a + sway * 2) * Math.PI / 180; Stroke(m, y + 90, m + 62 * Sin(q), y + 90 - 62 * Cos(q), 9, leaf); }
            else
            {
                Stroke(m, y + 90, m + sway, y + 44, 6, leaf);
                for (int a = 0; a < 6; a++) Oval(m + sway + 17 * Cos(a * Math.PI / 3), y + 40 + 17 * Sin(a * Math.PI / 3), 10, 10, petal);
                Oval(m + sway, y + 40, 9, 9, Rgb(250, 206, 100));
            }
            Poly(Rgb(198, 112, 78), m - 30, y + 90, m + 30, y + 90, m + 22, y + 130, m - 22, y + 130);
            Label(names[i], m, y + 150, 18, Rgb(86, 100, 88), 1, settings.Bold);
        }
        float bx = 232, by = 526;
        if (stage == 0) Box(bx, by, 250, 66, Rgb(150, 150, 150));
        else
        {
            by -= Math.Abs(Sin(now * 3.9)) * 12;
            float turn = now * 0.25f % 1;
            using (var path = Rounded(bx, by, 250, 66, 33))
            using (var b = new LinearGradientBrush(new RectangleF(ox + (bx - turn * 500) * k, oy, 500 * k, 100), Color.Black, Color.White, 0f))
            {
                Color pink = Tone(Rgb(255, 128, 170)), gold = Tone(Rgb(255, 200, 84));
                b.InterpolationColors = new ColorBlend { Colors = new[] { pink, gold, pink }, Positions = new[] { 0, 0.5f, 1 } };
                g.FillPath(b, path);
            }
        }
        Label(Language.T("Comprar", "Buy") + (stage == 0 ? "" : " :)"), bx + 125, by + 22, 26, stage == 0 ? Rgb(225, 225, 225) : Color.White, 1, true);
        Color[] furs = { Rgb(238, 168, 92), Rgb(150, 146, 166), Rgb(196, 178, 214), Rgb(92, 84, 110), Rgb(206, 140, 96) };
        if (stage < 2) return;
        float drop = stage > 2 ? 0 : (1 - Ease(since / 0.4f)) * 160;
        int dot = Math.Max(1, (int)Math.Round(7 * k));
        Pixels(Cat, bx + 80, by - 12 * dot / k - drop, 7, furs[0], now % 3.1f < 0.14f);
        if (stage == 3 && since > 0.3f)
            Bubble((int)(since / 2.6f) % 3 == 0 ? Language.T("\u00BFOtro cactus?", "Another cactus?") : (int)(since / 2.6f) % 3 == 1 ? Language.T("\u00BFEn serio?", "Really?") : Language.T("T\u00FA sabr\u00E1s.", "If you say so."), bx + 186, by - 112);
        if (stage < 4) return;
        float[] at = { .03f, .82f, .16f, .87f, .80f, .85f, .92f, .80f, .05f, .26f, .36f, .27f, .68f, .26f, .88f, .03f, .70f, .04f, .14f, .66f, .84f, .64f, .27f, .80f, .58f, .05f };
        for (int i = 0; i < 13; i++)
        {
            float age = since - 0.15f - i * 0.13f;
            if (age < 0) continue;
            Pixels(Cat, at[2 * i] * 655, at[2 * i + 1] * 564 - Math.Abs(Sin(now * 4.2 + i)) * 7 + (1 - Ease(age / 0.2f)) * 24, i % 3 == 0 ? 5 : 4, furs[(i + 1) % 5], (now + i * 0.37f) % 2.7f < 0.14f);
        }
    }

    float turned = 610; // minutes shown by the clock

    void Clock()
    {
        if (stage == 0)
        {
            Paper(Rgb(226, 226, 226));
            Box(207, 240, 300, 120, Rgb(200, 200, 200));
            Label("10:10", 357, 268, 64, Rgb(120, 120, 120), 1, settings.Bold);
            return;
        }
        turned += stage == 1 ? 1 / 60f : stage == 2 ? 9 * Ease(since) : stage == 3 ? -9 * Ease(since) : -0.4f;
        if (turned < 0) turned += 720;
        if (turned >= 720) turned -= 720;
        Paper(Rgb(58, 76, 118));
        for (int i = 0; i < 9; i++) Box(20 + i * 80, -600, 3, 1900, Rgb(66, 85, 129));
        float x = 357, y = 330;
        // The house of the cuckoo, above the face.
        Poly(Rgb(126, 78, 56), x - 230, y - 150, x, y - 312, x + 230, y - 150);
        Round(x - 196, y - 176, 392, 420, 18, Rgb(150, 94, 66));
        float swing = 0.32f * Sin(now * 3);
        Stroke(x, y + 170, x + 90 * Sin(swing), y + 170 + 90 * Cos(swing), 7, Rgb(226, 178, 88));
        Oval(x + 100 * Sin(swing), y + 170 + 96 * Cos(swing), 22, 22, Rgb(244, 200, 104));
        Oval(x, y, 178, 178, Rgb(226, 178, 88));
        Oval(x, y, 164, 164, Rgb(250, 244, 230));
        for (int i = 0; i < 12; i++) { float s = Sin(i * Math.PI / 6), c = Cos(i * Math.PI / 6), from = i % 3 == 0 ? 126 : 138; Stroke(x + from * s, y - from * c, x + 148 * s, y - 148 * c, i % 3 == 0 ? 9 : 5, Rgb(84, 62, 58)); }
        double hour = turned / 720 * 2 * Math.PI, minute = turned % 60 / 60 * 2 * Math.PI, second = Math.Floor(now * (stage >= 3 ? -1 : 1)) / 60 * 2 * Math.PI;
        Stroke(x, y, x + 82 * Sin(hour), y - 82 * Cos(hour), 13, Rgb(62, 48, 56));
        Stroke(x, y, x + 122 * Sin(minute), y - 122 * Cos(minute), 8, Rgb(62, 48, 56));
        Stroke(x - 24 * Sin(second), y + 24 * Cos(second), x + 130 * Sin(second), y - 130 * Cos(second), 3, Rgb(222, 86, 86));
        Oval(x, y, 11, 11, Rgb(222, 86, 86));
        // The little door and who lives there.
        Round(x - 34, y - 262, 68, 72, 30, Rgb(64, 40, 36));
        if (stage < 4) { Round(x - 28, y - 256, 56, 62, 26, Rgb(182, 122, 82)); Oval(x + 14, y - 224, 4, 4, Rgb(244, 200, 104)); return; }
        float beat = since % 5, outside = Ease(beat / 0.35f) * Ease((4.2f - beat) / 0.35f);
        if (outside <= 0.02f) return;
        float bx = x + 6 * outside, by = y - 222 + 6 * outside + (beat > 0.5f && beat < 1.4f ? 5 * Sin(beat * 22) : 0), z = 0.55f + 0.75f * outside;
        Oval(bx, by, 24 * z, 26 * z, Rgb(104, 178, 204));
        Oval(bx, by + 9 * z, 15 * z, 15 * z, Rgb(236, 240, 232));
        Poly(Rgb(250, 184, 74), bx - 7 * z, by - 6 * z, bx + 7 * z, by - 6 * z, bx, by + 5 * z);
        Oval(bx - 9 * z, by - 11 * z, 3.4f * z, 3.4f * z, Rgb(30, 24, 44));
        Oval(bx + 9 * z, by - 11 * z, 3.4f * z, 3.4f * z, Rgb(30, 24, 44));
        Poly(Rgb(214, 62, 84), bx, by + 11 * z, bx - 13 * z, by + 4 * z, bx - 13 * z, by + 18 * z);
        Poly(Rgb(214, 62, 84), bx, by + 11 * z, bx + 13 * z, by + 4 * z, bx + 13 * z, by + 18 * z);
        if (outside > 0.95f) Bubble((int)(since / 5) % 2 == 0 ? Language.T("Buenas tardes.", "Good evening.") : Language.T("Cu-c\u00FA, si me permite.", "Cuckoo, if I may."), bx + 56, by - 62);
    }

    void Tasks()
    {
        bool pretty = stage > 0;
        Paper(pretty ? Rgb(236, 240, 250) : Color.White);
        if (pretty) Band(0, 100, Rgb(98, 110, 214));
        Label(Language.T("Tareas de hoy", "Today's tasks"), 34, 40, 34, pretty ? Color.White : Rgb(90, 90, 90), 0, true);
        if (stage >= 3) // the face of the list
        {
            float fx = 500, fy = 52 + 3 * Sin(now * 5);
            Oval(fx, fy, 34, 34, Rgb(255, 214, 110));
            bool shut = now % 2.9f < 0.14f;
            Oval(fx - 12, fy - 7, 4, shut ? 1 : 6, Rgb(56, 44, 60));
            Oval(fx + 12, fy - 7, 4, shut ? 1 : 6, Rgb(56, 44, 60));
            using (var p = new Pen(Tone(Rgb(56, 44, 60)), Math.Max(1, 4 * k))) g.DrawArc(p, ox + (fx - 15) * k, oy + (fy - 9) * k, 30 * k, 26 * k, 20, 140);
        }
        string[] names = { Language.T("Regar el cactus", "Water the cactus"), Language.T("Contestar correos", "Answer the emails"), Language.T("Ordenar el caj\u00F3n", "Tidy the drawer"), Language.T("Llamar al dentista", "Call the dentist") };
        Color[] marks = { Rgb(240, 128, 128), Rgb(246, 182, 84), Rgb(98, 190, 140), Rgb(120, 150, 240) };
        for (int i = 0; i < 4; i++)
        {
            float y = 134 + i * 112, x = 34;
            if (!pretty) { Label("- " + names[i], x, y + 20, 26, Rgb(110, 110, 110), 0, settings.Bold); continue; }
            bool gone = false;
            if (stage == 4) // they stand up and leave
            {
                float age = since - 0.3f - i * 0.55f;
                if (age > 0) { x += 60 * age + 420 * age * age; y -= Math.Abs(Sin(age * 16)) * 10; }
                gone = x > (page.Right - ox) / k + 20;
                if (age > -0.4f && !gone)
                    for (int leg = 0; leg < 2; leg++)
                    {
                        float step = age > 0 ? 16 * Sin(age * 18 + leg * Math.PI) : 0, lx = x + 180 + leg * 230;
                        Stroke(lx, y + 82, lx + step, y + 106, 7, Rgb(70, 78, 130));
                        Stroke(lx + step, y + 106, lx + step + 12, y + 106, 7, Rgb(70, 78, 130));
                    }
            }
            if (gone) continue;
            Round(x, y + 4, 647, 88, 16, Rgb(206, 214, 236));
            Round(x, y, 647, 86, 16, Color.White);
            bool ticked = stage >= 2 && stage < 4 && ((int)(now * 1.2f) + i * 3) % 5 < 3;
            Round(x + 24, y + 23, 40, 40, 10, marks[i]);
            if (!ticked) Round(x + 29, y + 28, 30, 30, 7, Color.White);
            else { Stroke(x + 34, y + 44, x + 41, y + 52, 6, Color.White); Stroke(x + 41, y + 52, x + 54, y + 34, 6, Color.White); }
            Label(names[i], x + 88, y + 31, 26, ticked ? Rgb(160, 168, 190) : Rgb(60, 66, 96), 0, settings.Bold);
        }
        if (stage == 3 && since > 0.4f)
        {
            string[] cheers = { Language.T("\u00A1T\u00FA puedes!", "You can do it!"), Language.T("\u00A1Ya casi!", "Almost there!"), Language.T("\u00A1Qu\u00E9 letra!", "Nice writing!") };
            Bubble(cheers[(int)(since / 2.2f) % 3], 540, 4);
        }
        if (stage == 4 && since > 4)
        {
            Label(Language.T("Nada que hacer.", "Nothing to do."), 357, 300, 34, Rgb(98, 110, 214), 1, true);
            for (int i = 0; i < 3; i++) { float up = (now * 0.5f + i / 3f) % 1; Label("z", 400 + 60 * up + i * 8, 250 - 90 * up, 20 + 14 * up, Rgb(140, 150, 220), 1, true); }
        }
    }

    void Weather()
    {
        bool rain = stage == 0;
        Paper(rain ? Rgb(140, 148, 160) : Rgb(120, 200, 246));
        int[] degrees = { 9, 24, 38, 31, 28 };
        int shownDegrees = stage == 0 ? 9 : (int)(degrees[stage - 1] + (degrees[stage] - degrees[stage - 1]) * Ease(since));
        if (!rain)
        {
            float rise = 110 * (stage == 1 ? 1 - Ease(since / 1.2f) : 0), sx = 540, sy = 140 + rise * 4;
            for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6 + now * 0.4; float len = 104 + 7 * Sin(now * 3 + i); Stroke(sx + 82 * Cos(a), sy + 82 * Sin(a), sx + len * Cos(a), sy + len * Sin(a), 9, Rgb(255, 222, 120)); }
            Oval(sx, sy, 66, 66, Rgb(255, 214, 84));
        }
        // Clouds: over the rain, or leaving.
        for (int i = 0; i < 3; i++)
        {
            float cx = rain ? 270 + i * 175 + 12 * Sin(now * 0.5 + i) : (now * (9 + 4 * i) + i * 300) % 960 - 120, cy = rain ? 190 + i % 2 * 44 : 200 + i * 40;
            Color c = rain ? Rgb(196, 202, 212) : Color.White;
            float z = rain ? 1.15f : 0.5f;
            Oval(cx, cy, 60 * z, 44 * z, c); Oval(cx - 50 * z, cy + 14 * z, 40 * z, 30 * z, c); Oval(cx + 52 * z, cy + 14 * z, 44 * z, 32 * z, c);
        }
        if (rain)
            for (int i = 0; i < 46; i++)
            {
                float fall = (now * 0.9f + i * 0.377f) % 1, x = (i * 97) % 715 - 20 * fall, y = 250 + 380 * fall;
                Stroke(x, y, x - 5, y + 18, 3, Rgb(190, 214, 240));
            }
        Label(shownDegrees + "\u00B0", 34, 40, 72, Color.White, 0, true);
        Label(rain ? Language.T("Lluvia", "Rain") : stage == 2 ? Language.T("Mucho sol", "Very sunny") : Language.T("Sol", "Sunny"), 38, 130, 26, Color.White, 0, settings.Bold);
        if (stage < 2) { if (!rain) { Oval(140, 700, 330, 170, Rgb(126, 196, 116)); Oval(560, 720, 380, 180, Rgb(104, 178, 104)); } return; }
        float beach = stage == 2 ? (1 - Ease(since / 0.8f)) * 200 : 0;
        if (stage >= 3)
        {
            float tide = stage == 3 ? (1 - Ease(since / 1.5f)) * 240 : 0;
            Band(370 + tide, 260, Rgb(58, 150, 206));
            float bob = 5 * Sin(now * 1.8), boat = 250 + 60 * Sin(now * 0.25);
            if (stage == 4) Whale(400, 384, now);
            Poly(Color.White, boat, 292 + bob + tide, boat, 366 + bob + tide, boat + 50, 366 + bob + tide);
            Poly(Rgb(236, 110, 96), boat - 8, 306 + bob + tide, boat - 8, 366 + bob + tide, boat - 38, 366 + bob + tide);
            Poly(Rgb(140, 84, 60), boat - 56, 374 + bob + tide, boat + 62, 374 + bob + tide, boat + 40, 402 + bob + tide, boat - 38, 402 + bob + tide);
            for (int row = 0; row < 3; row++)
                for (int i = -1; i < 9; i++)
                {
                    float x = i * 90 + (now * (18 + 8 * row) + row * 40) % 90, y = 396 + row * 34 + 4 * Sin(now * 2 + i + row) + tide;
                    Oval(x + 45, y, 34, 5, row == 0 ? Rgb(96, 180, 226) : Rgb(80, 168, 218));
                }
        }
        Oval(357, 730 + beach, 700, 236, Rgb(244, 216, 150));
        float px = 170, py = 420 + beach;
        Stroke(px + 26, py - 60, px, py + 148, 8, Rgb(250, 246, 236));
        for (int i = 0; i < 6; i++)
        {
            double a = Math.PI * (1 + i / 6.0) + 0.12, b = a + Math.PI / 6;
            Poly(i % 2 == 0 ? Rgb(236, 96, 100) : Rgb(252, 246, 236), px + 26, py - 62, px + 26 + 128 * Cos(a), py - 20 + 96 * Sin(a), px + 26 + 128 * Cos((a + b) / 2), py - 20 + 104 * Sin((a + b) / 2), px + 26 + 128 * Cos(b), py - 20 + 96 * Sin(b));
        }
        Poly(Rgb(98, 190, 170), px + 60, py + 134, px + 210, py + 122, px + 226, py + 142, px + 72, py + 156);
    }

    void Whale(float x, float y, float time)
    {
        float up = Ease(since / 1.2f), dip = 8 * Sin(time * 1.4);
        y += (1 - up) * 190 + dip;
        Color skin = Rgb(74, 92, 150);
        Oval(x + 100, y, 120, 74, skin);
        float tail = 10 * Sin(time * 3);
        Stroke(x + 205, y + 6, x + 252, y - 40 + tail, 22, skin);
        Oval(x + 238, y - 56 + tail, 26, 12, skin);
        Oval(x + 276, y - 50 + tail, 26, 12, skin);
        Oval(x + 78, y + 34, 84, 34, Rgb(222, 230, 240));
        Oval(x + 24, y - 6, 7, time % 3.3f < 0.14f ? 1 : 8, Rgb(24, 24, 44));
        Oval(x + 40, y + 12, 9, 5, Rgb(240, 150, 170));
        for (int i = 0; i < 8; i++) // the spout
        {
            float t = (time * 1.2f + i / 8f) % 1, side = i % 2 == 0 ? -1 : 1;
            Oval(x + 92 + side * 44 * t, y - 76 - 90 * t + 100 * t * t, 5, 6, Rgb(196, 230, 250));
        }
        if (since > 1.3f) Bubble((int)(since / 3) % 2 == 0 ? Language.T("\u00A1Buenas!", "Hello there!") : Language.T("\u00A1Est\u00E1 buen\u00EDsima!", "The water is lovely!"), x + 70, y - 200 - dip);
    }

    public override void Step()
    {
        tick++;
        if (phase == 2)
        {
            Fade(desktop, 70);
            if (++clock < 14) return;
            SetColors();
            FillDesktop(0, 0, width, height);
            Begin();
            return;
        }
        bool repaint = Cycle();
        for (int i = 0; i < windows.Count; i++)
        {
            var w = windows[i];
            if (!Unfold(w)) continue;
            if (repaint) Repaint(w);
            if (w.Tool == Tool.Preview) { ShowPreview(w); continue; }
            if (w.Tool == Tool.Chat) { ending = !Talk(); ShowChat(w); }
            else if (w.Tool == Tool.Plan) ShowPlan(w);
            else ShowConsole(w);
            Draw(w);
        }
        if (!ending) clock = 0;
        else if (++clock > 200) { phase = 2; clock = 0; }
    }
}
