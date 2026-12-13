using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace EkranPerdesi;

internal sealed class TrayWheelHook : IDisposable
{
	private readonly NativeMethods.LowLevelMouseProc _proc;

	private readonly Func<Rectangle?> _iconRectProvider;

	private nint _hookHandle;

	private bool _disposed;

	private Rectangle? _cachedRect;

	private long _cachedRectTick = long.MinValue / 2;

	public event Action<int>? Scrolled;

	public TrayWheelHook(Func<Rectangle?> iconRectProvider)
	{
		_iconRectProvider = iconRectProvider;
		_proc = HookCallback;
	}

	public void Install()
	{
		if (_hookHandle != IntPtr.Zero)
		{
			return;
		}
		using Process process = Process.GetCurrentProcess();
		using ProcessModule processModule = process.MainModule;
		nint moduleHandle = NativeMethods.GetModuleHandle(processModule?.ModuleName);
		_hookHandle = NativeMethods.SetWindowsHookEx(14, _proc, moduleHandle, 0u);
		if (_hookHandle == IntPtr.Zero)
		{
			Log.Warn("Fare kancası kurulamadı (tepsi simgesinde tekerlekle parlaklık çalışmayacak). Win32 hata: " + Marshal.GetLastWin32Error());
		}
	}

	private nint HookCallback(int nCode, nint wParam, nint lParam)
	{
		if (nCode >= 0 && (int)wParam == 522)
		{
			Rectangle? rectangle = GetIconRectCached();
			if (rectangle.HasValue)
			{
				Rectangle valueOrDefault = rectangle.GetValueOrDefault();
				if (!valueOrDefault.IsEmpty)
				{
					NativeMethods.MSLLHOOKSTRUCT mSLLHOOKSTRUCT = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
					if (valueOrDefault.Contains(mSLLHOOKSTRUCT.pt.X, mSLLHOOKSTRUCT.pt.Y))
					{
						short num = (short)((mSLLHOOKSTRUCT.mouseData >> 16) & 0xFFFF);
						Scrolled?.Invoke((num > 0) ? 1 : (-1));
						return 1;
					}
				}
			}
		}
		return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
	}

	/// <summary>
	/// Simge konumu Explorer'a süreçler arası çağrıyla sorulur. Bunu sistemdeki HER tekerlek olayında
	/// yapmak tüm kaydırmayı yavaşlatır (ve Explorer yanıt vermezse Windows kancayı sessizce söker);
	/// bu yüzden sonuç kısa süreliğine önbelleğe alınır.
	/// </summary>
	private Rectangle? GetIconRectCached()
	{
		long now = Environment.TickCount64;
		if (now - _cachedRectTick > 1500)
		{
			_cachedRectTick = now;
			try
			{
				_cachedRect = _iconRectProvider();
			}
			catch
			{
				_cachedRect = null;
			}
		}
		return _cachedRect;
	}

	/// <summary>Kancayı söküp yeniden kurar (uyku/kilit sonrası Windows kancayı düşürmüş olabilir).</summary>
	public void Reinstall()
	{
		if (_disposed)
		{
			return;
		}
		if (_hookHandle != IntPtr.Zero)
		{
			NativeMethods.UnhookWindowsHookEx(_hookHandle);
			_hookHandle = IntPtr.Zero;
		}
		_cachedRectTick = long.MinValue / 2;
		Install();
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			if (_hookHandle != IntPtr.Zero)
			{
				NativeMethods.UnhookWindowsHookEx(_hookHandle);
				_hookHandle = IntPtr.Zero;
			}
			_disposed = true;
		}
	}
}
