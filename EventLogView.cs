using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Punkim;

internal sealed class EventLogView : Control
{
	private const int RowHeight = 40;

	private readonly Font _timeFont;

	private readonly Font _textFont;

	private readonly Font _emptyFont;

	private List<TrackEvent> _events = new List<TrackEvent>();

	private int _scroll;

	private bool _dragging;

	private int _dragStartY;

	private int _dragStartScroll;

	private int ContentHeight => _events.Count == 0 ? 0 : _events.Count * RowHeight;

	private int MaxScroll => Math.Max(0, ContentHeight - Math.Max(0, Height - 16));

	private int ThumbHeight
	{
		get
		{
			if (ContentHeight <= 0 || Height <= 16)
			{
				return 0;
			}
			int value = (int)((long)(Height - 16) * (Height - 16) / ContentHeight);
			return Math.Max(26, value);
		}
	}

	public EventLogView()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		TabStop = true;
		_timeFont = new Font("Consolas", 7.25f, FontStyle.Regular);
		_textFont = new Font("Segoe UI", 8f, FontStyle.Regular);
		_emptyFont = new Font("Segoe UI", 8.25f, FontStyle.Regular);
	}

	public void SetEvents(List<TrackEvent> events)
	{
		int oldCount = _events.Count;
		_events = events ?? new List<TrackEvent>();
		if (_events.Count > oldCount && _scroll < RowHeight)
		{
			_scroll = 0;
		}
		if (_scroll > MaxScroll)
		{
			_scroll = MaxScroll;
		}
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
		DrawUtil.FillRounded(g, outer, 14, Color.FromArgb(138, 4, 5, 9));
		DrawUtil.DrawRounded(g, outer, 14, Color.FromArgb(42, 255, 255, 255), 1f);

		if (_events.Count == 0)
		{
			TextRenderer.DrawText(g, "Nenhum evento ainda.", _emptyFont, new Rectangle(0, Height / 2 - 12, Width, 24), Theme.TextFaint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			return;
		}

		Rectangle list = new Rectangle(8, 8, Width - 16, Height - 16);
		GraphicsState state = g.Save();
		g.SetClip(list);
		for (int i = 0; i < _events.Count; i++)
		{
			int y = 8 + i * RowHeight - _scroll;
			if (y + RowHeight < 8 || y > Height - 8)
			{
				continue;
			}
			DrawRow(g, new Rectangle(0, y, Width - (MaxScroll > 0 ? 12 : 0), RowHeight), _events[i], i);
		}
		g.Restore(state);

		if (MaxScroll > 0)
		{
			int top = 10;
			int height = Math.Max(1, Height - 20);
			int thumb = ThumbHeight;
			int travel = Math.Max(1, height - thumb);
			int position = top + (int)((long)travel * _scroll / Math.Max(1, MaxScroll));
			DrawUtil.FillRounded(g, new Rectangle(Width - 5, top, 3, height), 2, Color.FromArgb(26, 255, 255, 255));
			DrawUtil.FillRounded(g, new Rectangle(Width - 6, position, 5, thumb), 2, Color.FromArgb(92, 255, 255, 255));
		}
	}

	private void DrawRow(Graphics g, Rectangle row, TrackEvent item, int index)
	{
		if ((index & 1) == 0)
		{
			DrawUtil.FillRounded(g, new Rectangle(row.X + 2, row.Y + 1, row.Width - 8, row.Height - 2), 7, Color.FromArgb(12, 255, 255, 255));
		}
		Color color = KindColor(item.Kind);
		TextRenderer.DrawText(g, item.Time.ToString("HH:mm:ss"), _timeFont, new Rectangle(12, row.Y, 56, row.Height), Theme.TextFaint, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		using (SolidBrush brush = new SolidBrush(color))
		{
			g.FillEllipse(brush, 77, row.Y + row.Height / 2 - 3, 6, 6);
		}
		TextRenderer.DrawText(g, item.Text, _textFont, new Rectangle(92, row.Y, Math.Max(20, row.Width - 104), row.Height), color == Theme.TextFaint ? Theme.TextDim : Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	private static Color KindColor(TrackKind kind)
	{
		return kind switch
		{
			TrackKind.Join => Theme.Blue,
			TrackKind.Leave => Theme.TextFaint,
			TrackKind.Death => Theme.Danger,
			TrackKind.Eject => Theme.Accent,
			TrackKind.Disconnect => Theme.Amber,
			TrackKind.Meeting => Theme.Accent,
			TrackKind.Role => Theme.Purple,
			TrackKind.Phase => Theme.Teal,
			TrackKind.Impostor => Theme.AccentBright,
			_ => Theme.TextDim
		};
	}

	public void ScrollToTop()
	{
		_scroll = 0;
		Invalidate();
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		if (MaxScroll <= 0)
		{
			return;
		}
		_scroll += e.Delta > 0 ? -120 : 120;
		if (_scroll < 0)
		{
			_scroll = 0;
		}
		if (_scroll > MaxScroll)
		{
			_scroll = MaxScroll;
		}
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		Focus();
		if (e.Button == MouseButtons.Left && MaxScroll > 0 && e.X >= Width - 16)
		{
			_dragging = true;
			_dragStartY = e.Y;
			_dragStartScroll = _scroll;
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (!_dragging)
		{
			return;
		}
		int travel = Math.Max(1, Height - 20 - ThumbHeight);
		int delta = e.Y - _dragStartY;
		_scroll = _dragStartScroll + (int)((long)delta * MaxScroll / travel);
		if (_scroll < 0)
		{
			_scroll = 0;
		}
		if (_scroll > MaxScroll)
		{
			_scroll = MaxScroll;
		}
		Invalidate();
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		_dragging = false;
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		if (_scroll > MaxScroll)
		{
			_scroll = MaxScroll;
		}
		Invalidate();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_timeFont.Dispose();
			_textFont.Dispose();
			_emptyFont.Dispose();
		}
		base.Dispose(disposing);
	}
}
