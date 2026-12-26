using System;
using System.Collections.Generic;
using System.Windows.Forms;

static class FullScreen
{
    static readonly List<Form> forms = new List<Form>();
    static Action finished;

    public static void Show(Settings s, Action whenFinished)
    {
        if (forms.Count > 0) return;
        finished = whenFinished;
        Cursor.Hide();
        foreach (var screen in Screen.AllScreens)
            forms.Add(s.AllMonitors || screen.Primary ? (Form)new RainForm(screen.Bounds, s) : new BlankForm(screen.Bounds, s.Background));
        foreach (var form in forms) form.Show();
        forms[0].Activate(); // to receive the keyboard
    }

    public static void Close()
    {
        if (forms.Count == 0) return;
        var closing = forms.ToArray();
        forms.Clear();
        foreach (var form in closing) form.Close();
        Cursor.Show();
        finished();
    }
}
