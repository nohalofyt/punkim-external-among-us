using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Punkim;

internal sealed class IconButton : Control
{
	private readonly Font _font;

	private bool _hover;

	public IconButton(string text)
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		Text = text;
		_font = new Font("Segoe UI", 10.5f, FontStyle.Regular);
		Cursor = Cursors.Hand;
		TabStop = true;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
		Color fill = !Enabled
			? Color.FromArgb(85, 13, 15, 20)
			: (_hover ? Color.FromArgb(190, 54, 20, 24) : Color.FromArgb(125, 14, 16, 21));
		Color border = !Enabled ? Color.FromArgb(35, 38, 47) : (_hover ? DrawUtil.Alpha(Theme.Accent, 180) : Color.FromArgb(48, 255, 255, 255));
		DrawUtil.FillRounded(g, rect, 7, fill);
		DrawUtil.DrawRounded(g, rect, 7, border, 1f);
		TextRenderer.DrawText(g, Text, _font, rect, Enabled ? (_hover ? Color.White : Theme.TextDim) : Theme.TextFaint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		_hover = true;
		Invalidate();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		_hover = false;
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		Cursor = Enabled ? Cursors.Hand : Cursors.Default;
		Invalidate();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_font.Dispose();
		}
		base.Dispose(disposing);
	}
}
