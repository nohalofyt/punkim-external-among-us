using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Punkim;

internal sealed class NumberStepper : Control
{
	private readonly Font _font;

	private readonly Font _valueFont;

	private int _value = 50;

	private bool _hoverMinus;

	private bool _hoverPlus;

	public int Minimum { get; set; } = 0;

	public int Maximum { get; set; } = 100;

	public int Step { get; set; } = 1;

	public string Suffix { get; set; } = "";

	public string Label { get; set; } = "";

	public int Value
	{
		get => _value;
		set
		{
			int clamped = Math.Max(Minimum, Math.Min(Maximum, value));
			if (_value != clamped)
			{
				_value = clamped;
				Invalidate();
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler ValueChanged;

	public NumberStepper()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		Height = 30;
		_font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
		_valueFont = new Font("Segoe UI", 8.25f, FontStyle.Bold);
		Cursor = Cursors.Hand;
		TabStop = true;
	}

	private Rectangle MinusBounds => new Rectangle(Width - 60, 4, 24, Height - 8);

	private Rectangle PlusBounds => new Rectangle(Width - 30, 4, 24, Height - 8);

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
		DrawUtil.FillRounded(g, rect, 10, Color.FromArgb(150, 13, 15, 20));
		DrawUtil.DrawRounded(g, rect, 10, Color.FromArgb(48, 255, 255, 255), 1f);
		TextRenderer.DrawText(g, Label, _font, new Rectangle(12, 0, Math.Max(10, Width - 130), Height), Theme.TextDim, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		string text = _value + Suffix;
		TextRenderer.DrawText(g, text, _valueFont, new Rectangle(Width - 118, 0, 54, Height), Theme.Text, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		DrawButton(g, MinusBounds, "-", _hoverMinus);
		DrawButton(g, PlusBounds, "+", _hoverPlus);
	}

	private static void DrawButton(Graphics g, Rectangle bounds, string text, bool hover)
	{
		DrawUtil.FillRounded(g, bounds, 7, hover ? Color.FromArgb(80, Theme.Accent) : Color.FromArgb(60, 255, 255, 255));
		using Font font = new Font("Segoe UI Semibold", 10f, FontStyle.Regular);
		TextRenderer.DrawText(g, text, font, bounds, hover ? Color.White : Theme.TextDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		bool minus = MinusBounds.Contains(e.Location);
		bool plus = PlusBounds.Contains(e.Location);
		if (minus != _hoverMinus || plus != _hoverPlus)
		{
			_hoverMinus = minus;
			_hoverPlus = plus;
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		_hoverMinus = false;
		_hoverPlus = false;
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button != MouseButtons.Left)
		{
			return;
		}
		if (MinusBounds.Contains(e.Location))
		{
			Value -= Step;
		}
		else if (PlusBounds.Contains(e.Location))
		{
			Value += Step;
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down)
		{
			Value -= Step;
			e.Handled = true;
		}
		else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up)
		{
			Value += Step;
			e.Handled = true;
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_font.Dispose();
			_valueFont.Dispose();
		}
		base.Dispose(disposing);
	}
}
