using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Punkim;

internal static class DrawUtil
{
	public static GraphicsPath RoundedRect(Rectangle rect, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		if (radius <= 0)
		{
			graphicsPath.AddRectangle(rect);
			return graphicsPath;
		}
		int num = radius * 2;
		if (num > rect.Width)
		{
			num = rect.Width;
		}
		if (num > rect.Height)
		{
			num = rect.Height;
		}
		graphicsPath.AddArc(rect.X, rect.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(rect.Right - num, rect.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(rect.Right - num, rect.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(rect.X, rect.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void FillRounded(Graphics g, Rectangle rect, int radius, Color color)
	{
		using GraphicsPath path = RoundedRect(rect, radius);
		using SolidBrush brush = new SolidBrush(color);
		g.FillPath(brush, path);
	}

	public static void DrawRounded(Graphics g, Rectangle rect, int radius, Color color, float width)
	{
		using GraphicsPath path = RoundedRect(rect, radius);
		using Pen pen = new Pen(color, width);
		g.DrawPath(pen, path);
	}

	public static Color Alpha(Color color, int alpha)
	{
		return Color.FromArgb(alpha, color.R, color.G, color.B);
	}

	public static Color Mix(Color a, Color b, float amount)
	{
		amount = Math.Max(0f, Math.Min(1f, amount));
		return Color.FromArgb(
			(int)(a.R + (b.R - a.R) * amount),
			(int)(a.G + (b.G - a.G) * amount),
			(int)(a.B + (b.B - a.B) * amount));
	}

	public static string Trim(string text, int max)
	{
		if (text == null)
		{
			return "";
		}
		if (text.Length <= max)
		{
			return text;
		}
		return text.Substring(0, Math.Max(0, max - 1)) + "…";
	}

	public static void FillGlow(Graphics g, Rectangle rect, Color color, int alpha)
	{
		using GraphicsPath path = new GraphicsPath();
		path.AddEllipse(rect);
		using PathGradientBrush brush = new PathGradientBrush(path);
		brush.CenterColor = Color.FromArgb(alpha, color.R, color.G, color.B);
		brush.SurroundColors = new[] { Color.FromArgb(0, color.R, color.G, color.B) };
		g.FillPath(brush, path);
	}
}
