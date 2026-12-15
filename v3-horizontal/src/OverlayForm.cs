using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Punkim
{
    internal sealed class OverlayForm : Form
    {
        private static readonly Color Magic = Color.FromArgb(1, 2, 3);

        private readonly Timer _syncTimer;
        private readonly Timer _paintTimer;
        private readonly Font _nameFont;
        private IntPtr _gameWindow = IntPtr.Zero;
        private int _gameProcessId;

        public Snapshot Snapshot;

        public bool Active;
        public bool EspEnabled = true;
        public bool NamesEnabled = true;
        public bool LightEnabled = true;
        public bool ShowDead;
        public bool ShowDisconnected = true;
        public bool OnlyImpostors;
        public bool TrackAll = true;
        public HashSet<int> TrackedIds;

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Magic;
            TransparencyKey = Magic;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);

            _nameFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);

            _syncTimer = new Timer();
            _syncTimer.Interval = 500;
            _syncTimer.Tick += delegate { SyncToGame(); };

            _paintTimer = new Timer();
            _paintTimer.Interval = 33;
            _paintTimer.Tick += delegate
            {
                if (Visible)
                    Invalidate();
            };

            Shown += delegate
            {
                NativeMethods.MakeClickThrough(Handle);
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.MakeClickThrough(Handle);
            _syncTimer.Start();
            _paintTimer.Start();
            SyncToGame();
        }

        public int GameProcessId
        {
            get { return _gameProcessId; }
            set
            {
                if (_gameProcessId == value)
                    return;
                _gameProcessId = value;
                _gameWindow = IntPtr.Zero;
                SyncToGame();
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED |
                              NativeMethods.WS_EX_TRANSPARENT |
                              NativeMethods.WS_EX_TOOLWINDOW |
                              NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        private void SyncToGame()
        {
            if (!Active || _gameProcessId == 0)
            {
                Hide();
                return;
            }

            if (_gameWindow == IntPtr.Zero || !NativeMethods.IsWindowVisible(_gameWindow))
                _gameWindow = NativeMethods.FindGameWindow(_gameProcessId);

            if (_gameWindow == IntPtr.Zero || NativeMethods.IsIconic(_gameWindow))
            {
                Hide();
                return;
            }

            Rectangle rect;
            Point origin;
            if (!NativeMethods.GetGameClientRect(_gameWindow, out rect, out origin))
            {
                Hide();
                return;
            }

            if (Bounds.X != origin.X || Bounds.Y != origin.Y ||
                ClientSize.Width != rect.Width || ClientSize.Height != rect.Height)
            {
                SetBounds(origin.X, origin.Y, rect.Width, rect.Height);
            }

            if (!Visible)
                Show();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Magic);

            Snapshot snap = Snapshot;
            if (!EspEnabled || snap == null || !snap.EspReady || !snap.HasLocal)
                return;
            if (snap.Phase != GamePhase.Playing &&
                snap.Phase != GamePhase.Meeting &&
                snap.Phase != GamePhase.Lobby)
                return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            float width = ClientSize.Width;
            float height = ClientSize.Height;
            if (width < 100f || height < 100f)
                return;

            float pixelsPerUnit = height / (2f * GameOffsets.DefaultOrthoSize);
            float nameOffset = height * 0.128f;
            float halfWidth = height * 0.0324f;
            float boxHeight = height * 0.111f;
            float localX = snap.LocalX;
            float localY = snap.LocalY;

            for (int i = 0; i < snap.Players.Count; i++)
            {
                PlayerRow row = snap.Players[i];
                if (row.IsLocal || !row.HasPosition)
                    continue;
                if (row.Disconnected && !ShowDisconnected)
                    continue;
                if (row.Dead && !ShowDead)
                    continue;
                if (OnlyImpostors && row.Team != Team.Impostor)
                    continue;

                float x = width * 0.5f + (row.X - localX) * pixelsPerUnit;
                float y = height * 0.5f - (row.Y - localY) * pixelsPerUnit;

                string label = row.Name;
                if (string.IsNullOrEmpty(label))
                    continue;

                Color color;
                if (row.Team == Team.Impostor)
                    color = Color.FromArgb(255, 82, 94);
                else if (row.Dead)
                    color = Color.FromArgb(150, 158, 170);
                else
                    color = Color.FromArgb(240, 246, 255);

                bool tracked = TrackAll || (TrackedIds != null && TrackedIds.Contains(row.Id));
                bool highlight = tracked && !TrackAll;
                Color markerColor = highlight ? Color.FromArgb(245, 190, 92) : color;

                bool onScreen = x >= 0f && x <= width && y >= 0f && y <= height;
                if (!onScreen)
                {
                    if (LightEnabled || highlight)
                        DrawOffscreen(g, NamesEnabled || highlight ? label : null,
                            markerColor, x, y, width, height);
                    continue;
                }

                if (LightEnabled)
                {
                    float boxTop = y - boxHeight;
                    using (Pen shadow = new Pen(Color.FromArgb(170, 0, 0, 0), 3.4f))
                        g.DrawRectangle(shadow, x - halfWidth + 1f, boxTop + 1f,
                            halfWidth * 2f, boxHeight);
                    using (Pen box = new Pen(Color.FromArgb(235, markerColor), 2.2f))
                        g.DrawRectangle(box, x - halfWidth, boxTop, halfWidth * 2f, boxHeight);
                    using (SolidBrush marker = new SolidBrush(Color.FromArgb(230, markerColor)))
                        g.FillEllipse(marker, x - 4f, y - 4f, 8f, 8f);
                }

                if (highlight)
                {
                    using (Pen ring = new Pen(Color.FromArgb(245, 190, 92), 1.6f))
                        g.DrawEllipse(ring, x - 9f, y - 9f, 18f, 18f);
                }

                if (!NamesEnabled && !highlight)
                    continue;

                Size textSize = TextRenderer.MeasureText(label, _nameFont);
                int padX = Math.Max(8, (int)(height * 0.019f));
                int left = (int)Math.Round(x - textSize.Width * 0.5f);
                int top = (int)Math.Round(y - nameOffset);
                left = Math.Max(2, Math.Min((int)width - textSize.Width - 2, left));
                top = Math.Max(2, Math.Min((int)height - textSize.Height - 2, top));
                using (SolidBrush back = new SolidBrush(Color.Black))
                    g.FillRectangle(back, left - padX, top - 2,
                        textSize.Width + padX * 2, textSize.Height + 4);
                TextRenderer.DrawText(g, label, _nameFont, new Point(left, top),
                    highlight ? Color.FromArgb(245, 190, 92) : color);
            }
        }

        private void DrawOffscreen(Graphics g, string label, Color color,
            float x, float y, float width, float height)
        {
            float cx = width * 0.5f;
            float cy = height * 0.5f;
            float dx = x - cx;
            float dy = y - cy;
            if (Math.Abs(dx) < 0.01f && Math.Abs(dy) < 0.01f)
                return;

            float margin = 18f;
            float rx = cx - margin;
            float ry = cy - margin;
            float tx = Math.Abs(dx) > 0.01f ? rx / Math.Abs(dx) : float.MaxValue;
            float ty = Math.Abs(dy) > 0.01f ? ry / Math.Abs(dy) : float.MaxValue;
            float t = Math.Min(tx, ty);
            float px = cx + dx * t;
            float py = cy + dy * t;
            float angle = (float)Math.Atan2(dy, dx);

            float size = 11f;
            PointF tip = new PointF(px + (float)Math.Cos(angle) * size, py + (float)Math.Sin(angle) * size);
            PointF a = new PointF(px + (float)Math.Cos(angle + 2.5f) * size, py + (float)Math.Sin(angle + 2.5f) * size);
            PointF b = new PointF(px + (float)Math.Cos(angle - 2.5f) * size, py + (float)Math.Sin(angle - 2.5f) * size);
            using (SolidBrush arrow = new SolidBrush(Color.FromArgb(235, color)))
                g.FillPolygon(arrow, new PointF[] { tip, a, b });

            if (string.IsNullOrEmpty(label))
                return;

            Size textSize = TextRenderer.MeasureText(label, _nameFont);
            float left = px - textSize.Width * 0.5f;
            float top = py - textSize.Height * 0.5f;
            if (px < width * 0.3f) left = px + 14f;
            else if (px > width * 0.7f) left = px - textSize.Width - 14f;
            if (py < height * 0.3f) top = py + 14f;
            else if (py > height * 0.7f) top = py - textSize.Height - 14f;
            left = Math.Max(2f, Math.Min(width - textSize.Width - 2f, left));
            top = Math.Max(2f, Math.Min(height - textSize.Height - 2f, top));

            using (SolidBrush back = new SolidBrush(Color.FromArgb(205, 0, 0, 0)))
                g.FillRectangle(back, left - 4f, top - 1f, textSize.Width + 8f, textSize.Height + 2f);
            TextRenderer.DrawText(g, label, _nameFont,
                new Point((int)Math.Round(left), (int)Math.Round(top)), color);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_syncTimer != null) _syncTimer.Dispose();
                if (_paintTimer != null) _paintTimer.Dispose();
                if (_nameFont != null) _nameFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
