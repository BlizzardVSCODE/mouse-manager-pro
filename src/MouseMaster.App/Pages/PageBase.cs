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
        AccessibleName = GetType().Name.Replace("Page", "");
    }

    /// <summary>Width available for content (28 px left and right margin).</summary>
    protected int ContentW => Math.Max(560, ClientSize.Width - Space.PageX * 2);

    /// <summary>Refreshes texts and lists from the controller.</summary>
    public virtual void Reload() { }

    public virtual void ApplyTheme() { BackColor = Theme.Current.Bg; Invalidate(true); }

    /// <summary>Page title (24 px bold) and one plain sentence of help. Returns the y where content can start.</summary>
    protected int PaintHeader(Graphics g, string title, string subtitle, int top = Space.PageTop)
    {
        var pal = Theme.Current;
        Ui.Text(g, title, Ui.H1, pal.Text, Space.PageX, top, ContentW, 32);
        Ui.Text(g, subtitle, Ui.Small, pal.Muted, new Rectangle(Space.PageX, top + 36, ContentW, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        return top + 72;
    }
}
