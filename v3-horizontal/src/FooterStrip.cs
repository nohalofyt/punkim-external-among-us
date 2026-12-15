using System;
using System.Drawing;
using System.Windows.Forms;

namespace Punkim
{
    internal sealed class FooterStrip : Control
    {
        private readonly Image _back;
        private readonly int _backOffset;
        private readonly Font _font = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        private readonly Color _color = Color.FromArgb(125, 132, 148);

        public FooterStrip(Image back, int backOffset)
        {
            _back = back;
            _backOffset = backOffset;
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (_back != null)
            {
                g.DrawImage(_back,
                    new Rectangle(0, 0, Width, Height),
                    new Rectangle(0, _backOffset, Width, Height),
                    GraphicsUnit.Pixel);
            }

            const int textY = 18;
            TextRenderer.DrawText(g, "INS esconde / mostra o painel", _font,
                new Point(24, textY), _color);

            string version = "Vers\u00e3o 26576233";
            Size size = TextRenderer.MeasureText(version, _font);
            TextRenderer.DrawText(g, version, _font,
                new Point(Width - size.Width - 24, textY), _color);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _font != null)
                _font.Dispose();
            base.Dispose(disposing);
        }
    }
}
