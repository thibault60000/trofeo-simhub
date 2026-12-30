// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

namespace TrofeoSimHub;

// The system's list box keeps white edges on a dark window: this one paints itself
sealed class DarkCombo : ComboBox
{
    static readonly Color Field = Color.FromArgb(40, 45, 54), Over = Color.FromArgb(58, 66, 79), Ink = Color.FromArgb(236, 240, 245), Dim = Color.FromArgb(150, 160, 174);

    public DarkCombo()
    {
        DropDownStyle = ComboBoxStyle.DropDownList; DrawMode = DrawMode.OwnerDrawFixed; FlatStyle = FlatStyle.Flat;
        BackColor = Field; ForeColor = Ink;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        using var b = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? Over : Field);
        e.Graphics.FillRectangle(b, e.Bounds);
        TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, Rectangle.FromLTRB(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Right, e.Bounds.Bottom), Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x0F) return; // WM_PAINT: ours goes over the system's
        using var g = Graphics.FromHwnd(Handle);
        using var b = new SolidBrush(Focused || DroppedDown ? Over : Field);
        g.FillRectangle(b, ClientRectangle);
        TextRenderer.DrawText(g, SelectedItem?.ToString() ?? "", Font, new Rectangle(8, 0, Width - Height - 8, Height), Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float x = Width - Height / 2f - 2, y = Height / 2f, s = Height / 6f;
        using var p = new Pen(Dim, Math.Max(1.5f, Height / 14f));
        g.DrawLines(p, [new PointF(x - s, y - s / 2), new PointF(x, y + s / 2), new PointF(x + s, y - s / 2)]);
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}
