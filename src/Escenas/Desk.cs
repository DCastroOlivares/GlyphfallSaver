using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;

// A desktop full of windows: code typed in bursts, tools at work beside it and, when all is done, a notice.
public class Desk : Desktop
{
    static readonly Regex Tokens = new Regex(@"//.*|/\*.*?(?:\*/|$)|;;.*|#include|\# .*|""[^""]*(?:""|$)|'[^']*(?:'|$)|`[^`]*(?:`|$)|0x[0-9a-fA-F]+\w*|\b\d[\d.]*|\w+|\s+|.");
    static readonly HashSet<string> Keywords = new HashSet<string>(("static int while if return for const char struct continue void size_t uint8_t uint32_t uint64_t sizeof " +
        "import from def class with as in is not None raise else package type func go range select case chan bool string error nil byte " +
        "section global push pop mov lea xor movzx rol add inc loop cmp je jmp call ret db dq qword " +
        "function let async await of new export throw use pub fn impl mut self u8 u64 usize Result Option Ok Err Some").Split(' '));
    static readonly string[] Secrets = { "LEMON-TREE-0417", "NORTH-LANTERN-22", "QUIET-HARBOUR-9", "PAPER-MOON-3310", "SEVEN-FOXES-58", "COLD-COFFEE-1204", "GLASS-RIVER-77", "LAST-TRAIN-0045" };
    static readonly string[] Jobs = { "signal map", "relay chain", "key table", "vault blocks" };
    static readonly string[] Services = { "22 shell", "25 mail", "53 names", "80 web", "110 post", "143 inbox", "443 web/tls", "3306 store", "5900 screen", "8080 proxy" };
    static readonly string[] Files = { "ledger", "harbour", "minutes", "letters", "payroll", "blueprint", "photos", "recipes", "weather", "keys", "garden", "tides" };

    readonly bool code;
    readonly string[] source;             // paragraphs, when it is not code; null when random
    int program, next, swap;

    // The editor.
    List<int[]> text = new List<int[]>();
    int typing, shown, wrongShown, wait, typedCells, allCells, files;
    bool deleting;
    int[] wrong;
    float budget, burst = 1;
    readonly List<List<int[]>> queue = new List<List<int[]>>();
    readonly List<string> names = new List<string>();
    int[] secrets;
    readonly DateTime night;              // the hour that the traffic shows

    // The notice.
    int[] big, small, bigEnds;
    int bigWidth, bigHeight, bigMargin, bigLetters, smallWidth, smallHeight, boxX, boxY, boxWidth, boxHeight, noticeInk;

    public Desk(int width, int height, Settings s, int size, int seed) : base(width, height, s, size, seed)
    {
        code = s.TextMode == 7;
        source = code ? null : s.Paragraphs();
        next = rnd.Next(1000);
        night = new DateTime(2000, 1, 1, 0, 0, 0).AddMinutes(60 + rnd.Next(240));
        program = rnd.Next(Programs.All.Length);
        SetColors();
        FillDesktop(0, 0, width, height);
        Begin();
    }

    protected override Color[] Palette(Color main)
    {
        return new[] { Color.FromArgb(196, 214, 206), Color.FromArgb(255, 92, 138), Color.FromArgb(240, 200, 96), Color.FromArgb(96, 122, 118), Color.FromArgb(150, 140, 255), Color.FromArgb(72, 210, 255),
                       main, Color.FromArgb(255, 78, 78), Color.FromArgb(78, 106, 101), Color.FromArgb(255, 190, 70), Color.FromArgb(240, 250, 246), Color.FromArgb(52, 70, 68), Color.FromArgb(72, 210, 255) };
    }

    protected override string Name(Tool tool) { return tool == Tool.Memory ? "memory 0x4a00" : tool.ToString().ToLowerInvariant(); }

    // ---- A session: windows, two files to type and the notice ----

    void Begin()
    {
        phase = clock = 0;
        queue.Clear();
        names.Clear();
        windows.Clear();
        Arrange(Math.Max(1, Math.Min(4, settings.Windows)));
        typedCells = allCells = 0;
        for (files = 0; files < 2; files++) Prepare(windows[0].Columns);
        foreach (var file in queue) foreach (var row in file) allCells += row.Length;
        secrets = new int[Jobs.Length];
        for (int i = 0, first = rnd.Next(Secrets.Length); i < secrets.Length; i++) secrets[i] = (first + i * 3) % Secrets.Length;
        OpenFile();
        swap = windows.Count > 1 ? 1 + rnd.Next(windows.Count - 1) : 0;
    }

    void Arrange(int count)
    {
        int margin = Math.Max(3, (int)(Math.Min(width, height) * 0.028f)), gap = Math.Max(2, margin * 4 / 5);
        int across = width - 2 * margin, down = height - 2 * margin, sides = count - 1;
        var tools = new List<Tool> { Tool.Sweep, Tool.Traffic, Tool.Memory, Tool.Signal, Tool.Unpack };
        var chosen = new List<Tool>();
        if (sides > 0) chosen.Add(Tool.Unlock);
        while (chosen.Count < sides)
        {
            int pick = rnd.Next(tools.Count);
            chosen.Insert(rnd.Next(chosen.Count + 1), tools[pick]);
            tools.RemoveAt(pick);
        }
        bool swapped = rnd.Next(2) == 0;
        if (sides == 0) { Open(Tool.Editor, margin, margin, across, down, 0); return; }
        if (width > height * 11 / 10)
        {
            int main = (int)(across * (0.54 + rnd.NextDouble() * 0.09)), rest = across - main - gap;
            Open(Tool.Editor, swapped ? margin + rest + gap : margin, margin, main, down, 0);
            var share = new double[sides];
            double total = 0;
            for (int i = 0; i < sides; i++) total += share[i] = chosen[i] == Tool.Unlock ? 1 : 1.1 + rnd.NextDouble() * 0.6;
            for (int i = 0, y = margin, free = down - gap * (sides - 1); i < sides; i++)
            {
                int tall = i == sides - 1 ? margin + down - y : (int)(free * share[i] / total);
                Open(chosen[i], swapped ? margin : margin + main + gap, y, rest, tall, 10 + 9 * i);
                y += tall + gap;
            }
            return;
        }
        // On a tall screen the tools go above or below: two of them share a row.
        int top = (int)(down * (sides == 1 ? 0.6 : 0.52)), other = down - top - gap, from = swapped ? margin : margin + top + gap;
        Open(Tool.Editor, margin, swapped ? margin + other + gap : margin, across, top, 0);
        if (sides == 3) { chosen.Remove(Tool.Unlock); chosen.Add(Tool.Unlock); }
        int first = sides == 3 ? (other - gap) * 45 / 100 : other, half = (across - gap) / 2;
        for (int i = 0; i < sides; i++)
        {
            if (i == 2) Open(chosen[i], margin, from + first + gap, across, other - first - gap, 28);
            else Open(chosen[i], margin + i * (half + gap), from, sides == 1 ? across : half, first, 10 + 9 * i);
        }
    }

    // ---- What the editor types ----

    // Prepares the next file, cut to the columns of the window.
    void Prepare(int columns)
    {
        var file = new List<int[]>();
        columns = Math.Max(4, columns - Gutter(columns) - 1);
        if (code)
        {
            string[] rows = Programs.All[program++ % Programs.All.Length].Split('\n');
            names.Add(rows[0]);
            for (int i = 1; i < rows.Length; i++) file.Add(Colored(rows[i], file.Count));
        }
        else
        {
            names.Add(Language.T("notas.txt", "notes.txt"));
            while (file.Count < 30)
            {
                string paragraph = source == null ? RandomText(rnd, characters) : source[next++ % source.Length];
                bool heading = source != null && paragraph.StartsWith(">");
                if (heading) { if (file.Count > 0) file.Add(new int[0]); paragraph = paragraph.Substring(1); }
                if (settings.TextMode == 3 || settings.TextMode == 5) paragraph = Reports.Fill(paragraph, rnd);
                var row = new List<int>();
                foreach (string word in paragraph.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                {
                    string ready = source == null ? word : Shown(word);
                    if (row.Count > 0 && row.Count + 1 + ready.Length > columns) { file.Add(row.ToArray()); row.Clear(); }
                    if (row.Count > 0) row.Add(' ');
                    foreach (char c in ready) row.Add(Ink(c, heading ? Good : Plain, file.Count * 97 + row.Count));
                    if (file.Count >= 60) break;
                }
                file.Add(row.ToArray()); // empty when nothing can be transcribed
            }
        }
        queue.Add(file);
    }

    int[] Colored(string row, int number)
    {
        var cells = new List<int>();
        var tokens = Tokens.Matches(row);
        for (int i = 0; i < tokens.Count; i++)
        {
            string token = tokens[i].Value;
            char c = token[0], after = i + 1 < tokens.Count ? tokens[i + 1].Value[0] : ' ';
            bool comment = token.StartsWith("//") || token.StartsWith("/*") || token.StartsWith(";;") || token.StartsWith("# ");
            int kind = comment ? Comment : c == '#' || Keywords.Contains(token) ? Keyword : c == '"' || c == '\'' || c == '`' ? Quote
                : char.IsDigit(c) || (token.Length > 2 && token == token.ToUpperInvariant() && char.IsLetter(c)) ? Number
                : char.IsLetter(c) && after == '(' ? Call : Plain;
            Add(cells, token, kind, number);
        }
        return cells.ToArray();
    }

    static int Gutter(int columns) { return columns < 34 ? 0 : 5; }

    void OpenFile()
    {
        text = queue[0];
        windows[0].Title = names[0];
        queue.RemoveAt(0);
        names.RemoveAt(0);
        typing = shown = wrongShown = 0;
        wrong = null;
        deleting = false;
        wait = 8;
        if (windows[0].Age >= Opening) DrawFrame(windows[0]);
    }

    // False when everything is written.
    bool Type()
    {
        if (wait > 0) { wait--; return true; }
        for (budget += 3.4f * rate * burst; budget >= 1; budget--)
        {
            if (typing >= text.Count)
            {
                if (queue.Count == 0) return false;
                OpenFile();
                wait = Pause(16);
                if (swap > 0) // one of the tools gives way to another
                {
                    var unused = new List<Tool> { Tool.Sweep, Tool.Traffic, Tool.Memory, Tool.Signal, Tool.Unpack };
                    foreach (var w in windows) unused.Remove(w.Tool);
                    if (windows[swap].Tool != Tool.Unlock) Assign(windows[swap], unused[rnd.Next(unused.Count)], 0);
                }
                return true;
            }
            int[] row = text[typing];
            if (wrong != null) // a slip of the finger: noticed after a moment and deleted
            {
                if (!deleting)
                {
                    if (++wrongShown < wrong.Length) continue;
                    deleting = true;
                    wait = Pause(5);
                    return true;
                }
                if (--wrongShown == 0) { wrong = null; deleting = false; }
                budget -= 2;
                continue;
            }
            while (shown < row.Length && (row[shown] & 0xFFFF) == ' ' && (shown == 0 || (row[shown - 1] & 0xFFFF) == ' ')) { shown++; typedCells++; } // indentation
            if (shown < row.Length)
            {
                if (char.IsLetter((char)(row[shown] & 0xFFFF)) && shown + 3 < row.Length && rnd.Next(110) == 0)
                {
                    wrong = new[] { row[shown + 1], row[shown], row[shown + 2] };
                    wrongShown = 0;
                    continue;
                }
                shown++;
                typedCells++;
                if (rnd.Next(14) == 0) burst = 0.55f + (float)rnd.NextDouble() * 1.1f;
                continue;
            }
            typing++;
            shown = 0;
            wait = Pause(row.Length == 0 ? 6 : rnd.Next(10) < 3 ? 1 + rnd.Next(10) : 1);
            return true;
        }
        return true;
    }

    void ShowEditor(Window w)
    {
        Array.Clear(w.Cells, 0, w.Cells.Length);
        int gutter = Gutter(w.Columns), current = Math.Min(typing, text.Count - 1), first = Math.Max(0, current - w.Rows + Math.Min(2, w.Rows));
        bool blink = wait > 8 || phase > 0;
        for (int r = 0; r < w.Rows && first + r <= current; r++)
        {
            int index = first + r, at = r * w.Columns, count = index < typing ? text[index].Length : shown;
            if (gutter > 0)
            {
                string number = (index + 1).ToString().PadLeft(3);
                for (int i = 0; i < 3; i++) if (number[i] != ' ') Put(w, at + i, number[i] | (index == current ? Plain : Faint) << 16);
            }
            int room = w.Columns - gutter;
            for (int i = 0; i < Math.Min(count, room); i++) Put(w, at + gutter + i, text[index][i]);
            if (index != current) continue;
            if (wrong != null) for (int i = 0; i < wrongShown && count < room; i++) Put(w, at + gutter + count++, wrong[i]);
            if (count < room && !(blink && tick / 14 % 2 == 0)) w.Cells[at + gutter + count] = Block | Good << 16;
        }
        Array.Clear(w.Backs, 0, w.Backs.Length);
        w.Backs[current - first] = 1;
    }

    // ---- What the tools show ----

    float Progress { get { return allCells == 0 ? 1 : (float)typedCells / allCells; } }

    void Work(Window w)
    {
        if (w.Tool == Tool.Unlock) { ShowUnlock(w); return; }
        if (w.Tool == Tool.Signal) { ShowSignal(w); return; }
        bool changed = false;
        while (w.Next <= 0)
        {
            var row = new List<int>();
            w.Next += Math.Max(1, (int)(Report(w, row) / rate));
            w.Log.Add(row.ToArray());
            w.Logged++;
            if (w.Log.Count > w.Rows) w.Log.RemoveAt(0);
            changed = true;
        }
        w.Next--;
        if (!changed) return;
        Array.Clear(w.Cells, 0, w.Cells.Length);
        for (int r = 0; r < w.Log.Count; r++)
            for (int i = 0; i < Math.Min(w.Columns, w.Log[r].Length); i++) Put(w, r * w.Columns + i, w.Log[r][i]);
    }

    // Writes one line and returns the ticks until the next one. The addresses are the ones reserved for documentation.
    float Report(Window w, List<int> row)
    {
        int n = w.Logged;
        if (w.Tool == Tool.Sweep)
        {
            int step = n % 9;
            if (step == 0) { Add(row, "$ ", Good, n); Add(row, "sweep --quiet " + Address(), Bright, n); return 13; }
            if (step == 7) { Add(row, rnd.Next(12, 280) + " ms, 1 host up", Comment, n); return 14; }
            if (step == 8) return 4;
            string[] service = Services[(n / 9 * 7 + step * 3) % Services.Length].Split(' ');
            int state = rnd.Next(4);
            Add(row, (service[0] + "/tcp").PadLeft(8) + "  ", Plain, n);
            Add(row, (state < 2 ? "open" : state == 2 ? "closed" : "filtered").PadRight(10), state < 2 ? Good : state == 2 ? Dim : Warn, n);
            Add(row, service[1], Dim, n);
            return 2 + rnd.Next(7);
        }
        if (w.Tool == Tool.Traffic)
        {
            var time = night.AddMilliseconds(tick * 33);
            Add(row, (w.Columns < 34 ? time.ToString("ss.fff") : time.ToString("HH:mm:ss.fff")) + " ", Dim, n);
            int kind = rnd.Next(20);
            if (kind < 11) { Add(row, Address().PadRight(16), Call, n); Add(row, "-> ", Dim, n); Add(row, rnd.Next(40, 9000).ToString().PadLeft(5) + " B", Plain, n); }
            else if (kind < 15) { Add(row, "relay " + rnd.Next(1, 25).ToString("00") + " ", Plain, n); Add(row, "handshake ok", Good, n); }
            else if (kind < 19) Add(row, "key " + Hex(16), Number, n);
            else Add(row, "trace detected, rerouting", Bad, n);
            return 1 + rnd.Next(rnd.Next(3) == 0 ? 16 : 5);
        }
        if (w.Tool == Tool.Unpack)
        {
            if (n % 12 == 0) { Add(row, "$ ", Good, n); Add(row, "unpack vault-" + rnd.Next(10, 99) + ".tar", Bright, n); return 15; }
            string[] kinds = { "txt", "csv", "dat", "img", "map" };
            string name = Files[rnd.Next(Files.Length)] + "-" + rnd.Next(1000, 9999) + "." + kinds[rnd.Next(kinds.Length)];
            int size = Math.Max(0, Math.Min(56, w.Columns) - 13 - name.Length);
            Add(row, name + " ", Plain, n);
            for (int i = 0; i < size; i++) row.Add(Ink('.', Faint, n * 97 + row.Count));
            Add(row, rnd.Next(4, 990).ToString().PadLeft(4) + " KB  ", Dim, n);
            bool locked = rnd.Next(9) == 0;
            Add(row, locked ? "locked" : "ok", locked ? Warn : Good, n);
            return 3 + rnd.Next(8);
        }
        // Memory: as many bytes as fit, with the same bytes as letters.
        int count = Math.Max(1, Math.Min(24, (w.Columns - 8) / 4));
        var letters = new List<int>();
        Add(row, (0x4a00 + n * count & 0xFFFFFF).ToString("x6") + "  ", Dim, n);
        for (int i = 0; i < count; i++)
        {
            int value = rnd.Next(256);
            Add(row, value.ToString("x2") + " ", value % 23 == 0 ? Warn : value > 60 ? Plain : Dim, n);
            letters.Add(Ink(settings.TextMode == 0 || settings.CharSet == 3 ? characters[value % characters.Length] : value >= 33 && value < 127 ? (char)value : '.', Good, n * 97 + i));
        }
        row.AddRange(letters);
        return 3.3f;
    }

    string Address()
    {
        string[] nets = { "192.0.2.", "198.51.100.", "203.0.113." };
        return nets[rnd.Next(3)] + rnd.Next(2, 255);
    }

    string Hex(int length)
    {
        var digits = new StringBuilder();
        while (digits.Length < length) digits.Append("0123456789abcdef"[rnd.Next(16)]);
        return digits.ToString();
    }

    // A pass phrase guessed letter by letter and the progress of the work, which ends along with the code.
    void ShowUnlock(Window w)
    {
        if (tick % 2 != 0) return;
        Array.Clear(w.Cells, 0, w.Cells.Length);
        float done = Progress;
        int count = Jobs.Length, now = Math.Min(count - 1, (int)(done * count));
        string secret = Secrets[secrets[now]];
        int known = (int)((done * count - now) / 0.8f * secret.Length + 0.2f);
        var row = new List<int>();
        if (w.Columns > secret.Length + 14) Add(row, "passphrase  ", Dim, 0);
        for (int i = 0; i < secret.Length; i++)
        {
            bool right = i < known || secret[i] == '-';
            char c = right ? secret[i] : "ABCDEFGHJKLMNPQRSTUVWXYZ0123456789%&"[rnd.Next(36)];
            Add(row, c.ToString(), right ? Good : Number, i);
        }
        if (known >= secret.Length) Add(row, "  match", Warn, 1);
        int gap = w.Rows > count + 1 ? 2 : 1, top = Math.Max(0, (w.Rows - gap - count) / 2), bar = w.Columns - 20;
        PutRow(w, top, row);
        for (int i = 0; i < count && top + gap + i < w.Rows; i++)
        {
            // Each job starts before the previous one ends.
            float part = Math.Max(0, Math.Min(1, (done - i * 0.21f) / 0.34f));
            row.Clear();
            Add(row, Jobs[i].PadRight(14), part > 0 ? Plain : Dim, 2 + i);
            while (row.Count < 14) row.Add(' ');
            if (bar >= 4)
            {
                for (int n = 0; n < bar; n++) row.Add((n < part * bar ? Full : Empty) | (n < part * bar ? part >= 1 ? Good : Busy : Faint) << 16);
                row.Add(' ');
            }
            Add(row, part >= 1 ? " done" : ((int)(part * 100) + "%").PadLeft(5), part >= 1 ? Good : Plain, 6 + i);
            PutRow(w, top + gap + i, row);
        }
    }

    // A signal that never stops: one column of light for each instant.
    void ShowSignal(Window w)
    {
        if (w.Next-- > 0) return;
        w.Next = Math.Max(0, (int)(2 / rate) - 1);
        do
        {
            float t = w.Logged++ * 0.13f;
            float level = 0.42f + 0.22f * (float)Math.Sin(t) + 0.13f * (float)Math.Sin(t * 2.7) + 0.2f * (float)(rnd.NextDouble() - 0.5) + (rnd.Next(30) == 0 ? 0.35f : 0);
            w.Wave.Add(Math.Max(0.04f, Math.Min(1, level)));
        }
        while (w.Wave.Count < w.Columns / 3);
        while (w.Wave.Count > w.Columns) w.Wave.RemoveAt(0);
        Array.Clear(w.Cells, 0, w.Cells.Length);
        for (int c = 0; c < w.Wave.Count; c++)
        {
            int tall = (int)(w.Wave[c] * w.Rows * 8);
            for (int r = w.Rows - 1, up = 0; r >= 0 && tall > 0; r--, up++, tall -= 8)
            {
                float at = (up + 0.5f) / w.Rows;
                int kind = at > 0.85f ? Bad : at > 0.65f ? Warn : Good;
                w.Cells[r * w.Columns + c] = (Bar + Math.Min(8, tall)) | (settings.ColorMode == 2 ? Rainbow + up * Hues / w.Rows : kind) << 16;
            }
        }
    }

    void PutRow(Window w, int row, List<int> cells)
    {
        for (int i = 0; i < Math.Min(w.Columns, cells.Count); i++) Put(w, row * w.Columns + i, cells[i]);
    }

    // ---- The notice ----

    void Announce()
    {
        phase = 1;
        clock = 0;
        bool caught = rnd.Next(5) == 0;
        noticeInk = ink[caught ? Bad : Good];
        string head = caught ? Language.T("RASTRO DETECTADO", "TRACE DETECTED") : Language.T("ACCESO CONCEDIDO", "ACCESS GRANTED");
        string below = Reports.Fill(caught ? Language.T("conexi\u00F3n cortada en ## ms - aqu\u00ED no ha pasado nada", "connection cut in ## ms - nothing happened here")
            : Language.T("canal abierto en # saltos - sesi\u00F3n #### - sin rastro", "channel open in # hops - session #### - no trace left"), rnd);
        head = Shown(head);
        below = Shown(below);
        int size = Math.Max(5, (int)(letter[0] * 2.8f)), most = width * 7 / 10;
        int wide = Fonts.LetterEnds(face, head, size, true, settings.Italic)[head.Length - 1];
        if (wide > most) size = Math.Max(5, size * most / wide);
        bigEnds = Fonts.LetterEnds(face, head, size, true, settings.Italic);
        wide = bigEnds[bigEnds.Length - 1];
        int less = letter[0], under = Fonts.LetterEnds(face, below, less, settings.Bold, settings.Italic)[below.Length - 1];
        if (under > most) { less = Math.Max(4, less * most / under); under = Fonts.LetterEnds(face, below, less, settings.Bold, settings.Italic)[below.Length - 1]; }
        bigMargin = size / 2;
        bigLetters = head.Length;
        bigWidth = wide + 2 * bigMargin;
        bigHeight = size * 2;
        big = Fonts.Raster(face, head, size, true, settings.Italic, bigWidth, bigHeight, bigMargin);
        var glow = (int[])big.Clone();
        Fonts.BlurAll(glow, bigWidth, bigHeight, Math.Max(1, size / 7));
        for (int i = 0; i < big.Length; i++) big[i] = Math.Max(big[i], glow[i] * 45 / 100);
        smallWidth = under + less;
        smallHeight = less * 2;
        small = Fonts.Raster(face, below, less, settings.Bold, settings.Italic, smallWidth, smallHeight, less / 2);
        boxWidth = Math.Min(width, Math.Max(bigWidth, smallWidth) + letter[0] * 4);
        boxHeight = Math.Min(height, bigHeight + smallHeight + letter[0]);
        boxX = (width - boxWidth) / 2;
        boxY = (height - boxHeight) / 2;
    }

    void ShowNotice()
    {
        clock++;
        if (clock <= Dimming) { Fade(desktop, 34); return; }
        int age = clock - Dimming;
        if (age > 70) return; // nothing else moves
        float open = Math.Min(1, age / 6f);
        int high = Math.Max(1, (int)(boxHeight * open)), y = (height - high) / 2, inside = Mix(desktop, noticeInk, 24);
        Fill(boxX, y, boxWidth, high, inside);
        Outline(boxX, y, boxWidth, high, noticeInk, Math.Max(1, line * 2));
        if (open < 1) return;
        int letters = Math.Min(bigLetters, age - 6);
        bool dark = letters == bigLetters && age < 44 && age / 4 % 2 == 1; // blinks before it settles
        int reveal = letters == bigLetters ? bigWidth : bigMargin + (letters == 0 ? 0 : bigEnds[letters - 1]);
        if (!dark) Stamp(big, bigWidth, bigHeight, (width - bigWidth) / 2, boxY + letter[0] / 3, noticeInk, reveal);
        if (age > 28) Stamp(small, smallWidth, smallHeight, (width - smallWidth) / 2, boxY + bigHeight + letter[0] / 6, ink[Plain], smallWidth * (age - 28) / 40);
    }

    void Stamp(int[] mask, int wide, int high, int x, int y, int color, int reveal)
    {
        for (int row = Math.Max(0, -y); row < high && y + row < height; row++)
            for (int i = Math.Max(0, -x); i < Math.Min(wide, reveal) && x + i < width; i++)
                if (mask[row * wide + i] != 0) pixels[(y + row) * width + x + i] = Mix(pixels[(y + row) * width + x + i], color, mask[row * wide + i]);
    }

    public override void Step()
    {
        tick++;
        if (phase == 1)
        {
            ShowNotice();
            if (clock > 170) { phase = 2; clock = 0; }
            return;
        }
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
        bool busy = true;
        for (int i = 0; i < windows.Count; i++)
        {
            var w = windows[i];
            if (!Unfold(w)) continue;
            if (repaint) Repaint(w);
            if (i == 0) { busy = Type(); ShowEditor(w); }
            else Work(w);
            Draw(w);
        }
        if (busy) clock = 0;
        else if (++clock > 24) Announce();
    }
}
