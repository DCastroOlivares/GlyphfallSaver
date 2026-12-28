using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Windows.Forms;

class SettingsForm : Form
{
    const int OwnLength = 4000;
    const string Project = "https://github.com/DCastroOlivares/GlyphfallSaver";
    readonly Panel options = new Panel { Location = new Point(0, 194), Size = new Size(360, 446) };

    public SettingsForm()
    {
        var s = Settings.Load();
        Text = "GlyphfallSaver";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(820, 714);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        // The presets and "Personalizado", which shows the detailed options below.
        var classic = Radio(Language.T("C\u00F3digo cl\u00E1sico", "Classic code"), 8, !s.Advanced && s.Preset == 0);
        var elven = Radio(Language.T("Grabado \u00E9lfico", "Elvish engraving"), 28, !s.Advanced && s.Preset == 1);
        var holo = Radio(Language.T("Holograma", "Hologram"), 48, !s.Advanced && s.Preset == 2);
        var stone = Radio(Language.T("Runas de piedra", "Stone runes"), 68, !s.Advanced && s.Preset == 3);
        var tube = Radio(Language.T("Terminal retro", "Retro terminal"), 88, !s.Advanced && s.Preset == 4);
        var hacker = Radio("Hacker", 108, !s.Advanced && s.Preset == 5);
        var vibe = Radio("Vibe coding", 128, !s.Advanced && s.Preset == 6);
        var chronicle = Radio(Language.T("Cr\u00F3nica estelar", "Star chronicle"), 148, !s.Advanced && s.Preset == 7);
        var own = Radio(Language.T("Personalizado", "Custom"), 168, s.Advanced);

        // Below the list: what the chosen preset looks like and who made its font.
        var presetNote = new LinkLabel { Location = new Point(34, 196), Size = new Size(326, 36), ForeColor = SystemColors.GrayText };
        Controls.Add(presetNote);
        var elvenFont = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 26), Width = 206 };
        elvenFont.Items.AddRange(new object[] { Language.T("Letra: Alcarin", "Lettering: Alcarin"), Language.T("Letra: Artano (caligr\u00E1fica)", "Lettering: Artano (calligraphic)") });
        elvenFont.SelectedIndex = s.ElvishFont;
        Controls.Add(elvenFont);
        var variant = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 146), Width = 206 };
        variant.Items.AddRange(new object[] { Language.T("Cinematogr\u00E1fica", "Cinematic"), Language.T("Gal\u00E1ctica (Aurebesh)", "Galactic (Aurebesh)") });
        variant.SelectedIndex = s.ChronicleFont;
        Controls.Add(variant);
        // The chronicle also lets its text be chosen here.
        var storyLabel = new Label { Text = Language.T("Texto", "Text"), Location = new Point(34, 276), AutoSize = true };
        var story = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(100, 272), Width = 256 };
        var storyText = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, MaxLength = OwnLength, Location = new Point(34, 304), Size = new Size(322, 150) };
        var storyHelp = new Label { Text = Language.T("Cada l\u00EDnea es un p\u00E1rrafo. Empieza los t\u00EDtulos con >", "Each line is a paragraph. Start titles with >"), ForeColor = SystemColors.GrayText, Location = new Point(34, 458), AutoSize = true };
        Controls.AddRange(new Control[] { storyLabel, story, storyText, storyHelp });
        var presetGet = SmallButton(Language.T("Descargar", "Download"), 34, 238, 100);
        var presetAdd = SmallButton(Language.T("A\u00F1adir archivo...", "Add file..."), 140, 238, 120);

        var speed = Slider(Language.T("Velocidad", "Speed"), 0, 1, 10, s.Speed);
        var densityLabel = AddLabel("", 32); // the stars, in the chronicle
        var density = Slider(null, 28, 1, 10, s.Density);
        var size = Slider(Language.T("Tama\u00F1o de letra", "Letter size"), 56, 10, 40, s.Size);
        var direction = Choice(Language.T("Direcci\u00F3n", "Direction"), 88, s.Direction, Language.T("Hacia abajo", "Down"), Language.T("Hacia arriba", "Up"), Language.T("Hacia la derecha", "Right"), Language.T("Hacia la izquierda", "Left"));
        var effect = Choice(Language.T("Estilo", "Style"), 116, s.Effect, Language.T("Lluvia: golpe y estela", "Rain: bright head and trail"), Language.T("Grabado: surge y se desvanece", "Engraving: fades in and out"), Language.T("Fuego: se traza con brasas", "Fire: traced with embers"), Language.T("Holograma: ambiente luminoso", "Hologram: lit backdrop"), Language.T("Holograma: fondo plano", "Hologram: plain background"), Language.T("Runas: talladas en piedra", "Runes: carved in stone"), Language.T("Terminal: monitor antiguo", "Terminal: old monitor"), Language.T("Hacker: ventanas de c\u00F3digo", "Hacker: code windows"), Language.T("Vibe coding: asistente", "Vibe coding: assistant"), Language.T("Cr\u00F3nica: texto entre estrellas", "Chronicle: text among stars"));
        var lettersLabel = AddLabel(Language.T("Letras", "Spacing"), 144);
        var letters = Choice(null, 144, s.Joined ? 1 : 0, Language.T("En cuadr\u00EDcula", "On a grid"), Language.T("Unidas, como escritura", "Joined, like handwriting"));
        // The terminal does not use the spacing, so its own option takes that place.
        var curved = new CheckBox { Text = Language.T("Pantalla curvada", "Curved screen"), Checked = s.Curved, AutoSize = true, Location = new Point(135, 143) };
        options.Controls.Add(curved);
        // Nor do the desktops with windows.
        var windowsLabel = AddLabel(Language.T("Ventanas", "Windows"), 144);
        var windows = Choice(null, 144, s.Windows - 1, "1", "2", "3", "4");
        windows.Width = 50;
        var varied = new CheckBox { Text = Language.T("Colores variados", "Varied colors"), Checked = s.VariedColors, AutoSize = true, Location = new Point(200, 143) };
        options.Controls.Add(varied);
        var tiltLabel = AddLabel(Language.T("Inclinaci\u00F3n", "Tilt"), 144);
        var tilt = Slider(null, 140, 1, 10, s.Tilt);
        tilt.Width = 130;
        var nebula = new CheckBox { Text = Language.T("Nebulosa", "Nebula"), Checked = s.Nebula, AutoSize = true, Location = new Point(262, 143) };
        options.Controls.Add(nebula);
        var mode = Choice(Language.T("Modo de color", "Color mode"), 172, s.ColorMode, Language.T("Un color fijo", "Single color"), Language.T("Cambiante (todo a la vez)", "Cycling (all together)"), Language.T("Arco\u00EDris (cada letra)", "Rainbow (each letter)"));

        var colorLabel = AddLabel("Color", 202);
        var color = Swatch(s.Color, 198);
        mode.SelectedIndexChanged += delegate { color.Visible = colorLabel.Visible = mode.SelectedIndex == 0; };
        color.Visible = colorLabel.Visible = s.ColorMode == 0;
        AddLabel(Language.T("Fondo", "Back"), 202).Left = 225;
        var back = Swatch(s.Background, 198);
        back.Left = 270;
        back.Width = color.Width = 75;

        // In the order of the list; the last one is any other font.
        string[] styles = { "", Settings.Elvish, Settings.Calligraphic, Settings.Aurebesh, Settings.Runes, Settings.Terminal, Settings.Code, Settings.News };
        int chosen = Array.IndexOf(styles, s.FontName);
        var style = Choice(Language.T("Fuente", "Font"), 234, chosen < 0 ? styles.Length : chosen,
                           Language.T("Cl\u00E1sica", "Classic"), Language.T("\u00C9lfica (Alcarin)", "Elvish (Alcarin)"), Language.T("\u00C9lfica (Artano)", "Elvish (Artano)"), Language.T("Holograma (Aurebesh)", "Hologram (Aurebesh)"), Language.T("Piedra (runas)", "Stone (runes)"), Language.T("Terminal (VT323)", "Terminal (VT323)"), Language.T("C\u00F3digo (JetBrains Mono)", "Code (JetBrains Mono)"), Language.T("Cr\u00F3nica (News Cycle)", "Chronicle (News Cycle)"), Language.T("Personalizada", "Custom"));
        var systemLabel = AddLabel(Language.T("Fuente del sistema", "System font"), 264);
        var fonts = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(135, 260), Width = 175, DropDownWidth = 260 };
        foreach (string family in Fonts.Families()) fonts.Items.Add(family);
        string current = s.FontName != "" && !s.FontName.StartsWith("@") ? s.FontName : Settings.DefaultFont;
        if (!fonts.Items.Contains(current)) fonts.Items.Add(current);
        fonts.SelectedItem = current;
        options.Controls.Add(fonts);
        var browse = new Button { Text = "...", Location = new Point(315, 259), Size = new Size(30, 25) };
        new ToolTip().SetToolTip(browse, Language.T("Usar un archivo .ttf u .otf", "Use a .ttf or .otf file"));
        browse.Click += delegate
        {
            using (var dialog = new OpenFileDialog { Filter = Language.T("Fuentes (*.ttf;*.otf)|*.ttf;*.otf", "Fonts (*.ttf;*.otf)|*.ttf;*.otf") })
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (!fonts.Items.Contains(dialog.FileName)) fonts.Items.Add(dialog.FileName);
                    fonts.SelectedItem = dialog.FileName;
                }
        };
        options.Controls.Add(browse);
        var hint = new LinkLabel { Location = new Point(135, 257), Size = new Size(220, 36), ForeColor = SystemColors.GrayText };
        options.Controls.Add(hint);
        var download = new Button { Text = Language.T("Descargar", "Download"), Location = new Point(135, 292), Size = new Size(90, 26) };
        var addFile = new Button { Text = Language.T("A\u00F1adir archivo...", "Add file..."), Location = new Point(230, 292), Size = new Size(115, 26) };
        options.Controls.Add(download);
        options.Controls.Add(addFile);

        var textMode = Choice(Language.T("Texto", "Text"), 328, s.TextMode, Language.T("Aleatorio", "Random"), Language.T("Relato \u00E9lfico", "Elvish tale"), Language.T("Texto propio", "Your own text"), Language.T("Informes del holograma", "Hologram reports"), Language.T("Versos de las runas", "Verses of the runes"), Language.T("Registros del terminal", "Terminal logs"), "Lorem ipsum", Language.T("Programas del hacker", "Hacker programs"), Language.T("Charlas con el asistente", "Chats with the assistant"), Language.T("Cr\u00F3nicas estelares", "Star chronicles"));
        int[] stories = { 9, 6, 2, 1, 3, 4, 5, 7, 8, 0 }; // the same texts, the most fitting first
        foreach (int text in stories) story.Items.Add(textMode.Items[text]);
        story.SelectedIndex = Array.IndexOf(stories, s.ChronicleText);
        AddLabel(Language.T("Caracteres", "Characters"), 358);
        var set = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(135, 354), Width = 210 };
        set.Items.AddRange(new object[] { Language.T("Los de la fuente", "From the font"), Language.T("Binario", "Binary"), Language.T("Letras y n\u00FAmeros", "Letters and numbers"), Language.T("Personalizados", "Custom") });
        set.SelectedIndex = s.CharSet;
        options.Controls.Add(set);
        // One box for both: the custom characters, or the user's own text.
        var customLabel = AddLabel(Language.T("Personalizados", "Custom"), 388);
        var custom = new TextBox { Multiline = true, WordWrap = false, Location = new Point(135, 384), Size = new Size(210, 23) }; // keeps the paragraphs of the own text
        options.Controls.Add(custom);
        string ownChars = s.CustomChars, ownText = s.OwnText;
        bool filling = false;
        Action fillBox = delegate
        {
            bool own2 = textMode.SelectedIndex == 2;
            filling = true;
            set.Enabled = textMode.SelectedIndex == 0;
            custom.Enabled = own2 || (set.Enabled && set.SelectedIndex == 3);
            customLabel.Text = own2 ? Language.T("Tu texto", "Your text") : Language.T("Personalizados", "Custom");
            custom.MaxLength = own2 ? OwnLength : 100;
            custom.Text = own2 ? ownText : ownChars;
            storyText.Text = ownText.Replace("\r", "").Replace("\n", "\r\n");
            filling = false;
        };
        custom.TextChanged += delegate
        {
            if (filling) return;
            if (textMode.SelectedIndex == 2) ownText = custom.Text; else ownChars = custom.Text;
        };
        storyText.TextChanged += delegate { if (!filling) ownText = storyText.Text; };
        fillBox();
        set.SelectedIndexChanged += delegate { fillBox(); };
        textMode.SelectedIndexChanged += delegate { fillBox(); };
        AddLabel(Language.T("Estilo de letra", "Letter style"), 418);
        var bold = new CheckBox { Text = Language.T("Negrita", "Bold"), Checked = s.Bold, AutoSize = true, Location = new Point(135, 416) };
        var italic = new CheckBox { Text = Language.T("Cursiva", "Italic"), Checked = s.Italic, AutoSize = true, Location = new Point(230, 416) };
        options.Controls.Add(bold);
        options.Controls.Add(italic);
        Controls.Add(options);
        // The hologram, the stone, the terminal and the desktop always write in lines, from top to bottom.
        EventHandler limits = delegate
        {
            direction.Enabled = effect.SelectedIndex < 3;
            letters.Enabled = direction.Enabled && direction.SelectedIndex >= 2;
            curved.Visible = effect.SelectedIndex == 6;
            windows.Visible = windowsLabel.Visible = varied.Visible = effect.SelectedIndex == 7 || effect.SelectedIndex == 8;
            letters.Visible = lettersLabel.Visible = effect.SelectedIndex < 6;
            tilt.Visible = tiltLabel.Visible = nebula.Visible = effect.SelectedIndex == 9;
            densityLabel.Text = effect.SelectedIndex == 9 ? Language.T("Estrellas", "Stars") : Language.T("Densidad", "Density");
        };
        limits(null, EventArgs.Empty);
        direction.SelectedIndexChanged += limits;
        effect.SelectedIndexChanged += limits;

        var monitors = new CheckBox { Text = Language.T("Mostrar en todos los monitores", "Show on all monitors"), Checked = s.AllMonitors, AutoSize = true, Location = new Point(15, 654) };
        Controls.Add(monitors);
        var preview = new PreviewPanel { Location = new Point(365, 15), Size = new Size(440, 620) };
        Controls.Add(preview);
        var full = new Button { Text = Language.T("Ver a pantalla completa", "View full screen"), Location = new Point(365, 650), Size = new Size(170, 27) };
        Controls.Add(full);
        var ok = new Button { Text = Language.T("Aceptar", "OK"), Location = new Point(635, 650), Size = new Size(80, 27) };
        var cancel = new Button { Text = Language.T("Cancelar", "Cancel"), Location = new Point(725, 650), Size = new Size(80, 27), DialogResult = DialogResult.Cancel };

        // Who made the screen saver, and where to find it.
        var about = new LinkLabel { Location = new Point(12, 686), AutoSize = true, ForeColor = SystemColors.GrayText };
        Credit(about, null, "GlyphfallSaver " + GetType().Assembly.GetName().Version.ToString(3) + Language.T(", de ", ", by ") + "Daniel Castro Olivares. " + Language.T("Proyecto en GitHub", "Project on GitHub"), Language.T("Proyecto en GitHub", "Project on GitHub"));
        about.LinkClicked += delegate { Open(Project); };
        Controls.Add(about);

        // The fonts with an author to credit, in the order of the "Fuente" list.
        string[] names = { Fonts.Film, Fonts.Elvish, Fonts.Artano, Fonts.Aurebesh, Fonts.Runes, Fonts.Terminal, Fonts.Code, Fonts.News };
        string[] authors = { Fonts.FilmAuthor, Fonts.ElvishAuthor, Fonts.ArtanoAuthor, Fonts.AurebeshAuthor, Fonts.RunesAuthor, Fonts.TerminalAuthor, Fonts.CodeAuthor, Fonts.NewsAuthor };
        string[] pages = { Fonts.FilmPage, Fonts.ElvishPage, Fonts.ArtanoPage, Fonts.AurebeshPage, Fonts.RunesPage, Fonts.TerminalPage, Fonts.CodePage, Fonts.NewsPage };
        string[] prefixes = { "MatrixCodeNfi", "AlcarinTengwar", "TengwarArtano", "AurebeshAF", "CalligraphyDragonRunes", "VT323", "JetBrainsMono", "NewsCycle" };
        Func<int, bool> available = font => font == 0 ? Fonts.FilmAvailable : font == 1 ? Fonts.ElvishAvailable
            : font == 2 ? Fonts.ArtanoAvailable : font == 3 ? Fonts.AurebeshAvailable : font == 4 ? Fonts.RunesAvailable : font == 5 ? Fonts.TerminalAvailable : font == 6 ? Fonts.CodeAvailable : Fonts.NewsAvailable;
        Func<int> presetFont = () => elven.Checked ? 1 + elvenFont.SelectedIndex : holo.Checked ? 3 : stone.Checked ? 4 : tube.Checked ? 5 : hacker.Checked || vibe.Checked ? 6 : chronicle.Checked ? variant.SelectedIndex == 1 ? 3 : 7 : 0;
        // FontSpace refuses downloads from programs, so the film font can only be fetched in the browser.
        Func<int, string> getText = font => font == 0 ? Language.T("Ir a la web", "Visit website") : Language.T("Descargar", "Download");

        Action fontHelp = delegate
        {
            int font = presetFont();
            bool here = available(font), preset = !own.Checked;
            Credit(presetNote, elven.Checked ? Language.T("Escritura que traza el fuego, con brasas.", "Writing traced by fire, with embers.")
                    : holo.Checked ? Language.T("L\u00EDneas de informaci\u00F3n proyectadas en el aire.", "Lines of information projected in the air.")
                    : stone.Checked ? Language.T("Runas que se tallan en la roca, brillando.", "Glowing runes that carve themselves in rock.")
                    : tube.Checked ? Language.T("Un monitor antiguo que escribe solo.", "An old monitor, typing on its own.")
                    : hacker.Checked ? Language.T("C\u00F3digo a toda velocidad entre ventanas.", "Code at full speed among busy windows.")
                    : vibe.Checked ? Language.T("Pides cambios y un asistente los programa.", "You ask, and an assistant writes the code.")
                    : chronicle.Checked ? Language.T("Relatos que se alejan entre las estrellas.", "Tales that drift away among the stars.")
                    : Language.T("Lluvia verde que cae, como en la pel\u00EDcula.", "Green code falling down the screen."),
                   (here ? Language.T("Fuente de ", "Font by ") : Language.T("Falta la fuente de ", "Missing the font by ")) + authors[font] + ".", authors[font]);
            presetNote.Visible = preset;
            storyLabel.Visible = story.Visible = chronicle.Checked;
            storyText.Visible = storyHelp.Visible = chronicle.Checked && stories[story.SelectedIndex] == 2;
            presetGet.Visible = presetAdd.Visible = preset && !here;
            presetGet.Text = getText(font);

            int pick = style.SelectedIndex;
            bool system = pick == styles.Length;
            systemLabel.Visible = fonts.Visible = browse.Visible = system;
            hint.Visible = !system;
            here = system || available(pick);
            if (!system) Credit(hint, null, (here ? "" : Language.T("Falta ", "Missing ")) + names[pick] + Language.T(", de ", ", by ") + authors[pick] + ".", authors[pick]);
            download.Visible = addFile.Visible = !here;
            download.Text = getText(pick);
        };

        Action collect = delegate
        {
            s.Speed = speed.Value; s.Density = density.Value; s.Size = size.Value;
            s.ColorMode = mode.SelectedIndex; s.Color = color.BackColor; s.Background = back.BackColor;
            s.CharSet = set.SelectedIndex; s.CustomChars = ownChars;
            s.TextMode = textMode.SelectedIndex; s.OwnText = ownText;
            s.AllMonitors = monitors.Checked;
            s.Advanced = own.Checked;
            if (!own.Checked) s.Preset = elven.Checked ? 1 : holo.Checked ? 2 : stone.Checked ? 3 : tube.Checked ? 4 : hacker.Checked ? 5 : vibe.Checked ? 6 : chronicle.Checked ? 7 : 0;
            s.FontName = style.SelectedIndex < styles.Length ? styles[style.SelectedIndex] : (string)fonts.SelectedItem;
            s.Windows = windows.SelectedIndex + 1; s.VariedColors = varied.Checked;
            s.ElvishFont = elvenFont.SelectedIndex;
            s.ChronicleFont = variant.SelectedIndex; s.ChronicleText = stories[story.SelectedIndex]; s.Tilt = tilt.Value; s.Nebula = nebula.Checked;
            s.Direction = direction.SelectedIndex; s.Effect = effect.SelectedIndex; s.Curved = curved.Checked; s.Joined = letters.SelectedIndex == 1;
            s.Bold = bold.Checked; s.Italic = italic.Checked;
        };
        EventHandler refresh = delegate { collect(); preview.Apply(s.Effective()); };
        full.Click += delegate // shows the current choices without saving them
        {
            collect();
            preview.Running = false;
            FullScreen.Show(s.Effective(), delegate { preview.Running = true; Activate(); });
        };
        EventHandler switched = delegate
        {
            options.Visible = own.Checked;
            fillBox(); // both views share the text of the user
            fontHelp();
            refresh(null, EventArgs.Empty);
        };
        Action rescan = delegate { Fonts.Rescan(); switched(null, EventArgs.Empty); };

        Action<int> get = delegate(int font)
        {
            if (font == 0) Open(pages[0]);
            else if (Fetch(names[font], pages[font])) rescan();
        };
        Action<int> add = delegate(int font) { if (AddFont(prefixes[font])) rescan(); };
        presetNote.LinkClicked += delegate { Open(pages[presetFont()]); };
        presetGet.Click += delegate { get(presetFont()); };
        presetAdd.Click += delegate { add(presetFont()); };
        elvenFont.SelectedIndexChanged += switched;
        variant.SelectedIndexChanged += switched;
        story.SelectedIndexChanged += switched;
        storyText.TextChanged += refresh;
        hint.LinkClicked += delegate { Open(pages[style.SelectedIndex]); };
        download.Click += delegate { get(style.SelectedIndex); };
        addFile.Click += delegate { add(style.SelectedIndex); };

        foreach (var box in new[] { mode, set, fonts, direction, effect, letters, textMode, windows }) box.SelectedIndexChanged += refresh;
        foreach (var bar in new[] { speed, density, size, tilt }) bar.ValueChanged += refresh;
        style.SelectedIndexChanged += switched;
        classic.CheckedChanged += switched;
        elven.CheckedChanged += switched;
        holo.CheckedChanged += switched;
        stone.CheckedChanged += switched;
        tube.CheckedChanged += switched;
        hacker.CheckedChanged += switched;
        vibe.CheckedChanged += switched;
        chronicle.CheckedChanged += switched;
        own.CheckedChanged += switched;
        custom.TextChanged += refresh;
        bold.CheckedChanged += refresh;
        italic.CheckedChanged += refresh;
        curved.CheckedChanged += refresh;
        varied.CheckedChanged += refresh;
        nebula.CheckedChanged += refresh;
        color.BackColorChanged += refresh;
        back.BackColorChanged += refresh;
        Load += switched; // after DPI scaling, so the preview has its final size

        ok.Click += delegate
        {
            collect();
            s.Save();
            Close();
        };
        cancel.Click += delegate { Close(); };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    // A grey line or two where only the author's name is a link.
    static void Credit(LinkLabel label, string description, string credit, string author)
    {
        label.Text = description == null ? credit : description + "\n" + credit;
        label.LinkArea = new LinkArea(label.Text.LastIndexOf(author), author.Length);
    }

    RadioButton Radio(string text, int y, bool selected)
    {
        var radio = new RadioButton { Text = text, AutoSize = true, Checked = selected, Location = new Point(15, y) };
        Controls.Add(radio);
        return radio;
    }

    Button SmallButton(string text, int x, int y, int width)
    {
        var button = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 24), Visible = false };
        Controls.Add(button);
        return button;
    }

    Button Swatch(Color value, int y)
    {
        var button = new Button { BackColor = value, FlatStyle = FlatStyle.Flat, Location = new Point(135, y), Size = new Size(80, 26) };
        button.Click += delegate
        {
            using (var dialog = new ColorDialog { Color = button.BackColor, FullOpen = true })
                if (dialog.ShowDialog(this) == DialogResult.OK) button.BackColor = dialog.Color;
        };
        options.Controls.Add(button);
        return button;
    }

    bool Fetch(string font, string page)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            Fonts.Download(font);
            return true;
        }
        catch (Exception ex)
        {
            if (!(ex is WebException || ex is IOException || ex is UnauthorizedAccessException)) throw;
            if (MessageBox.Show(this, Language.T("No se pudo descargar: ", "Could not download: ") + ex.Message + Language.T("\n\n\u00BFAbrir la p\u00E1gina de la fuente?", "\n\nOpen the font's web page?"),
                    Text, MessageBoxButtons.YesNo) == DialogResult.Yes) Open(page);
            return false;
        }
        finally { Cursor = Cursors.Default; }
    }

    bool AddFont(string prefix)
    {
        using (var dialog = new OpenFileDialog { Filter = Language.T("Fuente o .zip|*.ttf;*.otf;*.zip", "Font or .zip|*.ttf;*.otf;*.zip") })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            try
            {
                if (Fonts.AddFile(dialog.FileName, prefix)) return true;
                MessageBox.Show(this, Language.T("Ese archivo no contiene la fuente esperada.", "That file does not contain the expected font."), Text);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)) throw;
                MessageBox.Show(this, Language.T("No se pudo a\u00F1adir: ", "Could not add: ") + ex.Message, Text);
            }
            return false;
        }
    }

    void Open(string page)
    {
        try { System.Diagnostics.Process.Start(page); }
        catch (System.ComponentModel.Win32Exception) { MessageBox.Show(this, page, Text); }
    }

    ComboBox Choice(string label, int y, int selected, params object[] items)
    {
        if (label != null) AddLabel(label, y);
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(135, y - 4), Width = 210 };
        box.Items.AddRange(items);
        box.SelectedIndex = selected;
        options.Controls.Add(box);
        return box;
    }

    Label AddLabel(string text, int y)
    {
        var label = new Label { Text = text, Location = new Point(12, y), AutoSize = true };
        options.Controls.Add(label);
        return label;
    }

    TrackBar Slider(string label, int y, int min, int max, int value)
    {
        if (label != null) AddLabel(label, y + 4);
        var t = new TrackBar { AutoSize = false, Minimum = min, Maximum = max, Value = value, Location = new Point(125, y), Size = new Size(225, 28), TickStyle = TickStyle.None };
        options.Controls.Add(t);
        return t;
    }
}
