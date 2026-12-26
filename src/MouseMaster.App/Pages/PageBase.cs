namespace MouseMaster.App.Pages;

/// <summary>Base class for the pages hosted in the main window content area.</summary>
public abstract class PageBase : UserControl
{
    protected readonly AppController Controller;

    protected PageBase(AppController controller)
    {
        Controller = controller;
        BackColor = Theme.Current.Bg;
        DoubleBuffered = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
    }

    /// <summary>Width available for content (left margin 40, right margin 40).</summary>
    protected int ContentW => Math.Max(560, ClientSize.Width - 80);

    /// <summary>Refreshes texts and lists from the controller.</summary>
    public virtual void Reload() { }

    public virtual void ApplyTheme() { BackColor = Theme.Current.Bg; Invalidate(true); }

    /// <summary>Standard header (title + subtitle). Returns the y position where content can start.</summary>
    protected int PaintHeader(Graphics g, string title, string subtitle, int top = 30)
    {
        var pal = Theme.Current;
        Ui.Text(g, title, Ui.H1, pal.Text, 40, top, ContentW, 40);
        Ui.Text(g, subtitle, Ui.Body, pal.Muted, new Rectangle(40, top + 46, ContentW, 24), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        return top + 92;
    }
}
