using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EkranPerdesi;

internal sealed class KeyboardHook : IDisposable
{
	private const long DoubleTapThresholdMs = 400L;

	private readonly NativeMethods.LowLevelKeyboardProc _proc;

	private nint _hookHandle;

	private long _lastCtrlDownTick;

	private bool _ctrlIsDown;

	private bool _disposed;

	public event Action? DoubleControlTapped;

	/// <summary>
	/// Ctrl+SOL Alt+tuş kısayolları (sanal tuş kodu -> eylem). RegisterHotKey, AltGr'yi (= Ctrl+Alt)
	/// ayırt edemediği için AltGr ile karakter üreten tuşlar burada, kanca içinde ele alınır:
	/// sağ Alt (AltGr) basılıysa tuşa dokunulmaz ve karakter normal şekilde yazılır.
	/// Eylemler kanca içinden çağrılır; hızlı dönmeli (BeginInvoke kullanın).
	/// </summary>
	private readonly System.Collections.Generic.Dictionary<int, Action> _leftAltHotKeys = new System.Collections.Generic.Dictionary<int, Action>();

	private int _hotKeyHeld;

	public bool IsInstalled => _hookHandle != IntPtr.Zero;

	public void SetLeftAltHotKey(int virtualKey, Action action)
	{
		_leftAltHotKeys[virtualKey] = action;
	}

	public void ClearLeftAltHotKeys()
	{
		_leftAltHotKeys.Clear();
	}

	public KeyboardHook()
	{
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
		_hookHandle = NativeMethods.SetWindowsHookEx(13, _proc, moduleHandle, 0u);
		if (_hookHandle == IntPtr.Zero)
		{
			Log.Warn("Klavye kancası kurulamadı (çift Ctrl ile otomatik dizme çalışmayacak). Win32 hata: " + Marshal.GetLastWin32Error());
		}
	}

	private nint HookCallback(int nCode, nint wParam, nint lParam)
	{
		if (nCode >= 0)
		{
			int num = (int)wParam;
			int vkCode = (int)Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam).vkCode;
			if (_leftAltHotKeys.Count > 0 && _leftAltHotKeys.TryGetValue(vkCode, out Action? hotKeyAction))
			{
				if (num == 257 || num == 261)
				{
					if (_hotKeyHeld == vkCode)
					{
						_hotKeyHeld = 0;
					}
				}
				else if (IsDown(17) && IsDown(18) && !IsDown(165) && !IsDown(16) && !IsDown(91) && !IsDown(92))
				{
					// Ctrl + (sol) Alt + tuş: kısayol. Tuşu yut; basılı tutma tekrarlarını yok say.
					if (_hotKeyHeld != vkCode)
					{
						_hotKeyHeld = vkCode;
						hotKeyAction();
					}
					return 1;
				}
			}
			if ((vkCode == 17 || (uint)(vkCode - 162) <= 1u) ? true : false)
			{
				if ((num == 256 || num == 260) ? true : false)
				{
					HandleControlDown();
				}
				else if ((num == 257 || num == 261) ? true : false)
				{
					_ctrlIsDown = false;
				}
			}
		}
		return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
	}

	private static bool IsDown(int virtualKey)
	{
		return (NativeMethods.GetAsyncKeyState(virtualKey) & 0x8000) != 0;
	}

	private void HandleControlDown()
	{
		if (!_ctrlIsDown)
		{
			_ctrlIsDown = true;
			long tickCount = Environment.TickCount64;
			if (tickCount - _lastCtrlDownTick <= 400)
			{
				_lastCtrlDownTick = 0L;
				DoubleControlTapped?.Invoke();
			}
			else
			{
				_lastCtrlDownTick = tickCount;
			}
		}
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
		_ctrlIsDown = false;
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
