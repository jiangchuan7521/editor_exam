using System.Drawing.Drawing2D;

namespace EditorExam;

public static class Theme
{
    public static readonly Color Bg = Color.FromArgb(247, 244, 238);
    public static readonly Color Sidebar = Color.FromArgb(42, 38, 34);
    public static readonly Color SidebarHover = Color.FromArgb(58, 52, 47);
    public static readonly Color Accent = Color.FromArgb(178, 58, 48);
    public static readonly Color AccentDark = Color.FromArgb(148, 45, 37);
    public static readonly Color AccentSoft = Color.FromArgb(250, 236, 233);
    public static readonly Color Card = Color.White;
    public static readonly Color Border = Color.FromArgb(232, 225, 214);
    public static readonly Color Text = Color.FromArgb(45, 40, 36);
    public static readonly Color SubText = Color.FromArgb(128, 118, 108);
    public static readonly Color Green = Color.FromArgb(47, 133, 90);
    public static readonly Color GreenSoft = Color.FromArgb(232, 246, 238);
    public static readonly Color Red = Color.FromArgb(190, 62, 52);
    public static readonly Color RedSoft = Color.FromArgb(252, 236, 234);
    public static readonly Color Gold = Color.FromArgb(196, 148, 62);

    public static Font F(float size, FontStyle style = FontStyle.Regular)
        => new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);

    public static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        if (d <= 0) { path.AddRectangle(r); return path; }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

public class RoundButton : Button
{
    public int Radius { get; set; } = 10;
    public Color Fill { get; set; } = Theme.Card;
    public Color HoverFill { get; set; } = Color.FromArgb(245, 240, 233);
    public Color PressFill { get; set; } = Color.FromArgb(235, 228, 219);
    public Color LineColor { get; set; } = Color.Transparent;
    public Color TextColor { get; set; } = Theme.Text;
    public bool Selected { get; set; }
    public bool LeftAlign { get; set; }
    public bool WrapText { get; set; }
    public int PaddingLeft { get; set; } = 16;

    private bool _hover, _down;

    public RoundButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Font = Theme.F(10.5f);
        Height = 44;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.RoundRect(rect, Radius);
        Color fill = Selected ? Theme.Accent : (_down ? PressFill : (_hover ? HoverFill : Fill));
        Color text = Selected ? Color.White : TextColor;
        using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        if (LineColor != Color.Transparent)
        {
            using var p = new Pen(LineColor, 1f);
            g.DrawPath(p, path);
        }
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
        flags |= LeftAlign ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
        flags |= WrapText ? TextFormatFlags.WordBreak : TextFormatFlags.EndEllipsis;
        var textRect = new Rectangle(LeftAlign ? PaddingLeft : 4, 0, Width - (LeftAlign ? PaddingLeft + 8 : 8), Height);
        TextRenderer.DrawText(g, Text, Font, textRect, text, flags);
    }
}

public class CardPanel : Panel
{
    private int _radius = 14;
    private Color _fill = Color.White;

    public int Radius
    {
        get => _radius;
        set { _radius = value; UpdateRegion(); Invalidate(); }
    }

    public Color Fill
    {
        get => _fill;
        set { _fill = value; BackColor = value; Invalidate(); }
    }

    public Color LineColor { get; set; } = Theme.Border;
    public bool ShowBorder { get; set; } = true;

    public CardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = _fill;
    }

    private void UpdateRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        var old = Region;
        Region = new Region(Theme.RoundRect(new Rectangle(0, 0, Width, Height), _radius));
        old?.Dispose();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRegion();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_fill);
        if (ShowBorder)
        {
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using var path = Theme.RoundRect(rect, _radius);
            using var p = new Pen(LineColor, 1f);
            g.DrawPath(p, path);
        }
    }
}

public class ThinBar : Control
{
    public int Value { get; set; }
    public int Max { get; set; } = 100;
    public Color BarColor { get; set; } = Theme.Accent;
    public Color TrackColor { get; set; } = Color.FromArgb(238, 232, 223);
    public int Radius { get; set; } = 5;

    public ThinBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        Height = 10;
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);
        var track = new Rectangle(0, 0, Width, Height);
        using (var path = Theme.RoundRect(track, Radius))
        using (var b = new SolidBrush(TrackColor)) g.FillPath(b, path);
        if (Max > 0 && Value > 0)
        {
            int w = (int)Math.Round(Width * Math.Min(1.0, (double)Value / Max));
            w = Math.Max(w, Height);
            var bar = new Rectangle(0, 0, Math.Min(w, Width), Height);
            using var path = Theme.RoundRect(bar, Radius);
            using var b = new SolidBrush(BarColor);
            g.FillPath(b, path);
        }
    }
}

public class AvatarCircle : Control
{
    public string Initial { get; set; } = "静";
    public Color Fill { get; set; } = Theme.Accent;

    public AvatarCircle()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(56, 56);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int d = Math.Min(Width, Height) - 2;
        using var b = new SolidBrush(Fill);
        g.FillEllipse(b, 1, 1, d, d);
        using var f = Theme.F(d * 0.42f, FontStyle.Bold);
        TextRenderer.DrawText(g, Initial, f, new Rectangle(1, 1, d, d), Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}
