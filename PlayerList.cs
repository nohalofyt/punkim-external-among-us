using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Punkim;

internal sealed class PlayerFilterEventArgs : EventArgs
{
	public PlayerRow Player;

	public PlayerFilterEventArgs(PlayerRow player)
	{
		Player = player;
	}
}

internal sealed class PlayerList : Control
{
	private const int HeaderHeight = 30;

	private const int CardHeight = 72;

	private const int Gap = 8;

	private readonly Font _headerFont;

	private readonly Font _countFont;

	private readonly Font _nameFont;

	private readonly Font _metaFont;

	private readonly Font _badgeFont;

	private readonly Font _statusFont;

	private readonly Font _emptyTitleFont;

	private readonly Font _emptySubFont;

	private List<PlayerRow> _players = new List<PlayerRow>();

	private int _total;

	private bool _filtersActive;

	private bool _streamer;

	private int _scroll;

	private int _hover = -1;

	private bool _dragging;

	private int _dragStartY;

	private int _dragStartScroll;

	private PlayerRow _menuPlayer;

	private int ListHeight => Math.Max(0, Height - HeaderHeight);

	private int ContentHeight => _players.Count == 0 ? 0 : _players.Count * (CardHeight + Gap) - Gap;

	private int MaxScroll => Math.Max(0, ContentHeight - ListHeight);

	private int CardWidth => MaxScroll > 0 ? Width - 12 : Width;

	private int ThumbHeight
	{
		get
		{
			if (ContentHeight <= 0 || ListHeight <= 0)
			{
				return 0;
			}
			int value = (int)((long)ListHeight * ListHeight / ContentHeight);
			return Math.Max(28, value);
		}
	}

	public event EventHandler<PlayerFilterEventArgs> FilterRequested;

	public PlayerList()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		TabStop = true;
		_headerFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
		_countFont = new Font("Segoe UI", 7f, FontStyle.Bold);
		_nameFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular);
		_metaFont = new Font("Segoe UI", 7.75f, FontStyle.Regular);
		_badgeFont = new Font("Segoe UI", 6.75f, FontStyle.Bold);
		_statusFont = new Font("Segoe UI", 7.25f, FontStyle.Regular);
		_emptyTitleFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular);
		_emptySubFont = new Font("Segoe UI", 8f, FontStyle.Regular);
		ContextMenuStrip = BuildMenu();
	}

	private ContextMenuStrip BuildMenu()
	{
		ContextMenuStrip menu = DarkMenu.Create();
		ToolStripMenuItem copyName = new ToolStripMenuItem("Copiar nome");
		copyName.Click += delegate
		{
			CopyText(_menuPlayer == null ? "" : _menuPlayer.DisplayName(_streamer));
		};
		ToolStripMenuItem copyCard = new ToolStripMenuItem("Copiar ficha");
		copyCard.Click += delegate
		{
			CopyText(_menuPlayer == null ? "" : CardText(_menuPlayer));
		};
		ToolStripMenuItem filter = new ToolStripMenuItem("Filtrar por este jogador");
		filter.Click += delegate
		{
			if (_menuPlayer != null)
			{
				FilterRequested?.Invoke(this, new PlayerFilterEventArgs(_menuPlayer));
			}
		};
		menu.Items.Add(copyName);
		menu.Items.Add(copyCard);
		menu.Items.Add(new ToolStripSeparator());
		menu.Items.Add(filter);
		return menu;
	}

	private static string CardText(PlayerRow player)
	{
		return "#" + player.Id + " • " + player.Name + " • " + player.ColorName + " • " + player.Role + " • " + player.TeamLabel + " • " + player.StatusLabel;
	}

	private static void CopyText(string text)
	{
		try
		{
			if (!string.IsNullOrEmpty(text))
			{
				Clipboard.SetText(text);
			}
		}
		catch
		{
		}
	}

	public void SetPlayers(List<PlayerRow> players, int total, bool filtersActive, bool streamer)
	{
		_players = players ?? new List<PlayerRow>();
		_total = total;
		_filtersActive = filtersActive;
		_streamer = streamer;
		if (_scroll > MaxScroll)
		{
			_scroll = MaxScroll;
		}
		Invalidate();
	}

	private void ClampScroll()
	{
		if (_scroll < 0)
		{
			_scroll = 0;
		}
		if (_scroll > MaxScroll)
		{
			_scroll = MaxScroll;
		}
	}

	private int HitTest(Point point)
	{
		if (point.Y < HeaderHeight || point.X > CardWidth)
		{
			return -1;
		}
		int local = point.Y - HeaderHeight + _scroll;
		int index = local / (CardHeight + Gap);
		int offset = local % (CardHeight + Gap);
		if (index >= 0 && index < _players.Count && offset < CardHeight)
		{
			return index;
		}
		return -1;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
		DrawUtil.FillRounded(g, outer, 14, Color.FromArgb(138, 4, 5, 9));
		DrawUtil.DrawRounded(g, outer, 14, Color.FromArgb(42, 255, 255, 255), 1f);

		TextRenderer.DrawText(g, "JOGADORES", _headerFont, new Rectangle(2, 0, 180, HeaderHeight), Theme.TextDim, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		string countText = _filtersActive ? _players.Count + " DE " + _total : (_total == 1 ? "1 JOGADOR" : _total + " JOGADORES");
		TextRenderer.DrawText(g, countText, _countFont, new Rectangle(Width - 202, 0, 198, HeaderHeight), Theme.TextFaint, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		using (Pen pen = new Pen(Color.FromArgb(28, 255, 255, 255), 1f))
		{
			g.DrawLine(pen, 2, HeaderHeight - 1, Width - 2, HeaderHeight - 1);
		}

		Rectangle listRect = new Rectangle(0, HeaderHeight, Width, ListHeight);
		if (_players.Count == 0)
		{
			DrawEmpty(g, listRect);
		}
		else
		{
			GraphicsState state = g.Save();
			g.SetClip(listRect);
			for (int i = 0; i < _players.Count; i++)
			{
				int y = HeaderHeight + i * (CardHeight + Gap) - _scroll;
				if (y + CardHeight >= HeaderHeight && y <= Height)
				{
					DrawCard(g, new Rectangle(0, y, CardWidth, CardHeight), _players[i], i == _hover);
				}
			}
			g.Restore(state);
		}

		if (MaxScroll > 0)
		{
			DrawScrollbar(g);
		}
	}

	private void DrawEmpty(Graphics g, Rectangle listRect)
	{
		int center = listRect.Y + listRect.Height / 2 - 24;
		string title = _filtersActive ? "Nenhum jogador corresponde aos filtros" : "Aguardando jogadores...";
		string sub = _filtersActive ? "Ajuste a busca ou os filtros acima." : "Entre em uma partida para ver a lista.";
		TextRenderer.DrawText(g, title, _emptyTitleFont, new Rectangle(0, center, Width, 22), Theme.TextDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		TextRenderer.DrawText(g, sub, _emptySubFont, new Rectangle(0, center + 23, Width, 20), Theme.TextFaint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	private void DrawCard(Graphics g, Rectangle rect, PlayerRow player, bool hover)
	{
		Color accent = player.Team == Team.Impostor ? Theme.Accent : (player.Team == Team.Crew ? Theme.Teal : Theme.TextFaint);
		bool faded = player.Dead || player.Disconnected;
		Color fill;
		Color border;
		if (player.Team == Team.Impostor)
		{
			fill = faded ? Color.FromArgb(180, 36, 16, 21) : Color.FromArgb(205, 46, 18, 24);
			border = Color.FromArgb(faded ? 70 : 130, Theme.Accent);
		}
		else if (player.Team == Team.Crew)
		{
			fill = faded ? Color.FromArgb(160, 13, 24, 28) : Color.FromArgb(185, 14, 29, 33);
			border = Color.FromArgb(faded ? 38 : 78, Theme.Teal);
		}
		else
		{
			fill = Color.FromArgb(165, 17, 19, 25);
			border = Color.FromArgb(46, 255, 255, 255);
		}

		Rectangle card = new Rectangle(rect.X, rect.Y + 2, rect.Width, rect.Height - 4);
		DrawUtil.FillRounded(g, card, 12, fill);
		DrawUtil.DrawRounded(g, card, 12, hover ? DrawUtil.Alpha(accent, 190) : border, hover ? 1.4f : 1f);
		if (hover)
		{
			DrawUtil.FillRounded(g, card, 12, Color.FromArgb(10, 255, 255, 255));
		}
		DrawUtil.FillRounded(g, new Rectangle(card.X + 1, card.Y + 10, 3, card.Height - 20), 2, accent);

		int centerY = card.Y + card.Height / 2;
		Color color = GamePalette.ColorOf(player.ColorId);
		using (SolidBrush brush = new SolidBrush(faded ? DrawUtil.Alpha(color, 95) : color))
		{
			g.FillEllipse(brush, 15, centerY - 9, 18, 18);
		}
		using (Pen pen = new Pen(Color.FromArgb(95, 255, 255, 255), 1f))
		{
			g.DrawEllipse(pen, 15, centerY - 9, 18, 18);
		}
		if (player.Dead)
		{
			using Pen pen2 = new Pen(Color.FromArgb(210, 10, 11, 15), 1.8f);
			g.DrawLine(pen2, 20, centerY - 5, 28, centerY + 5);
			g.DrawLine(pen2, 28, centerY - 5, 20, centerY + 5);
		}

		int nameX = 43;
		int rightBlock = card.Right - 118;
		int nameWidth = Math.Max(30, rightBlock - nameX - 8);
		Color nameColor = player.Team == Team.Impostor
			? Color.FromArgb(255, 198, 198)
			: (faded ? Theme.TextDim : Theme.Text);
		TextRenderer.DrawText(g, DrawUtil.Trim(player.DisplayName(_streamer), 30), _nameFont, new Rectangle(nameX, card.Y + 10, nameWidth, 19), nameColor, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

		string meta = "#" + player.Id + "  •  " + player.ColorName + "  •  " + player.Role;
		TextRenderer.DrawText(g, DrawUtil.Trim(meta, 42), _metaFont, new Rectangle(nameX, card.Y + 31, nameWidth, 17), faded ? Theme.TextFaint : Theme.TextDim, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

		Rectangle badge = new Rectangle(rightBlock, card.Y + 9, 108, 21);
		DrawUtil.FillRounded(g, badge, 7, DrawUtil.Alpha(accent, player.Team == Team.Unknown ? 20 : 28));
		DrawUtil.DrawRounded(g, badge, 7, DrawUtil.Alpha(accent, player.Team == Team.Unknown ? 50 : 85), 1f);
		TextRenderer.DrawText(g, player.TeamLabel, _badgeFont, badge, player.Team == Team.Unknown ? Theme.TextFaint : accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

		Color statusColor = player.Disconnected ? Theme.Amber : (player.Dead ? Theme.TextFaint : Theme.Teal);
		int statusY = card.Y + 38;
		using (SolidBrush dot = new SolidBrush(statusColor))
		{
			g.FillEllipse(dot, rightBlock + 3, statusY + 6, 4, 4);
		}
		TextRenderer.DrawText(g, player.StatusLabel, _statusFont, new Rectangle(rightBlock + 11, statusY, 97, 16), statusColor, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	private void DrawScrollbar(Graphics g)
	{
		int top = HeaderHeight + 2;
		int height = Math.Max(1, ListHeight - 6);
		int thumb = ThumbHeight;
		int travel = Math.Max(1, height - thumb);
		int position = top + (int)((long)travel * _scroll / Math.Max(1, MaxScroll));
		DrawUtil.FillRounded(g, new Rectangle(Width - 5, top, 3, height), 2, Color.FromArgb(26, 255, 255, 255));
		DrawUtil.FillRounded(g, new Rectangle(Width - 6, position, 5, thumb), 2, Color.FromArgb(92, 255, 255, 255));
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		if (MaxScroll <= 0)
		{
			return;
		}
		_scroll += e.Delta > 0 ? -68 : 68;
		ClampScroll();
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
			Invalidate();
			return;
		}
		if (e.Button == MouseButtons.Right)
		{
			int index = HitTest(e.Location);
			_menuPlayer = index >= 0 ? _players[index] : null;
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (_dragging)
		{
			int travel = Math.Max(1, ListHeight - 6 - ThumbHeight);
			int delta = e.Y - _dragStartY;
			_scroll = _dragStartScroll + (int)((long)delta * MaxScroll / travel);
			ClampScroll();
			Invalidate();
			return;
		}
		int hover = HitTest(e.Location);
		if (hover != _hover)
		{
			_hover = hover;
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		if (!_dragging && _hover != -1)
		{
			_hover = -1;
			Invalidate();
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (_dragging)
		{
			_dragging = false;
			Invalidate();
		}
	}

	protected override void OnDoubleClick(EventArgs e)
	{
		base.OnDoubleClick(e);
		if (_hover >= 0 && _hover < _players.Count)
		{
			CopyText(_players[_hover].DisplayName(_streamer));
		}
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		ClampScroll();
		Invalidate();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_headerFont.Dispose();
			_countFont.Dispose();
			_nameFont.Dispose();
			_metaFont.Dispose();
			_badgeFont.Dispose();
			_statusFont.Dispose();
			_emptyTitleFont.Dispose();
			_emptySubFont.Dispose();
			ContextMenuStrip?.Dispose();
		}
		base.Dispose(disposing);
	}
}
