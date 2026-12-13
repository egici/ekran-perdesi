using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace EkranPerdesi;

internal static class WindowGuard
{
	private const int IgnoredEdgeOverlapPixels = 64;

	public static void KeepWindowsOutOf(Rectangle blockedBounds, nint ownHandle)
	{
		Rectangle screenBounds = Screen.FromRectangle(blockedBounds).Bounds;
		Rectangle allowedBounds = new Rectangle(blockedBounds.Right, screenBounds.Top, Math.Max(1, screenBounds.Right - blockedBounds.Right), screenBounds.Height);
		NativeMethods.EnumWindows((nint hWnd, nint _) =>
		{
			if (ShouldSkipWindow(hWnd, ownHandle))
			{
				return true;
			}
			if (!TryGetWindowBounds(hWnd, out var bounds))
			{
				return true;
			}
			if (bounds.Width <= 40 || bounds.Height <= 40)
			{
				return true;
			}
			if (!screenBounds.IntersectsWith(bounds) || !blockedBounds.IntersectsWith(bounds) || !HasMeaningfulBlockedOverlap(bounds, blockedBounds, screenBounds))
			{
				return true;
			}
			MoveIntoAllowedBounds(hWnd, bounds, allowedBounds);
			return true;
		}, IntPtr.Zero);
	}

	public static bool CanManageWindow(nint hWnd, nint ownHandle)
	{
		if (hWnd != IntPtr.Zero)
		{
			return !ShouldSkipWindow(hWnd, ownHandle);
		}
		return false;
	}

	public static nint GetForegroundManageableWindow(nint ownHandle)
	{
		nint foregroundWindow = NativeMethods.GetForegroundWindow();
		if (!CanManageWindow(foregroundWindow, ownHandle))
		{
			return IntPtr.Zero;
		}
		return foregroundWindow;
	}

	public static List<nint> GetManageableWindowsOnMonitor(Rectangle monitorBounds, nint ownHandle)
	{
		List<nint> result = new List<nint>();
		NativeMethods.EnumWindows((nint hWnd, nint _) =>
		{
			if (ShouldSkipWindow(hWnd, ownHandle))
			{
				return true;
			}
			if (!TryGetWindowBounds(hWnd, out var bounds) || bounds.Width <= 80 || bounds.Height <= 80)
			{
				return true;
			}
			Point pt = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
			if (monitorBounds.Contains(pt))
			{
				result.Add(hWnd);
			}
			return true;
		}, IntPtr.Zero);
		return result;
	}

	public static void MoveWindowToBounds(nint hWnd, Rectangle bounds)
	{
		if (NativeMethods.IsZoomed(hWnd))
		{
			NativeMethods.ShowWindow(hWnd, 9);
		}
		NativeMethods.SetWindowPos(hWnd, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Width, bounds.Height, 16404u);
	}

	private static bool ShouldSkipWindow(nint hWnd, nint ownHandle)
	{
		if (hWnd == ownHandle || !NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd))
		{
			return true;
		}
		NativeMethods.GetWindowThreadProcessId(hWnd, out var processId);
		if (processId == Environment.ProcessId)
		{
			return true;
		}
		// Gizlenmiş (cloaked) pencereler: başka sanal masaüstündekiler, askıdaki UWP uygulamaları.
		// IsWindowVisible bunlar için true döner ama ekranda değillerdir; taşımayalım.
		if (NativeMethods.DwmGetWindowAttributeInt(hWnd, 14, out var cloaked, 4) == 0 && cloaked != 0)
		{
			return true;
		}
		bool flag;
		switch (NativeMethods.GetClassName(hWnd))
		{
		case "Progman":
		case "WorkerW":
		case "Shell_TrayWnd":
		case "Shell_SecondaryTrayWnd":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return true;
		}
		return (((IntPtr)NativeMethods.GetWindowLongPtr(hWnd, -20)).ToInt64() & 0x80) != 0;
	}

	private static void MoveIntoAllowedBounds(nint hWnd, Rectangle rect, Rectangle allowedBounds)
	{
		int num = Math.Min(rect.Width, allowedBounds.Width);
		int num2 = Math.Min(rect.Height, allowedBounds.Height);
		int num3 = Math.Max(rect.Left, allowedBounds.Left);
		int num4 = Math.Max(rect.Top, allowedBounds.Top);
		if (num3 + num > allowedBounds.Right)
		{
			num3 = allowedBounds.Right - num;
		}
		if (num4 + num2 > allowedBounds.Bottom)
		{
			num4 = allowedBounds.Bottom - num2;
		}
		num3 = Math.Max(num3, allowedBounds.Left);
		num4 = Math.Max(num4, allowedBounds.Top);
		if (NativeMethods.IsZoomed(hWnd))
		{
			// Zaman uyumsuz: bu yol 700 ms'de bir çalışır; yanıt vermeyen (donmuş) bir pencere
			// ShowWindow ile arayüz iş parçacığımızı (ve klavye/fare kancalarını) kilitlemesin.
			NativeMethods.ShowWindowAsync(hWnd, 9);
		}
		NativeMethods.SetWindowPos(hWnd, IntPtr.Zero, num3, num4, num, num2, 16404u);
	}

	public static bool TryGetWindowBounds(nint hWnd, out Rectangle bounds)
	{
		if (NativeMethods.DwmGetWindowAttribute(hWnd, 9, out var pvAttribute, Marshal.SizeOf<NativeMethods.RECT>()) == 0)
		{
			bounds = pvAttribute.ToRectangle();
			return true;
		}
		if (NativeMethods.GetWindowRect(hWnd, out var lpRect))
		{
			bounds = lpRect.ToRectangle();
			return true;
		}
		bounds = Rectangle.Empty;
		return false;
	}

	private static bool HasMeaningfulBlockedOverlap(Rectangle windowBounds, Rectangle blockedBounds, Rectangle targetScreenBounds)
	{
		Rectangle rectangle = Rectangle.Intersect(windowBounds, blockedBounds);
		if (rectangle.IsEmpty)
		{
			return false;
		}
		Point pt = new Point(windowBounds.Left + windowBounds.Width / 2, windowBounds.Top + windowBounds.Height / 2);
		if (!targetScreenBounds.Contains(pt) && rectangle.Width <= 64)
		{
			return false;
		}
		return true;
	}
}
