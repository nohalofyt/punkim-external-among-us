using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Punkim
{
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
            if (object.ReferenceEquals(_players, players))
                return;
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
