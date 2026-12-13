using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Punkim;

internal sealed class SearchBox : Control
{
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

	private readonly TextBox _box;

	private bool _focused;

	public string Query => _box.Text;

	public event EventHandler SearchChanged;

	public void SetQuery(string text)
	{
		_box.Text = text ?? "";
		_box.SelectionStart = _box.TextLength;
		_box.SelectionLength = 0;
	}

	public void FocusInput()
	{
		_box.Focus();
	}

	public SearchBox()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		Height = 30;
		_box = new TextBox
		{
			BorderStyle = BorderStyle.None,
			BackColor = Color.FromArgb(18, 20, 27),
			ForeColor = Theme.Text,
			Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
			TabStop = false
		};
		_box.TextChanged += delegate
		{
			Invalidate();
			SearchChanged?.Invoke(this, EventArgs.Empty);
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
		_box.KeyDown += delegate(object sender, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Escape)
			{
				_box.Clear();
				e.SuppressKeyPress = true;
			}
		};
		Controls.Add(_box);
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		SendMessage(_box.Handle, 0x1501, (IntPtr)1, "Buscar jogador, função ou cor...");
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		if (_box != null)
		{
			_box.SetBounds(30, Math.Max(4, (Height - 18) / 2), Math.Max(10, Width - 58), 18);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
		DrawUtil.FillRounded(g, rect, 9, Color.FromArgb(150, 16, 18, 25));
		DrawUtil.DrawRounded(g, rect, 9, _focused ? Color.FromArgb(140, Theme.Accent) : Color.FromArgb(42, 255, 255, 255), 1f);

		using Pen pen = new Pen(_focused ? Theme.Accent : Theme.TextFaint, 1.4f);
		g.DrawEllipse(pen, 11, Height / 2 - 5, 8, 8);
		g.DrawLine(pen, 18, Height / 2 + 2, 22, Height / 2 + 6);

		if (_box.TextLength > 0)
		{
			Rectangle clear = new Rectangle(Width - 26, 0, 24, Height);
			using Pen pen2 = new Pen(Theme.TextFaint, 1.5f);
			int cx = clear.X + clear.Width / 2;
			int cy = Height / 2;
			g.DrawLine(pen2, cx - 4, cy - 4, cx + 4, cy + 4);
			g.DrawLine(pen2, cx + 4, cy - 4, cx - 4, cy + 4);
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button != MouseButtons.Left)
		{
			return;
		}
		if (_box.TextLength > 0 && e.X >= Width - 30)
		{
			_box.Clear();
			return;
		}
		_box.Focus();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_box.Font.Dispose();
		}
		base.Dispose(disposing);
	}
}
