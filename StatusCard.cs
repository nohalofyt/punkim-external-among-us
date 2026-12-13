using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Punkim;

internal sealed class StatusCard : Control
{
	private GamePhase _phase;

	private string _status = "";

	private string _detail = "";

	private string _stats = "";

	private bool _partial;

	private DateTime _updated;

	private readonly Font _titleFont;

	private readonly Font _statusFont;

	private readonly Font _smallFont;

	public StatusCard()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		_titleFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
		_statusFont = new Font("Segoe UI", 9f, FontStyle.Regular);
		_smallFont = new Font("Segoe UI", 7.25f, FontStyle.Regular);
	}

	public void SetData(GamePhase phase, string status, string detail, bool partial, DateTime updated, string stats)
	{
		_phase = phase;
		_status = status ?? "";
		_detail = detail ?? "";
		_partial = partial;
		_updated = updated;
		_stats = stats ?? "";
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
		Color color = PhaseColor(_phase);
		DrawUtil.FillRounded(g, rect, 14, Color.FromArgb(196, 10, 12, 17));
		DrawUtil.DrawRounded(g, rect, 14, Color.FromArgb(48, 255, 255, 255), 1f);
		DrawUtil.FillRounded(g, new Rectangle(1, 12, 3, Height - 24), 2, color);

		TextRenderer.DrawText(g, PhaseTitle(_phase), _titleFont, new Rectangle(17, 8, Width - 58, 14), color, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

		int dotX = Width - 21;
		int dotY = 15;
		using (SolidBrush halo = new SolidBrush(DrawUtil.Alpha(color, 40)))
		using (SolidBrush core = new SolidBrush(color))
		{
			g.FillEllipse(halo, dotX - 7, dotY - 7, 14, 14);
			g.FillEllipse(core, dotX - 3, dotY - 3, 6, 6);
		}

		string line = _status;
		if (!string.IsNullOrEmpty(_detail))
		{
			line = line.Length == 0 ? _detail : line + "  •  " + _detail;
		}
		TextRenderer.DrawText(g, line, _statusFont, new Rectangle(17, 23, Width - 34, 20), Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

		string bottom = _stats;
		if (_partial)
		{
			bottom = string.IsNullOrEmpty(bottom) ? "dados parciais" : bottom + "  •  dados parciais";
		}
		Color bottomColor = _partial ? Theme.Amber : Theme.TextFaint;
		TextRenderer.DrawText(g, bottom, _smallFont, new Rectangle(17, 47, Width - 34, 14), bottomColor, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	private static string PhaseTitle(GamePhase phase)
	{
		return phase switch
		{
			GamePhase.Disconnected => "DESCONECTADO",
			GamePhase.Unsupported => "VERSÃO NÃO RECONHECIDA",
			GamePhase.Menu => "MENU",
			GamePhase.Lobby => "SALA DE ESPERA",
			GamePhase.Loading => "CARREGANDO",
			GamePhase.Playing => "EM PARTIDA",
			GamePhase.Meeting => "REUNIÃO",
			GamePhase.Ended => "PARTIDA ENCERRADA",
			_ => "STATUS"
		};
	}

	private static Color PhaseColor(GamePhase phase)
	{
		return phase switch
		{
			GamePhase.Playing => Theme.Teal,
			GamePhase.Meeting => Theme.Accent,
			GamePhase.Lobby => Theme.Blue,
			GamePhase.Loading => Theme.Amber,
			GamePhase.Ended => Theme.Purple,
			GamePhase.Unsupported => Theme.Amber,
			_ => Theme.TextFaint
		};
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_titleFont.Dispose();
			_statusFont.Dispose();
			_smallFont.Dispose();
		}
		base.Dispose(disposing);
	}
}
