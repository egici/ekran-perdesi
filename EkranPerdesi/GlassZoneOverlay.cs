using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class GlassZoneOverlay : Form
{
	private const int ZoneGap = 6;

	private const int CornerRadius = 14;

	private static readonly Color ZoneFill = Color.FromArgb(38, 130, 175, 255);

	private static readonly Color ZoneBorder = Color.FromArgb(120, 150, 200, 255);

	private static readonly Color HighlightFill = Color.FromArgb(120, 90, 150, 250);

	private static readonly Color HighlightBorder = Color.FromArgb(235, 175, 212, 255);

	private static readonly Color HighlightGlow = Color.FromArgb(90, 120, 180, 255);

	protected override bool ShowWithoutActivation => true;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 134742176;
			return createParams;
		}
	}

	public GlassZoneOverlay()
	{
		FormBorderStyle = FormBorderStyle.None;
		ShowInTaskbar = false;
		StartPosition = FormStartPosition.Manual;
		TopMost = true;
		DoubleBuffered = true;
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
	}

	private Rectangle _lastScreenBounds;

	private Rectangle _lastHighlight;

	private Rectangle[]? _lastZones;

	public void Render(Rectangle screenBounds, IReadOnlyList<Rectangle> zones, Rectangle highlight)
	{
		if (!IsHandleCreated)
		{
			CreateControl();
		}
		// Sürükleme sırasında 90 ms'de bir çağrılır; görüntü değişmediyse tam ekran bitmap'i
		// yeniden üretip yüklemeyelim (1080p'de çağrı başına ~8 MB kopya + GDI nesneleri).
		Rectangle[] zoneArray = System.Linq.Enumerable.ToArray(zones);
		if (Visible && _lastZones != null && screenBounds == _lastScreenBounds && highlight == _lastHighlight && _lastZones.AsSpan().SequenceEqual(zoneArray))
		{
			return;
		}
		_lastScreenBounds = screenBounds;
		_lastHighlight = highlight;
		_lastZones = zoneArray;
		if (!Visible)
		{
			Show();
		}
		NativeMethods.SetWindowPos(Handle, NativeMethods.HwndTopMost, screenBounds.X, screenBounds.Y, screenBounds.Width, screenBounds.Height, 80u);
		using Bitmap bitmap = Compose(screenBounds, zones, highlight);
		Push(bitmap, screenBounds.Location);
	}

	public void HideOverlay()
	{
		if (Visible)
		{
			Hide();
		}
		_lastZones = null;
	}

	private static Bitmap Compose(Rectangle screenBounds, IReadOnlyList<Rectangle> zones, Rectangle highlight)
	{
		Bitmap bitmap = new Bitmap(Math.Max(1, screenBounds.Width), Math.Max(1, screenBounds.Height), PixelFormat.Format32bppArgb);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			graphics.Clear(Color.Transparent);
			using SolidBrush brush = new SolidBrush(ZoneFill);
			using Pen pen = new Pen(ZoneBorder, 1.5f);
			foreach (Rectangle zone in zones)
			{
				Rectangle bounds = ToLocal(zone, screenBounds.Location);
				if (bounds.Width > 0 && bounds.Height > 0)
				{
					using GraphicsPath path = RoundedRect(bounds, 14);
					graphics.FillPath(brush, path);
					graphics.DrawPath(pen, path);
				}
			}
			if (!highlight.IsEmpty)
			{
				Rectangle bounds2 = ToLocal(highlight, screenBounds.Location);
				if (bounds2.Width > 0 && bounds2.Height > 0)
				{
					using Pen pen2 = new Pen(HighlightGlow, 6f);
					using SolidBrush brush2 = new SolidBrush(HighlightFill);
					using Pen pen3 = new Pen(HighlightBorder, 2.5f);
					using GraphicsPath path2 = RoundedRect(bounds2, 14);
					graphics.DrawPath(pen2, path2);
					graphics.FillPath(brush2, path2);
					graphics.DrawPath(pen3, path2);
				}
			}
		}
		Premultiply(bitmap);
		return bitmap;
	}

	private static Rectangle ToLocal(Rectangle zone, Point origin)
	{
		Rectangle result = new Rectangle(zone.X - origin.X, zone.Y - origin.Y, zone.Width, zone.Height);
		result.Inflate(-6, -6);
		return result;
	}

	private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
	{
		int num = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
		GraphicsPath graphicsPath = new GraphicsPath();
		if (num <= 1)
		{
			graphicsPath.AddRectangle(bounds);
			return graphicsPath;
		}
		Rectangle rect = new Rectangle(bounds.Location, new Size(num, num));
		graphicsPath.AddArc(rect, 180f, 90f);
		rect.X = bounds.Right - num;
		graphicsPath.AddArc(rect, 270f, 90f);
		rect.Y = bounds.Bottom - num;
		graphicsPath.AddArc(rect, 0f, 90f);
		rect.X = bounds.Left;
		graphicsPath.AddArc(rect, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	private void Push(Bitmap bitmap, Point origin)
	{
		nint dC = NativeMethods.GetDC(IntPtr.Zero);
		nint num = NativeMethods.CreateCompatibleDC(dC);
		nint hbitmap = bitmap.GetHbitmap(Color.FromArgb(0));
		nint hObject = NativeMethods.SelectObject(num, hbitmap);
		try
		{
			NativeMethods.SIZE psize = new NativeMethods.SIZE(bitmap.Width, bitmap.Height);
			NativeMethods.POINT pptSrc = new NativeMethods.POINT(0, 0);
			NativeMethods.POINT pptDst = new NativeMethods.POINT(origin.X, origin.Y);
			NativeMethods.BLENDFUNCTION pblend = new NativeMethods.BLENDFUNCTION
			{
				BlendOp = 0,
				BlendFlags = 0,
				SourceConstantAlpha = byte.MaxValue,
				AlphaFormat = 1
			};
			NativeMethods.UpdateLayeredWindow(Handle, dC, ref pptDst, ref psize, num, ref pptSrc, 0, ref pblend, 2);
		}
		finally
		{
			NativeMethods.SelectObject(num, hObject);
			NativeMethods.DeleteObject(hbitmap);
			NativeMethods.DeleteDC(num);
			NativeMethods.ReleaseDC(IntPtr.Zero, dC);
		}
	}

	private static void Premultiply(Bitmap bitmap)
	{
		Rectangle rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
		BitmapData bitmapData = bitmap.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
		try
		{
			int num = Math.Abs(bitmapData.Stride) * bitmapData.Height;
			byte[] array = new byte[num];
			Marshal.Copy(bitmapData.Scan0, array, 0, num);
			for (int i = 0; i < num; i += 4)
			{
				byte b = array[i + 3];
				if (b == byte.MaxValue || b == 0)
				{
					if (b == 0)
					{
						array[i] = (array[i + 1] = (array[i + 2] = 0));
					}
				}
				else
				{
					array[i] = (byte)(array[i] * b / 255);
					array[i + 1] = (byte)(array[i + 1] * b / 255);
					array[i + 2] = (byte)(array[i + 2] * b / 255);
				}
			}
			Marshal.Copy(array, 0, bitmapData.Scan0, num);
		}
		finally
		{
			bitmap.UnlockBits(bitmapData);
		}
	}
}
