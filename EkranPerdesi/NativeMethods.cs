using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace EkranPerdesi;

internal static class NativeMethods
{
	public delegate bool EnumWindowsProc(nint hWnd, nint lParam);

	public delegate nint LowLevelKeyboardProc(int nCode, nint wParam, nint lParam);

	public delegate nint LowLevelMouseProc(int nCode, nint wParam, nint lParam);

	public struct POINT(int x, int y)
	{
		public int X = x;

		public int Y = y;
	}

	public struct SIZE(int cx, int cy)
	{
		public int Cx = cx;

		public int Cy = cy;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	public struct BLENDFUNCTION
	{
		public byte BlendOp;

		public byte BlendFlags;

		public byte SourceConstantAlpha;

		public byte AlphaFormat;
	}

	public struct KBDLLHOOKSTRUCT
	{
		public uint vkCode;

		public uint scanCode;

		public uint flags;

		public uint time;

		public nint dwExtraInfo;
	}

	public struct MSLLHOOKSTRUCT
	{
		public POINT pt;

		public uint mouseData;

		public uint flags;

		public uint time;

		public nint dwExtraInfo;
	}

	public struct NOTIFYICONIDENTIFIER
	{
		public int cbSize;

		public nint hWnd;

		public uint uID;

		public Guid guidItem;
	}

	public struct APPBARDATA
	{
		public int cbSize;

		public nint hWnd;

		public int uCallbackMessage;

		public uint uEdge;

		public RECT rc;

		public nint lParam;
	}

	public struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;

		public static RECT FromRectangle(Rectangle rectangle)
		{
			return new RECT
			{
				Left = rectangle.Left,
				Top = rectangle.Top,
				Right = rectangle.Right,
				Bottom = rectangle.Bottom
			};
		}

		public readonly Rectangle ToRectangle()
		{
			return Rectangle.FromLTRB(Left, Top, Right, Bottom);
		}
	}

	public static readonly nint HwndTopMost = new IntPtr(-1);

	public const int WmActivate = 6;

	public const int WmWindowPosChanged = 71;

	public const int WmDisplayChange = 126;

	public const int WmNchitTest = 132;

	public const int WmHotKey = 786;

	public const int HtTransparent = -1;

	public const int GwlExStyle = -20;

	public const int WsExTransparent = 32;

	public const int WsExNoActivate = 134217728;

	public const long WsExToolWindow = 128L;

	public const int SwRestore = 9;

	public const uint SwpNoZOrder = 4u;

	public const uint SwpNoActivate = 16u;

	public const uint SwpShowWindow = 64u;

	public const uint SwpAsyncWindowPos = 16384u;

	public const uint AbmNew = 0u;

	public const uint AbmRemove = 1u;

	public const uint AbmQueryPos = 2u;

	public const uint AbmSetPos = 3u;

	public const uint AbmActivate = 6u;

	public const uint AbmWindowPosChanged = 9u;

	public const int AbnPosChanged = 1;

	public const uint AbeLeft = 0u;

	public const uint ModAlt = 1u;

	public const uint ModControl = 2u;

	public const uint ModShift = 4u;

	public const uint ModNoRepeat = 16384u;

	public const int DwmwaUseImmersiveDarkMode = 20;

	public const int DwmwaExtendedFrameBounds = 9;

	public const int WsExLayered = 524288;

	public const int UlwAlpha = 2;

	public const byte AcSrcOver = 0;

	public const byte AcSrcAlpha = 1;

	public const int DwmwaSystemBackdropType = 38;

	public const int WhKeyboardLl = 13;

	public const int WmKeyDown = 256;

	public const int WmKeyUp = 257;

	public const int WmSysKeyDown = 260;

	public const int WmSysKeyUp = 261;

	public const int VkControl = 17;

	public const int VkLControl = 162;

	public const int VkRControl = 163;

	public const int WhMouseLl = 14;

	public const int WmMouseWheel = 522;

	// --- 1.2.0 ile eklenenler ---

	public const int WmSysCommand = 274;

	public const int ScClose = 61536;

	public const int WmPowerBroadcast = 536;

	public const int PbtApmResumeSuspend = 7;

	public const int PbtApmResumeAutomatic = 18;

	public const int WmDpiChanged = 736;

	public const int WmWtsSessionChange = 689;

	public const int WtsConsoleConnect = 1;

	public const int WtsRemoteConnect = 3;

	public const int WtsSessionUnlock = 8;

	public const int VkRMenu = 165;

	public const uint GuiInMoveSize = 2u;

	public const int DwmwaCloaked = 14;

	public const int ErrorHotKeyAlreadyRegistered = 1409;

	public struct GUITHREADINFO
	{
		public int cbSize;

		public uint flags;

		public nint hwndActive;

		public nint hwndFocus;

		public nint hwndCapture;

		public nint hwndMenuOwner;

		public nint hwndMoveSize;

		public nint hwndCaret;

		public RECT rcCaret;
	}

	[DllImport("user32.dll")]
	public static extern short GetAsyncKeyState(int vKey);

	[DllImport("user32.dll")]
	public static extern uint MapVirtualKeyEx(uint uCode, uint uMapType, nint dwhkl);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int ToUnicodeEx(uint wVirtKey, uint wScanCode, byte[] lpKeyState, [Out] char[] pwszBuff, int cchBuff, uint wFlags, nint dwhkl);

	[DllImport("user32.dll")]
	public static extern int GetKeyboardLayoutList(int nBuff, [Out] nint[]? lpList);

	[DllImport("user32.dll")]
	public static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

	[DllImport("user32.dll")]
	public static extern bool ShowWindowAsync(nint hWnd, int nCmdShow);

	[DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
	public static extern int DwmGetWindowAttributeInt(nint hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

	[DllImport("wtsapi32.dll", SetLastError = true)]
	public static extern bool WTSRegisterSessionNotification(nint hWnd, int dwFlags);

	[DllImport("wtsapi32.dll", SetLastError = true)]
	public static extern bool WTSUnRegisterSessionNotification(nint hWnd);

	[DllImport("user32.dll")]
	public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, nint lParam);

	[DllImport("user32.dll")]
	public static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	public static extern uint GetWindowThreadProcessId(nint hWnd, out int processId);

	[DllImport("user32.dll")]
	public static extern bool IsWindowVisible(nint hWnd);

	[DllImport("user32.dll")]
	public static extern bool IsIconic(nint hWnd);

	[DllImport("user32.dll")]
	public static extern bool IsZoomed(nint hWnd);

	[DllImport("user32.dll")]
	public static extern bool ShowWindow(nint hWnd, int nCmdShow);

	[DllImport("user32.dll")]
	public static extern bool GetWindowRect(nint hWnd, out RECT lpRect);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool UnregisterHotKey(nint hWnd, int id);

	[DllImport("dwmapi.dll")]
	public static extern int DwmGetWindowAttribute(nint hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

	[DllImport("dwmapi.dll")]
	public static extern int DwmSetWindowAttribute(nint hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool DestroyIcon(nint hIcon);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

	[DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern nint CreateDC(string lpszDriver, string lpszDevice, string? lpszOutput, nint lpInitData);

	[DllImport("gdi32.dll", SetLastError = true)]
	public static extern bool DeleteDC(nint hdc);

	[DllImport("gdi32.dll", SetLastError = true)]
	public static extern bool GetDeviceGammaRamp(nint hdc, [Out] ushort[] ramp);

	[DllImport("gdi32.dll", SetLastError = true)]
	public static extern bool SetDeviceGammaRamp(nint hdc, ushort[] ramp);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(nint hWnd, StringBuilder lpClassName, int nMaxCount);

	public static string GetClassName(nint hWnd)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		GetClassName(hWnd, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
	private static extern nint GetWindowLongPtr64(nint hWnd, int nIndex);

	[DllImport("user32.dll", EntryPoint = "GetWindowLong", SetLastError = true)]
	private static extern nint GetWindowLongPtr32(nint hWnd, int nIndex);

	public static nint GetWindowLongPtr(nint hWnd, int nIndex)
	{
		if (IntPtr.Size != 8)
		{
			return GetWindowLongPtr32(hWnd, nIndex);
		}
		return GetWindowLongPtr64(hWnd, nIndex);
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern int RegisterWindowMessage(string lpString);

	[DllImport("shell32.dll", SetLastError = true)]
	public static extern nint SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

	[DllImport("user32.dll")]
	public static extern nint GetDC(nint hWnd);

	[DllImport("user32.dll")]
	public static extern int ReleaseDC(nint hWnd, nint hDC);

	[DllImport("gdi32.dll")]
	public static extern nint CreateCompatibleDC(nint hdc);

	[DllImport("gdi32.dll")]
	public static extern nint SelectObject(nint hdc, nint hObject);

	[DllImport("gdi32.dll")]
	public static extern bool DeleteObject(nint hObject);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool UpdateLayeredWindow(nint hwnd, nint hdcDst, ref POINT pptDst, ref SIZE psize, nint hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern nint SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, nint hMod, uint dwThreadId);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern nint SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, nint hMod, uint dwThreadId);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool UnhookWindowsHookEx(nint hhk);

	[DllImport("user32.dll")]
	public static extern nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern nint GetModuleHandle(string? lpModuleName);

	[DllImport("shell32.dll", SetLastError = true)]
	public static extern int Shell_NotifyIconGetRect(ref NOTIFYICONIDENTIFIER identifier, out RECT iconLocation);
}
