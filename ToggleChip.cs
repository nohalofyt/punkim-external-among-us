using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Punkim;

internal sealed class ToggleChip : Control
{
	private bool _checked;

	private bool _hover;

	private Color _accentColor = Theme.Teal;

	private readonly Font _font;

	public Color AccentColor
	{
		get => _accentColor;
		set
		{
			_accentColor = value;
			Invalidate();
		}
	}

	public bool Checked
	{
		get => _checked;
		set
		{
			if (_checked != value)
			{
				_checked = value;
				Invalidate();
				CheckedChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler CheckedChanged;

	public ToggleChip()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
		_font = Font;
		Cursor = Cursors.Hand;
		TabStop = true;
		Height = 30;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
		Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
		Color border = !Enabled
			? Color.FromArgb(40, 43, 53)
			: (_checked ? DrawUtil.Alpha(_accentColor, 180) : (_hover ? Color.FromArgb(88, 94, 110) : Theme.Border));
		Color fill = !Enabled
			? Color.FromArgb(110, 13, 15, 20)
			: (_checked ? DrawUtil.Alpha(_accentColor, 34) : Color.FromArgb(_hover ? 180 : 145, 13, 15, 20));
		DrawUtil.FillRounded(g, rect, 10, fill);
		DrawUtil.DrawRounded(g, rect, 10, border, 1f);

		int textWidth = Width - 12 - 30;
		TextRenderer.DrawText(g, Text, _font, new Rectangle(12, 0, textWidth, Height), Enabled ? (_checked ? Theme.Text : Theme.TextDim) : Theme.TextFaint, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

		int cx = Width - 19;
		int cy = Height / 2;
		if (_checked)
		{
			using Pen pen = new Pen(Enabled ? _accentColor : Theme.TextFaint, 1.9f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			g.DrawLines(pen, new[]
			{
				new Point(cx - 5, cy),
				new Point(cx - 1, cy + 4),
				new Point(cx + 6, cy - 4)
			});
		}
		else
		{
			using Pen pen = new Pen(Color.FromArgb(90, 96, 110), 1.2f);
			g.DrawEllipse(pen, cx - 6, cy - 6, 12, 12);
		}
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

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (Enabled && e.Button == MouseButtons.Left)
		{
			Focus();
			Checked = !Checked;
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
		{
			Checked = !Checked;
			e.Handled = true;
		}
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
