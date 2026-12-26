using System.Drawing;
using System.Windows.Forms;

// Black cover for secondary monitors when the rain is limited to the primary one.
class BlankForm : Form
{
    public BlankForm(Rectangle bounds, Color background)
    {
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = background;
        Bounds = bounds;
        MouseDown += delegate { FullScreen.Close(); };
        KeyDown += delegate { FullScreen.Close(); };
    }
}
