using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace EkranPerdesi;

internal static class MenuGlyph
{
	private const int Size = 16;

	private static readonly Dictionary<int, Image> SwatchCache = new Dictionary<int, Image>();

	private static readonly Dictionary<int, Image> AppCache = new Dictionary<int, Image>();

	private static Image? _screen;

	private static Image? _brightness;

	private static Image? _palette;

	private static Image? _zone;

	private static Image? _grid;

	private static Image? _moveWindow;

	private static Image? _width;

	private static Image? _opacity;

	private static Image? _pin;

	private static Image? _guard;

	private static Image? _refresh;

	private static Image? _reset;

	private static Image? _exit;

	private static Image? _startup;

	public static Image App(Color color)
	{
		if (AppCache.TryGetValue(color.ToArgb(), out Image value))
		{
			return value;
		}
		Bitmap bitmap = Draw((Graphics g) =>
		{
			using SolidBrush brush = new SolidBrush(color);
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb(30, 30, 34));
			using SolidBrush brush3 = new SolidBrush(Color.FromArgb(210, Color.White));
			g.FillEllipse(brush2, 1, 1, 14, 14);
			g.FillRectangle(brush, 4, 4, 4, 8);
			g.FillRectangle(brush3, 9, 4, 3, 8);
		});
		AppCache[color.ToArgb()] = bitmap;
		return bitmap;
	}

	public static Image Screen()
	{
		return _screen ?? (_screen = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(70, 130, 210), 1.7f);
			g.DrawRectangle(pen, 2, 3, 12, 8);
			g.DrawLine(pen, 6, 13, 10, 13);
			g.DrawLine(pen, 8, 11, 8, 13);
		}));
	}

	public static Image Brightness()
	{
		return _brightness ?? (_brightness = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(245, 158, 11), 1.4f);
			using SolidBrush brush = new SolidBrush(Color.FromArgb(245, 158, 11));
			g.FillEllipse(brush, 5, 5, 6, 6);
			for (int i = 0; i < 8; i++)
			{
				double num = Math.PI * 2.0 * (double)i / 8.0;
				double num2 = 8.0 + Math.Cos(num) * 5.0;
				double num3 = 8.0 + Math.Sin(num) * 5.0;
				double num4 = 8.0 + Math.Cos(num) * 7.0;
				double num5 = 8.0 + Math.Sin(num) * 7.0;
				g.DrawLine(pen, (float)num2, (float)num3, (float)num4, (float)num5);
			}
		}));
	}

	public static Image Palette()
	{
		return _palette ?? (_palette = Draw((Graphics g) =>
		{
			using SolidBrush brush = new SolidBrush(Color.FromArgb(37, 99, 235));
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb(245, 158, 11));
			using SolidBrush brush3 = new SolidBrush(Color.FromArgb(220, 38, 38));
			g.FillEllipse(brush, 2, 2, 12, 12);
			g.FillEllipse(Brushes.White, 5, 4, 2, 2);
			g.FillEllipse(brush2, 9, 5, 3, 3);
			g.FillEllipse(brush3, 6, 9, 3, 3);
		}));
	}

	public static Image Zone()
	{
		return _zone ?? (_zone = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(110, 110, 118), 1.4f);
			using SolidBrush brush = new SolidBrush(Color.FromArgb(45, 45, 50));
			g.DrawRectangle(pen, 2, 3, 12, 10);
			g.FillRectangle(brush, 2, 3, 6, 10);
		}));
	}

	public static Image Grid()
	{
		return _grid ?? (_grid = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(99, 102, 241), 1.2f);
			g.DrawRectangle(pen, 2, 2, 12, 12);
			g.DrawLine(pen, 6, 2, 6, 14);
			g.DrawLine(pen, 10, 2, 10, 14);
			g.DrawLine(pen, 2, 6, 14, 6);
			g.DrawLine(pen, 2, 10, 14, 10);
		}));
	}

	public static Image MoveWindow()
	{
		return _moveWindow ?? (_moveWindow = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(14, 165, 233), 1.4f);
			g.DrawRectangle(pen, 2, 3, 7, 6);
			g.DrawLine(pen, 9, 11, 13, 11);
			g.DrawLine(pen, 13, 11, 11, 9);
			g.DrawLine(pen, 13, 11, 11, 13);
			g.DrawLine(pen, 7, 8, 13, 11);
		}));
	}

	public static Image Width()
	{
		return _width ?? (_width = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(99, 102, 241), 1.5f);
			g.DrawLine(pen, 3, 8, 13, 8);
			g.DrawLine(pen, 3, 8, 6, 5);
			g.DrawLine(pen, 3, 8, 6, 11);
			g.DrawLine(pen, 13, 8, 10, 5);
			g.DrawLine(pen, 13, 8, 10, 11);
		}));
	}

	public static Image Opacity()
	{
		return _opacity ?? (_opacity = Draw((Graphics g) =>
		{
			using SolidBrush brush = new SolidBrush(Color.FromArgb(90, 90, 96));
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb(180, 180, 190));
			g.FillEllipse(brush, 3, 3, 10, 10);
			g.FillPie(brush2, 3, 3, 10, 10, 90, 180);
		}));
	}

	public static Image Pin()
	{
		return _pin ?? (_pin = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(34, 197, 94), 1.7f);
			g.DrawLine(pen, 8, 2, 8, 14);
			g.DrawLine(pen, 5, 5, 11, 5);
			g.DrawLine(pen, 4, 8, 12, 8);
		}));
	}

	public static Image Guard()
	{
		return _guard ?? (_guard = Draw((Graphics g) =>
		{
			using SolidBrush brush = new SolidBrush(Color.FromArgb(34, 197, 94));
			Point[] points = new Point[6]
			{
				new Point(8, 2),
				new Point(13, 4),
				new Point(12, 10),
				new Point(8, 14),
				new Point(4, 10),
				new Point(3, 4)
			};
			g.FillPolygon(brush, points);
		}));
	}

	public static Image Refresh()
	{
		return _refresh ?? (_refresh = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(14, 165, 233), 1.7f);
			g.DrawArc(pen, 3, 3, 10, 10, 40, 280);
			g.DrawLine(pen, 12, 4, 13, 8);
			g.DrawLine(pen, 12, 4, 8, 4);
		}));
	}

	public static Image Reset()
	{
		return _reset ?? (_reset = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(14, 165, 233), 1.5f);
			g.DrawLine(pen, 4, 8, 7, 11);
			g.DrawLine(pen, 7, 11, 12, 5);
		}));
	}

	public static Image Exit()
	{
		return _exit ?? (_exit = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(239, 68, 68), 1.8f);
			g.DrawLine(pen, 4, 4, 12, 12);
			g.DrawLine(pen, 12, 4, 4, 12);
		}));
	}

	public static Image Startup()
	{
		return _startup ?? (_startup = Draw((Graphics g) =>
		{
			using Pen pen = new Pen(Color.FromArgb(34, 197, 94), 1.7f);
			g.DrawLine(pen, 8, 2, 8, 9);
			g.DrawArc(pen, 3, 4, 10, 10, 300, 300);
		}));
	}

	public static Image Swatch(Color color)
	{
		if (SwatchCache.TryGetValue(color.ToArgb(), out Image value))
		{
			return value;
		}
		Bitmap bitmap = Draw((Graphics g) =>
		{
			using SolidBrush brush = new SolidBrush(color);
			using Pen pen = new Pen(Color.FromArgb(80, 80, 85));
			g.FillRectangle(brush, 3, 3, 10, 10);
			g.DrawRectangle(pen, 3, 3, 10, 10);
		});
		SwatchCache[color.ToArgb()] = bitmap;
		return bitmap;
	}

	private static Bitmap Draw(Action<Graphics> draw)
	{
		Bitmap bitmap = new Bitmap(16, 16);
		using Graphics graphics = Graphics.FromImage(bitmap);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.Clear(Color.Transparent);
		draw(graphics);
		return bitmap;
	}
}
