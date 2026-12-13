using System;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Punkim;

internal sealed class TextBlock : Control
{
	private readonly Font _font;

	private readonly bool _disposeFont;

	public ContentAlignment Align { get; set; } = ContentAlignment.MiddleLeft;

	public TextBlock(string text, Font font, Color color, bool disposeFont = true)
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		ForeColor = color;
		_font = font;
		_disposeFont = disposeFont;
		Text = text;
	}

	public void SetText(string text, Color? color = null)
	{
		Text = text ?? "";
		if (color.HasValue)
		{
			ForeColor = color.Value;
		}
		Invalidate();
	}

	protected override void OnTextChanged(EventArgs e)
	{
		base.OnTextChanged(e);
		Invalidate();
	}

	protected override void OnForeColorChanged(EventArgs e)
	{
		base.OnForeColorChanged(e);
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		if (string.IsNullOrEmpty(Text))
		{
			return;
		}
		e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
		if (Align == ContentAlignment.MiddleLeft || Align == ContentAlignment.MiddleCenter || Align == ContentAlignment.MiddleRight)
		{
			flags |= TextFormatFlags.VerticalCenter;
		}
		if (Align == ContentAlignment.MiddleCenter || Align == ContentAlignment.TopCenter || Align == ContentAlignment.BottomCenter)
		{
			flags |= TextFormatFlags.HorizontalCenter;
		}
		else if (Align == ContentAlignment.MiddleRight || Align == ContentAlignment.TopRight || Align == ContentAlignment.BottomRight)
		{
			flags |= TextFormatFlags.Right;
		}
		TextRenderer.DrawText(e.Graphics, Text, _font, ClientRectangle, ForeColor, flags);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && _disposeFont)
		{
			_font.Dispose();
		}
		base.Dispose(disposing);
	}
}
