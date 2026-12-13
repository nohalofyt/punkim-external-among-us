using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Punkim;

internal sealed class PillButton : Control
{
	private readonly Font _font;

	private bool _hover;

	private bool _pressed;

	public bool Primary { get; set; }

	public PillButton(string text)
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		Text = text;
		_font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular);
		Cursor = Cursors.Hand;
		TabStop = true;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
		Color fill;
		Color border;
		Color text;
		if (!Enabled)
		{
			fill = Color.FromArgb(100, 14, 16, 22);
			border = Color.FromArgb(38, 42, 52);
			text = Theme.TextFaint;
		}
		else if (Primary)
		{
			fill = _pressed ? Color.FromArgb(210, 150, 34, 44) : (_hover ? Color.FromArgb(205, 168, 40, 50) : Color.FromArgb(180, 132, 32, 42));
			border = DrawUtil.Alpha(Theme.Accent, _hover ? 220 : 170);
			text = Color.White;
		}
		else
		{
			fill = _pressed ? Color.FromArgb(190, 30, 20, 26) : (_hover ? Color.FromArgb(175, 30, 24, 31) : Color.FromArgb(140, 16, 18, 24));
			border = _hover ? DrawUtil.Alpha(Theme.Accent, 150) : Color.FromArgb(55, 255, 255, 255);
			text = _hover ? Theme.Text : Theme.TextDim;
		}
		DrawUtil.FillRounded(g, rect, 9, fill);
		DrawUtil.DrawRounded(g, rect, 9, border, 1f);
		TextRenderer.DrawText(g, Text, _font, rect, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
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
		_pressed = false;
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (Enabled && e.Button == MouseButtons.Left)
		{
			_pressed = true;
			Focus();
			Invalidate();
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		_pressed = false;
		Invalidate();
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
		{
			OnClick(EventArgs.Empty);
			e.Handled = true;
		}
	}

	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		Cursor = Enabled ? Cursors.Hand : Cursors.Default;
		Invalidate();
	}

	protected override void OnTextChanged(EventArgs e)
	{
		base.OnTextChanged(e);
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
