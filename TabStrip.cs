using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Punkim;

internal sealed class TabStrip : Control
{
	private readonly string[] _items;

	private readonly bool[] _badges;

	private readonly Font _font;

	private int _active;

	private int _hover = -1;

	public int ActiveIndex => _active;

	public event EventHandler ActiveChanged;

	public TabStrip(params string[] items)
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		_items = items ?? new string[0];
		_badges = new bool[_items.Length];
		_font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
		Cursor = Cursors.Hand;
		TabStop = true;
		Height = 30;
	}

	public void SetActive(int index, bool raiseEvent)
	{
		if (index < 0 || index >= _items.Length)
		{
			return;
		}
		if (_active == index)
		{
			return;
		}
		_active = index;
		Invalidate();
		if (raiseEvent)
		{
			ActiveChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	public void SetBadge(int index, bool visible)
	{
		if (index < 0 || index >= _badges.Length || _badges[index] == visible)
		{
			return;
		}
		_badges[index] = visible;
		Invalidate();
	}

	private Rectangle ItemBounds(int index)
	{
		if (_items.Length == 0)
		{
			return Rectangle.Empty;
		}
		int padding = 3;
		int width = (Width - padding * 2) / _items.Length;
		return new Rectangle(padding + index * width, padding, width, Height - padding * 2);
	}

	private int HitTest(Point point)
	{
		for (int i = 0; i < _items.Length; i++)
		{
			if (ItemBounds(i).Contains(point))
			{
				return i;
			}
		}
		return -1;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
		DrawUtil.FillRounded(g, outer, 11, Color.FromArgb(150, 12, 14, 20));
		DrawUtil.DrawRounded(g, outer, 11, Color.FromArgb(36, 255, 255, 255), 1f);

		for (int i = 0; i < _items.Length; i++)
		{
			Rectangle item = ItemBounds(i);
			bool active = i == _active;
			bool hover = i == _hover;
			if (active)
			{
				DrawUtil.FillRounded(g, item, 8, Color.FromArgb(44, Theme.Accent));
				DrawUtil.DrawRounded(g, item, 8, Color.FromArgb(120, Theme.Accent), 1f);
			}
			else if (hover)
			{
				DrawUtil.FillRounded(g, item, 8, Color.FromArgb(18, 255, 255, 255));
			}
			Color color = active ? Theme.Text : (hover ? Theme.TextDim : Theme.TextFaint);
			TextRenderer.DrawText(g, _items[i], _font, item, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

			if (_badges[i] && !active)
			{
				using SolidBrush brush = new SolidBrush(Theme.Accent);
				g.FillEllipse(brush, item.Right - 14, item.Top + 6, 5, 5);
			}
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		int hit = HitTest(e.Location);
		if (hit != _hover)
		{
			_hover = hit;
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		_hover = -1;
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button != MouseButtons.Left)
		{
			return;
		}
		int hit = HitTest(e.Location);
		if (hit >= 0)
		{
			Focus();
			SetActive(hit, true);
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.KeyCode == Keys.Left && _active > 0)
		{
			SetActive(_active - 1, true);
			e.Handled = true;
		}
		else if (e.KeyCode == Keys.Right && _active < _items.Length - 1)
		{
			SetActive(_active + 1, true);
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
