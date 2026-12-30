// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

namespace TrofeoSimHub;

// Custom dark ComboBox with optional vector flag icon support (eliminates default white WinForms borders).
sealed class DarkCombo : ComboBox
{
    static readonly Color Field = Color.FromArgb(40, 45, 54), Over = Color.FromArgb(58, 66, 79), Ink = Color.FromArgb(236, 240, 245), Dim = Color.FromArgb(150, 160, 174);

    // Optional callback returning a language code ("fr", "en", "auto", ...) to draw a crisp vector flag beside the item.
    public Func<object?, string?>? FlagOf { get; set; }

    public DarkCombo()
    {
        DropDownStyle = ComboBoxStyle.DropDownList; DrawMode = DrawMode.OwnerDrawFixed; FlatStyle = FlatStyle.Flat;
        BackColor = Field; ForeColor = Ink;
    }

    int DrawOptionalFlag(Graphics g, object? item, int x, int y, int h)
    {
        if (FlagOf?.Invoke(item) is not { Length: > 0 } code) return 0;
        int fh = Math.Max(12, h - 10);
        int fw = (int)Math.Round(fh * 1.5);
        int fy = y + (h - fh) / 2;
        I18n.DrawFlag(g, code, new Rectangle(x, fy, fw, fh));
        return fw + 8;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        using var b = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? Over : Field);
        e.Graphics.FillRectangle(b, e.Bounds);
        var item = Items[e.Index];
        int pad = DrawOptionalFlag(e.Graphics, item, e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, item.ToString(), Font,
            Rectangle.FromLTRB(e.Bounds.X + 8 + pad, e.Bounds.Y, e.Bounds.Right, e.Bounds.Bottom),
            Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x0F) return; // WM_PAINT: paint over the system chrome
        using var g = Graphics.FromHwnd(Handle);
        using var b = new SolidBrush(Focused || DroppedDown ? Over : Field);
        g.FillRectangle(b, ClientRectangle);
        int pad = DrawOptionalFlag(g, SelectedItem, 8, 0, Height);
        TextRenderer.DrawText(g, SelectedItem?.ToString() ?? "", Font,
            new Rectangle(8 + pad, 0, Math.Max(1, Width - Height - 8 - pad), Height),
            Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float x = Width - Height / 2f - 2, y = Height / 2f, s = Height / 6f;
        using var p = new Pen(Dim, Math.Max(1.5f, Height / 14f));
        g.DrawLines(p, [new PointF(x - s, y - s / 2), new PointF(x, y + s / 2), new PointF(x + s, y - s / 2)]);
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}
