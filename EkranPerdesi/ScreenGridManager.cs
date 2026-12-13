using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class ScreenGridManager : IDisposable
{
	private readonly AppSettings _settings;

	private readonly Func<Rectangle?> _maskBoundsProvider;

	private readonly GlassZoneOverlay _overlay = new GlassZoneOverlay();

	public ScreenGridManager(AppSettings settings, Func<Rectangle?> maskBoundsProvider)
	{
		_settings = settings;
		_maskBoundsProvider = maskBoundsProvider;
	}

	public IReadOnlyList<ScreenGridZoneGroup> GetZoneGroups()
	{
		return (from geometry in GetGeometries()
			select new ScreenGridZoneGroup($"{geometry.Screen.DeviceName} - {geometry.Layout.Columns}x{geometry.Layout.Rows}", geometry.Zones)).ToArray();
	}

	public bool TryGetZone(string deviceName, int zoneIndex, out ScreenGridZone zone)
	{
		foreach (ScreenGridGeometry geometry in GetGeometries())
		{
			if (string.Equals(geometry.Screen.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
			{
				ScreenGridZone screenGridZone = geometry.Zones.FirstOrDefault((ScreenGridZone candidate) => candidate.Index == zoneIndex);
				if (screenGridZone.Index != 0)
				{
					zone = screenGridZone;
					return true;
				}
			}
		}
		zone = default;
		return false;
	}

	public bool TryGetZoneAtCursor(Point cursor, out ScreenGridZone zone)
	{
		foreach (ScreenGridGeometry geometry in GetGeometries())
		{
			if (!geometry.Screen.Bounds.Contains(cursor))
			{
				continue;
			}
			foreach (ScreenGridZone zone2 in geometry.Zones)
			{
				if (zone2.Bounds.Contains(cursor))
				{
					zone = zone2;
					return true;
				}
			}
		}
		zone = default;
		return false;
	}

	public void ShowZonesAtCursor(Point cursor, ScreenGridZone? highlight)
	{
		foreach (ScreenGridGeometry geometry in GetGeometries())
		{
			if (geometry.Screen.Bounds.Contains(cursor))
			{
				_overlay.Render(geometry.Screen.Bounds, geometry.Zones.Select((ScreenGridZone candidate) => candidate.Bounds).ToArray(), highlight?.Bounds ?? Rectangle.Empty);
				return;
			}
		}
		HideGuide();
	}

	public IReadOnlyList<ScreenGridZone> GetZonesForMonitorAt(Point cursor)
	{
		foreach (ScreenGridGeometry geometry in GetGeometries())
		{
			if (geometry.Screen.Bounds.Contains(cursor))
			{
				return geometry.Zones;
			}
		}
		return Array.Empty<ScreenGridZone>();
	}

	public void AutoArrangeMonitorAt(Point cursor, nint ownHandle)
	{
		IReadOnlyList<ScreenGridZone> zonesForMonitorAt = GetZonesForMonitorAt(cursor);
		if (zonesForMonitorAt.Count != 0)
		{
			List<nint> manageableWindowsOnMonitor = WindowGuard.GetManageableWindowsOnMonitor(Screen.FromPoint(cursor).Bounds, ownHandle);
			int num = Math.Min(manageableWindowsOnMonitor.Count, zonesForMonitorAt.Count);
			for (int i = 0; i < num; i++)
			{
				WindowGuard.MoveWindowToBounds(manageableWindowsOnMonitor[i], zonesForMonitorAt[i].Bounds);
			}
			HideGuide();
		}
	}

	public bool TryGetDirectionalZone(nint hWnd, GridDirection direction, out ScreenGridZone zone)
	{
		zone = default;
		if (!WindowGuard.TryGetWindowBounds(hWnd, out var bounds))
		{
			return false;
		}
		Screen monitor = Screen.FromRectangle(bounds);
		ScreenGridGeometry screenGridGeometry = GetGeometries().FirstOrDefault((ScreenGridGeometry candidate) => string.Equals(candidate.Screen.DeviceName, monitor.DeviceName, StringComparison.OrdinalIgnoreCase));
		if (screenGridGeometry == null)
		{
			return false;
		}
		Point point = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
		double num = double.MaxValue;
		bool flag = false;
		ScreenGridZone screenGridZone = default;
		foreach (ScreenGridZone zone2 in screenGridGeometry.Zones)
		{
			Point point2 = new Point(zone2.Bounds.Left + zone2.Bounds.Width / 2, zone2.Bounds.Top + zone2.Bounds.Height / 2);
			if (direction switch
			{
				GridDirection.Left => point2.X < point.X - 4, 
				GridDirection.Right => point2.X > point.X + 4, 
				GridDirection.Up => point2.Y < point.Y - 4, 
				GridDirection.Down => point2.Y > point.Y + 4, 
				_ => false, 
			})
			{
				double num2 = point2.X - point.X;
				double num3 = point2.Y - point.Y;
				double num4 = num2 * num2 + num3 * num3;
				if (num4 < num)
				{
					num = num4;
					screenGridZone = zone2;
					flag = true;
				}
			}
		}
		if (flag)
		{
			zone = screenGridZone;
		}
		return flag;
	}

	/// <summary>
	/// 1.2.1: Ctrl+Alt+Ok için hedef dikdörtgen. Önce pencerenin bulunduğu ekrandaki komşu ızgara
	/// bölgesine bakılır (eski davranış). O yönde bölge yoksa (ızgaranın kenarı ya da o ekranda ızgara
	/// kapalı) o yöndeki KOMŞU EKRANA geçilir: orada ızgara varsa pencereye en yakın bölge, yoksa
	/// pencere aynı göreli konum ve boyutla o ekranın çalışma alanına taşınır. Eskiden üst üste dizili
	/// ekranlarda "yukarı" hiçbir şey yapmıyordu, çünkü arama yalnızca aynı ekranın içindeydi.
	/// </summary>
	public bool TryGetDirectionalTarget(nint hWnd, GridDirection direction, out Rectangle target, out bool plainScreenMove)
	{
		target = Rectangle.Empty;
		plainScreenMove = false;
		if (TryGetDirectionalZone(hWnd, direction, out var zone))
		{
			target = zone.Bounds;
			return true;
		}
		if (!WindowGuard.TryGetWindowBounds(hWnd, out var visible))
		{
			return false;
		}
		Screen current = Screen.FromRectangle(visible);
		Point center = new Point(visible.Left + visible.Width / 2, visible.Top + visible.Height / 2);
		Screen? neighbor = FindNeighborScreen(current, center, direction);
		if (neighbor == null)
		{
			return false;
		}
		ScreenGridGeometry? geometry = GetGeometries().FirstOrDefault((ScreenGridGeometry candidate) => string.Equals(candidate.Screen.DeviceName, neighbor.DeviceName, StringComparison.OrdinalIgnoreCase));
		if (geometry != null && geometry.Zones.Count > 0)
		{
			double best = double.MaxValue;
			foreach (ScreenGridZone candidate2 in geometry.Zones)
			{
				double distance = DistanceSquared(center, candidate2.Bounds);
				if (distance < best)
				{
					best = distance;
					target = candidate2.Bounds;
				}
			}
			return true;
		}
		// Izgarasız ekran: görünen çerçeve değil pencere dikdörtgeni kullanılır; yoksa görünmez kenarlık
		// payı (Windows 10/11'de ~7 px) her geçişte pencereyi biraz küçültürdü.
		Rectangle window = visible;
		if (NativeMethods.GetWindowRect(hWnd, out var lpRect))
		{
			window = lpRect.ToRectangle();
		}
		Rectangle from = current.WorkingArea;
		Rectangle to = neighbor.WorkingArea;
		plainScreenMove = true;
		if (NativeMethods.IsZoomed(hWnd))
		{
			// Ekranı kaplamış pencere: hedef ekranda makul bir "geri yükleme" boyutu; çağıran yeniden büyütür.
			target = Rectangle.Inflate(to, -to.Width / 10, -to.Height / 10);
			return true;
		}
		int width = Math.Min(window.Width, to.Width);
		int height = Math.Min(window.Height, to.Height);
		double fx = (from.Width > window.Width) ? Math.Clamp((double)(window.Left - from.Left) / (from.Width - window.Width), 0.0, 1.0) : 0.0;
		double fy = (from.Height > window.Height) ? Math.Clamp((double)(window.Top - from.Top) / (from.Height - window.Height), 0.0, 1.0) : 0.0;
		target = new Rectangle(to.Left + (int)Math.Round(fx * (to.Width - width)), to.Top + (int)Math.Round(fy * (to.Height - height)), width, height);
		return true;
	}

	/// <summary>Verilen yönde, bu ekranın tümüyle ötesinde kalan ekranlardan pencereye en yakını.</summary>
	private static Screen? FindNeighborScreen(Screen current, Point windowCenter, GridDirection direction)
	{
		const int Tolerance = 8;
		Rectangle own = current.Bounds;
		Screen? result = null;
		double best = double.MaxValue;
		foreach (Screen screen in Screen.AllScreens)
		{
			if (string.Equals(screen.DeviceName, current.DeviceName, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			Rectangle other = screen.Bounds;
			if (!(direction switch
			{
				GridDirection.Left => other.Right <= own.Left + Tolerance, 
				GridDirection.Right => other.Left >= own.Right - Tolerance, 
				GridDirection.Up => other.Bottom <= own.Top + Tolerance, 
				GridDirection.Down => other.Top >= own.Bottom - Tolerance, 
				_ => false, 
			}))
			{
				continue;
			}
			double distance = DistanceSquared(windowCenter, other);
			if (distance < best)
			{
				best = distance;
				result = screen;
			}
		}
		return result;
	}

	private static double DistanceSquared(Point point, Rectangle rectangle)
	{
		double dx = Math.Max(Math.Max(rectangle.Left - point.X, 0), point.X - rectangle.Right);
		double dy = Math.Max(Math.Max(rectangle.Top - point.Y, 0), point.Y - rectangle.Bottom);
		return dx * dx + dy * dy;
	}

	public void HideGuide()
	{
		_overlay.HideOverlay();
	}

	public void MoveWindowToZone(nint hWnd, ScreenGridZone zone)
	{
		WindowGuard.MoveWindowToBounds(hWnd, zone.Bounds);
		HideGuide();
	}

	public void Dispose()
	{
		_overlay.Dispose();
	}

	private IReadOnlyList<ScreenGridGeometry> GetGeometries()
	{
		Rectangle? maskBounds = _maskBoundsProvider();
		return (from screen in Screen.AllScreens
			orderby screen.Bounds.Left, screen.Bounds.Top
			select ScreenZoneCalculator.Calculate(screen, _settings, maskBounds) into geometry
			where geometry != null
			select geometry).Cast<ScreenGridGeometry>().ToArray();
	}
}
