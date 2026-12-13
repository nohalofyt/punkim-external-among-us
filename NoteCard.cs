using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Punkim;

internal sealed class NoteCard : Control
{
	private string _title;

	private string _body;

	private Color _accent;

	private readonly Font _titleFont;

	private readonly Font _bodyFont;

	public NoteCard(string title, string body, Color accent)
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		_title = title ?? "";
		_body = body ?? "";
		_accent = accent;
		_titleFont = new Font("Segoe UI", 7.25f, FontStyle.Bold);
		_bodyFont = new Font("Segoe UI", 8f, FontStyle.Regular);
	}

	public void SetText(string title, string body, Color accent)
	{
		_title = title ?? "";
		_body = body ?? "";
		_accent = accent;
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
		DrawUtil.FillRounded(g, rect, 12, Color.FromArgb(150, 8, 10, 15));
		DrawUtil.DrawRounded(g, rect, 12, Color.FromArgb(40, 255, 255, 255), 1f);
		DrawUtil.FillRounded(g, new Rectangle(1, 13, 3, Math.Max(8, Height - 26)), 2, _accent);
		TextRenderer.DrawText(g, _title, _titleFont, new Rectangle(18, 9, Width - 34, 14), _accent, TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
		TextRenderer.DrawText(g, _body, _bodyFont, new Rectangle(18, 27, Width - 36, Math.Max(10, Height - 35)), Theme.TextDim, TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_titleFont.Dispose();
			_bodyFont.Dispose();
		}
		base.Dispose(disposing);
	}
}
