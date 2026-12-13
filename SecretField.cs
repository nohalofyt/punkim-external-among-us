using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Punkim;

internal sealed class SecretField : Control
{
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

	private readonly TextBox _box;

	private readonly Font _labelFont;

	private bool _focused;

	private bool _masked = true;

	public string Url
	{
		get => _box.Text.Trim();
		set => _box.Text = value ?? "";
	}

	public event EventHandler UrlChanged;

	public SecretField()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		Height = 64;
		_labelFont = new Font("Segoe UI", 7f, FontStyle.Bold);
		_box = new TextBox
		{
			BorderStyle = BorderStyle.None,
			BackColor = Color.FromArgb(18, 20, 27),
			ForeColor = Theme.Text,
			Font = new Font("Segoe UI", 8f, FontStyle.Regular),
			PasswordChar = '●',
			TabStop = false
		};
		_box.TextChanged += delegate
		{
			Invalidate();
			UrlChanged?.Invoke(this, EventArgs.Empty);
		};
		_box.GotFocus += delegate
		{
			_focused = true;
			Invalidate();
		};
		_box.LostFocus += delegate
		{
			_focused = false;
			Invalidate();
		};
		Controls.Add(_box);
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		SendMessage(_box.Handle, 0x1501, (IntPtr)1, "https://discord.com/api/webhooks/...");
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		if (_box != null)
		{
			_box.SetBounds(12, 33, Math.Max(10, Width - 58), 19);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		TextRenderer.DrawText(g, "URL DO WEBHOOK", _labelFont, new Rectangle(2, 2, Width - 4, 14), Theme.TextFaint, TextFormatFlags.NoPadding);
		Rectangle rect = new Rectangle(0, 20, Width - 1, Height - 18);
		DrawUtil.FillRounded(g, rect, 9, Color.FromArgb(150, 16, 18, 25));
		DrawUtil.DrawRounded(g, rect, 9, _focused ? Color.FromArgb(140, Theme.Accent) : Color.FromArgb(42, 255, 255, 255), 1f);

		int cx = Width - 24;
		int cy = 20 + (Height - 18) / 2;
		using Pen pen = new Pen(_masked ? Theme.TextFaint : Theme.Accent, 1.3f);
		g.DrawArc(pen, cx - 8, cy - 5, 16, 10, 200, 140);
		g.DrawArc(pen, cx - 8, cy - 5, 16, 10, 20, 140);
		if (_masked)
		{
			g.DrawLine(pen, cx - 7, cy + 5, cx + 7, cy - 5);
		}
		using SolidBrush brush = new SolidBrush(_masked ? Theme.TextFaint : Theme.Accent);
		g.FillEllipse(brush, cx - 2, cy - 2, 4, 4);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button != MouseButtons.Left)
		{
			return;
		}
		if (e.X >= Width - 40)
		{
			_masked = !_masked;
			_box.PasswordChar = _masked ? '●' : '\0';
			Invalidate();
			return;
		}
		_box.Focus();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_labelFont.Dispose();
			_box.Font.Dispose();
		}
		base.Dispose(disposing);
	}
}
