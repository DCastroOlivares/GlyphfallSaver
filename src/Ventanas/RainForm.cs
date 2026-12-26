using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class RainForm : Form
{
    [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    struct RECT { public int Left, Top, Right, Bottom; }

    readonly Settings settings;
    readonly IntPtr previewParent;
    readonly Timer timer = new Timer { Interval = 33 };
    readonly DateTime started = DateTime.UtcNow;
    Scene rain;
    Point mouseStart;

    bool Preview { get { return previewParent != IntPtr.Zero; } }

    public RainForm(Rectangle bounds, Settings s) : this(s, IntPtr.Zero)
    {
        Bounds = bounds;
        TopMost = true;
    }

    public RainForm(Settings s, IntPtr parent)
    {
        settings = s;
        previewParent = parent;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
        timer.Tick += delegate
        {
            if (Preview && !IsWindow(previewParent)) { Application.Exit(); return; }
            if (rain == null) return;
            rain.Step();
            Invalidate();
        };
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int cell = settings.Size;
        if (Preview)
        {
            SetParent(Handle, previewParent);
            SetWindowLong(Handle, -16, GetWindowLong(Handle, -16) | 0x40000000); // WS_CHILD
            RECT r;
            GetClientRect(previewParent, out r);
            Bounds = new Rectangle(0, 0, r.Right, r.Bottom);
            cell = 8;
        }
        else mouseStart = Cursor.Position;
        rain = Scene.Create(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height),
                        settings, cell, Guid.NewGuid().GetHashCode());
        timer.Start();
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

    // Ignore input for the first moment so the click that launched it does not close it.
    bool JustStarted { get { return (DateTime.UtcNow - started).TotalMilliseconds < 600; } }

    void Quit()
    {
        if (!Preview && !JustStarted) FullScreen.Close();
    }

    protected override void OnKeyDown(KeyEventArgs e) { Quit(); }
    protected override void OnMouseDown(MouseEventArgs e) { Quit(); }
    protected override void OnMouseWheel(MouseEventArgs e) { Quit(); }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point p = Cursor.Position;
        if (JustStarted) mouseStart = p;
        if (Math.Abs(p.X - mouseStart.X) + Math.Abs(p.Y - mouseStart.Y) > 12) Quit();
    }
}
