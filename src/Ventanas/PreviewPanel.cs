using System;
using System.Drawing;
using System.Windows.Forms;

// Runs the real animation inside the settings window, at actual glyph size.
class PreviewPanel : Control
{
    readonly Timer timer = new Timer { Interval = 33 };
    Scene rain;

    public PreviewPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        timer.Tick += delegate { if (rain != null) { rain.Step(); Invalidate(); } };
        timer.Start();
    }

    public bool Running { set { timer.Enabled = value; } }

    public void Apply(Settings s)
    {
        if (rain != null) rain.Dispose();
        rain = Scene.Create(Math.Max(1, Width), Math.Max(1, Height), s, s.Size, 7);
        for (int i = 0; i < 90; i++) rain.Step(); // start with the screen already raining
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (rain == null) e.Graphics.Clear(Color.Black);
        else e.Graphics.DrawImageUnscaled(rain.Frame, 0, 0);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            if (rain != null) rain.Dispose();
            rain = null;
        }
        base.Dispose(disposing);
    }
}
