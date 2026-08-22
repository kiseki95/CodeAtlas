using System.Drawing.Drawing2D;

namespace CodeAtlas.WinForms;

internal static class ModernGeometry {
    public static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius) {
        var path = new GraphicsPath();
        var diameter = Math.Max(1, radius * 2);
        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();

        return path;
    }

    public static void ApplyRoundedRegion(Control control, int radius) {
        if (control.Width <= 0 || control.Height <= 0) {
            return;
        }

        using var path = CreateRoundedRectangle(
            new Rectangle(0, 0, control.Width, control.Height),
            radius);

        var previousRegion = control.Region;
        control.Region = new Region(path);
        previousRegion?.Dispose();
    }
}

internal sealed class ModernCardPanel : Panel {
    private static readonly Color CardBorderColor = Color.FromArgb(226, 232, 240);
    private const int CornerRadius = 12;

    public ModernCardPanel() {
        DoubleBuffered = true;
        BackColor = Color.White;
        BorderStyle = BorderStyle.None;
        Resize += (_, _) => UpdateRegion();
    }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        UpdateRegion();
    }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var borderPath = ModernGeometry.CreateRoundedRectangle(
            new Rectangle(0, 0, Width - 1, Height - 1),
            CornerRadius);
        using var borderPen = new Pen(CardBorderColor);
        e.Graphics.DrawPath(borderPen, borderPath);
    }

    private void UpdateRegion() =>
        ModernGeometry.ApplyRoundedRegion(this, CornerRadius);
}

internal sealed class ModernGroupBox : GroupBox {
    private static readonly Color BorderColor = Color.FromArgb(226, 232, 240);
    private const int CornerRadius = 9;

    public ModernGroupBox() {
        DoubleBuffered = true;
        BackColor = Color.White;
    }

    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var textSize = TextRenderer.MeasureText(Text, Font);
        var borderTop = Math.Max(1, textSize.Height / 2);
        var borderBounds = new Rectangle(
            0,
            borderTop,
            Math.Max(1, Width - 1),
            Math.Max(1, Height - borderTop - 1));

        using var borderPath = ModernGeometry.CreateRoundedRectangle(
            borderBounds,
            CornerRadius);
        using var borderPen = new Pen(BorderColor);
        e.Graphics.DrawPath(borderPen, borderPath);

        var textBounds = new Rectangle(
            12,
            0,
            textSize.Width + 8,
            textSize.Height);
        using var textBackground = new SolidBrush(BackColor);
        e.Graphics.FillRectangle(textBackground, textBounds);
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            new Point(16, 0),
            ForeColor,
            TextFormatFlags.NoPadding);
    }
}
