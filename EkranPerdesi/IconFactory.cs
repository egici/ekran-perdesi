using System.Drawing;
using System.Drawing.Drawing2D;

namespace EkranPerdesi;

internal static class IconFactory
{
	public static Icon CreateTrayIcon(ThemePalette theme)
	{
		using Bitmap bitmap = new Bitmap(32, 32);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			graphics.Clear(Color.Transparent);
			using SolidBrush brush = new SolidBrush(Color.FromArgb(28, 28, 32));
			using SolidBrush brush2 = new SolidBrush(theme.AccentColor);
			using SolidBrush brush3 = new SolidBrush(Color.FromArgb(230, Color.White));
			using SolidBrush brush4 = new SolidBrush(Color.FromArgb(210, Color.Black));
			graphics.FillEllipse(brush, 1, 1, 30, 30);
			graphics.FillPie(brush2, 4, 4, 24, 24, -90, 220);
			graphics.FillRectangle(brush4, 7, 8, 9, 16);
			graphics.FillRectangle(brush3, 18, 8, 5, 16);
		}
		nint hicon = bitmap.GetHicon();
		try
		{
			using Icon icon = Icon.FromHandle(hicon);
			return (Icon)icon.Clone();
		}
		finally
		{
			NativeMethods.DestroyIcon(hicon);
		}
	}
}
