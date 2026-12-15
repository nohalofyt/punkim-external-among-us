using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Punkim
{
    internal sealed class RadarForm : Form
    {
        internal static readonly string[] MapNames = new string[]
        {
            "The Skeld", "Mira HQ", "Polus", "The Airship", "The Fungle"
        };

        internal static readonly RectangleF[] MapBounds = new RectangleF[]
        {
            new RectangleF(-27f, -18f, 54f, 36f),
            new RectangleF(-20f, -13f, 40f, 26f),
            new RectangleF(-28f, -28f, 56f, 52f),
            new RectangleF(-36f, -24f, 72f, 48f),
            new RectangleF(-28f, -24f, 56f, 48f)
        };

        private static readonly Color Bg = Color.FromArgb(8, 9, 13);
        private static readonly Color Fg = Color.FromArgb(238, 240, 245);
        private static readonly Color FgDim = Color.FromArgb(166, 172, 184);
        private static readonly Color FgFaint = Color.FromArgb(112, 118, 132);
        private static readonly Color Accent = Color.FromArgb(235, 72, 84);
        private static readonly Color Teal = Color.FromArgb(62, 214, 178);
        private static readonly Color Border = Color.FromArgb(56, 60, 74);

        private readonly ComboBox _map;
        private readonly TrackList _trackList;
        private readonly Font _titleFont;
        private readonly Font _smallFont;
        private readonly Font _tinyFont;
        private readonly Rectangle _mapRect = new Rectangle(16, 72, 328, 328);
        private Snapshot _snapshot;

        public RadarForm()
        {
            Text = "RASTREADOR";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Bg;
            ClientSize = new Size(360, 620);
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);

            _titleFont = new Font("Segoe UI", 13f, FontStyle.Bold);
            _smallFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _tinyFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);

            _map = new ComboBox();
            _map.DropDownStyle = ComboBoxStyle.DropDownList;
            _map.FlatStyle = FlatStyle.Flat;
            _map.BackColor = Color.FromArgb(22, 26, 36);
            _map.ForeColor = Fg;
            _map.Font = _smallFont;
            _map.Bounds = new Rectangle(60, 33, 170, 24);
            _map.Items.AddRange(MapNames);
            _map.SelectedIndex = 0;
            _map.SelectedIndexChanged += delegate { Invalidate(); };
            Controls.Add(_map);

            Label close = new Label();
            close.Text = "x";
            close.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            close.ForeColor = FgDim;
            close.Bounds = new Rectangle(330, 9, 20, 20);
            close.TextAlign = ContentAlignment.MiddleCenter;
            close.Cursor = Cursors.Hand;
            close.Click += delegate { Hide(); };
            Controls.Add(close);

            _trackList = new TrackList();
            _trackList.Bounds = new Rectangle(16, 430, 328, 120);
            _trackList.SelectionChanged += delegate { Invalidate(); };
            Controls.Add(_trackList);

            Button all = MakeButton("Todos", 16, 560, 96);
            all.Click += delegate { _trackList.SelectAll(); Invalidate(); };
            Controls.Add(all);

            Button none = MakeButton("Ningu\u00e9m", 120, 560, 96);
            none.Click += delegate { _trackList.SelectNone(); Invalidate(); };
            Controls.Add(none);

            Button hide = MakeButton("Fechar", 272, 560, 72);
            hide.Click += delegate { Hide(); };
            Controls.Add(hide);

            UpdateRegion();
        }

        public void UpdateSnapshot(Snapshot snapshot)
        {
            if (object.ReferenceEquals(_snapshot, snapshot))
                return;
            _snapshot = snapshot;
            _trackList.SetPlayers(snapshot == null ? null : snapshot.Players);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x84)
            {
                long lp = m.LParam.ToInt64();
                int x = (short)(lp & 0xFFFF);
                int y = (short)((lp >> 16) & 0xFFFF);
                Point p = PointToClient(new Point(x, y));
                if (p.Y >= 0 && p.Y < 30)
                    m.Result = (IntPtr)2;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (LinearGradientBrush bg = new LinearGradientBrush(ClientRectangle,
                Color.FromArgb(11, 12, 18), Bg, LinearGradientMode.Vertical))
                g.FillRectangle(bg, ClientRectangle);

            using (Pen border = new Pen(Border))
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            TextRenderer.DrawText(g, "RASTREADOR", _titleFont, new Point(16, 8), Fg);
            TextRenderer.DrawText(g, "MAPA", _tinyFont, new Point(16, 38), FgFaint);
            using (Pen accent = new Pen(Color.FromArgb(150, Accent), 2f))
                g.DrawLine(accent, 16f, 63f, Width - 16f, 63f);

            DrawMap(g);

            TextRenderer.DrawText(g, "JOGADORES", _smallFont, new Point(16, 408), Teal);
            TextRenderer.DrawText(g, "Clique para escolher quem rastrear.",
                _tinyFont, new Point(16, 596), FgFaint);
        }

        private void DrawMap(Graphics g)
        {
            Rectangle rect = _mapRect;
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(13, 15, 21)))
                g.FillRectangle(fill, rect);
            using (Pen border = new Pen(Border))
                g.DrawRectangle(border, rect);

            using (Pen grid = new Pen(Color.FromArgb(26, 255, 255, 255)))
            {
                for (int i = 1; i < 8; i++)
                {
                    int x = rect.Left + rect.Width * i / 8;
                    int y = rect.Top + rect.Height * i / 8;
                    g.DrawLine(grid, x, rect.Top, x, rect.Bottom);
                    g.DrawLine(grid, rect.Left, y, rect.Right, y);
                }
            }

            int mapIndex = _map.SelectedIndex < 0 ? 0 : _map.SelectedIndex;
            TextRenderer.DrawText(g, MapNames[mapIndex], _tinyFont,
                new Point(rect.Left + 8, rect.Top + 6), FgFaint);

            if (_snapshot == null || _snapshot.Players == null)
                return;

            RectangleF world = MapBounds[mapIndex];
            for (int i = 0; i < _snapshot.Players.Count; i++)
            {
                PlayerRow p = _snapshot.Players[i];
                if (!p.HasPosition)
                    continue;

                bool tracked = _trackList.TrackAll || _trackList.Tracked.Contains(p.Id);
                if (!tracked && !p.IsLocal)
                    continue;

                float sx = rect.Left + (p.X - world.Left) / world.Width * rect.Width;
                float sy = rect.Bottom - (p.Y - world.Top) / world.Height * rect.Height;
                sx = Math.Max(rect.Left + 5f, Math.Min(rect.Right - 5f, sx));
                sy = Math.Max(rect.Top + 5f, Math.Min(rect.Bottom - 5f, sy));

                Color color;
                if (p.IsLocal)
                    color = Color.White;
                else if (p.Team == Team.Impostor)
                    color = Accent;
                else if (p.Dead)
                    color = FgFaint;
                else
                    color = Teal;

                using (SolidBrush dot = new SolidBrush(color))
                    g.FillEllipse(dot, sx - 4f, sy - 4f, 8f, 8f);

                if (p.IsLocal)
                {
                    using (Pen ring = new Pen(Color.White, 1.4f))
                        g.DrawEllipse(ring, sx - 7f, sy - 7f, 14f, 14f);
                }
                else if (tracked)
                {
                    string label = ShortName(p.Name);
                    if (label.Length > 0)
                        TextRenderer.DrawText(g, label, _tinyFont,
                            new Point((int)sx + 6, (int)sy - 8),
                            Color.FromArgb(210, color));
                }
            }
        }

        private static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "";
            int space = name.IndexOf(' ');
            string s = space > 0 ? name.Substring(0, space) : name;
            return s.Length > 8 ? s.Substring(0, 8) : s;
        }

        private Button MakeButton(string text, int x, int y, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.Bounds = new Rectangle(x, y, width, 28);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 35, 48);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(40, 46, 62);
            button.BackColor = Color.FromArgb(18, 21, 30);
            button.ForeColor = Fg;
            button.Font = _smallFont;
            button.Cursor = Cursors.Hand;
            return button;
        }

        private void UpdateRegion()
        {
            using (GraphicsPath path = RoundedRect(
                new Rectangle(0, 0, Width, Height), 14))
                Region = new Region(path);
        }

        private static GraphicsPath RoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_titleFont != null) _titleFont.Dispose();
                if (_smallFont != null) _smallFont.Dispose();
                if (_tinyFont != null) _tinyFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class TrackList : Control
    {
        private const int RowHeight = 26;

        private readonly Font _nameFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        private readonly Font _metaFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        private List<PlayerRow> _players = new List<PlayerRow>();
        private int _scroll;
        private int _hover = -1;

        public bool TrackAll = true;
        public readonly HashSet<int> Tracked = new HashSet<int>();
        public event EventHandler SelectionChanged;

        public TrackList()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(14, 16, 22);
        }

        public void SetPlayers(List<PlayerRow> players)
        {
            _players = players == null ? new List<PlayerRow>() : players;

            List<int> missing = new List<int>();
            foreach (int id in Tracked)
            {
                bool found = false;
                for (int i = 0; i < _players.Count; i++)
                    if (_players[i].Id == id) { found = true; break; }
                if (!found) missing.Add(id);
            }
            for (int i = 0; i < missing.Count; i++) Tracked.Remove(missing[i]);

            if (TrackAll)
            {
                Tracked.Clear();
                for (int i = 0; i < _players.Count; i++) Tracked.Add(_players[i].Id);
            }

            ClampScroll();
            Invalidate();
        }

        public void SelectAll()
        {
            TrackAll = true;
            Tracked.Clear();
            for (int i = 0; i < _players.Count; i++) Tracked.Add(_players[i].Id);
            RaiseSelectionChanged();
        }

        public void SelectNone()
        {
            TrackAll = false;
            Tracked.Clear();
            RaiseSelectionChanged();
        }

        private void RaiseSelectionChanged()
        {
            if (SelectionChanged != null)
                SelectionChanged(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bg = new SolidBrush(BackColor))
                g.FillRectangle(bg, ClientRectangle);
            using (Pen border = new Pen(Color.FromArgb(56, 60, 74)))
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            if (_players.Count == 0)
            {
                TextRenderer.DrawText(g, "Sem jogadores na sala.", _metaFont,
                    new Point(10, 10), Color.FromArgb(112, 118, 132));
                return;
            }

            int first = _scroll / RowHeight;
            int y = -(_scroll % RowHeight);
            for (int i = first; i < _players.Count && y < Height; i++)
            {
                PlayerRow p = _players[i];
                if (i == _hover)
                    using (SolidBrush hover = new SolidBrush(Color.FromArgb(22, 26, 36)))
                        g.FillRectangle(hover, 1, y + 1, Width - 2, RowHeight - 2);

                bool on = Tracked.Contains(p.Id);
                Rectangle box = new Rectangle(10, y + 8, 12, 12);
                using (Pen boxPen = new Pen(on ? Color.FromArgb(62, 214, 178)
                                               : Color.FromArgb(90, 96, 110), 1.4f))
                    g.DrawRectangle(boxPen, box);
                if (on)
                    using (SolidBrush check = new SolidBrush(Color.FromArgb(62, 214, 178)))
                        g.FillRectangle(check, box.X + 3, box.Y + 3, 6, 6);

                Color dot;
                if (p.IsLocal) dot = Color.White;
                else if (p.Team == Team.Impostor) dot = Color.FromArgb(235, 72, 84);
                else if (p.Dead) dot = Color.FromArgb(112, 118, 132);
                else dot = Color.FromArgb(62, 214, 178);
                using (SolidBrush dotBrush = new SolidBrush(dot))
                    g.FillEllipse(dotBrush, 30, y + 10, 8, 8);

                TextRenderer.DrawText(g, p.Name == null ? "???" : p.Name, _nameFont,
                    new Point(44, y + 4), Color.FromArgb(238, 240, 245));

                string meta;
                if (p.IsLocal) meta = "voc\u00ea";
                else if (p.Team == Team.Impostor) meta = "impostor";
                else if (p.Dead) meta = "morto";
                else meta = p.Role == null ? "tripulante" : p.Role;
                int metaWidth = TextRenderer.MeasureText(meta, _metaFont).Width;
                TextRenderer.DrawText(g, meta, _metaFont,
                    new Point(Width - 8 - metaWidth, y + 6),
                    Color.FromArgb(140, 148, 164));

                y += RowHeight;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int row = (e.Y + _scroll) / RowHeight;
            if (row != _hover)
            {
                _hover = row;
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
            int row = (e.Y + _scroll) / RowHeight;
            if (row < 0 || row >= _players.Count)
                return;

            int id = _players[row].Id;
            if (TrackAll)
            {
                TrackAll = false;
                Tracked.Clear();
                Tracked.Add(id);
            }
            else if (!Tracked.Remove(id))
            {
                Tracked.Add(id);
                if (Tracked.Count == _players.Count)
                    TrackAll = true;
            }
            RaiseSelectionChanged();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll -= e.Delta / 120 * RowHeight;
            ClampScroll();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ClampScroll();
        }

        private void ClampScroll()
        {
            int max = _players.Count * RowHeight - Height;
            if (max < 0) max = 0;
            if (_scroll > max) _scroll = max;
            if (_scroll < 0) _scroll = 0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_nameFont != null) _nameFont.Dispose();
                if (_metaFont != null) _metaFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
