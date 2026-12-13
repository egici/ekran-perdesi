using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class HotKeyManager : IDisposable
{
	private readonly nint _handle;

	private readonly Dictionary<int, Action> _actions = new Dictionary<int, Action>();

	private int _nextId = 45056;

	private bool _disposed;

	/// <summary>Son başarısız Register çağrısının Win32 hata kodu (1409 = başka program kullanıyor).</summary>
	public int LastError { get; private set; }

	public HotKeyManager(nint handle)
	{
		_handle = handle;
	}

	public bool Register(uint modifiers, Keys key, Action action)
	{
		if (_handle == IntPtr.Zero)
		{
			return false;
		}
		int num = _nextId++;
		if (!NativeMethods.RegisterHotKey(_handle, num, modifiers | 0x4000, (uint)key))
		{
			LastError = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
			return false;
		}
		_actions[num] = action;
		return true;
	}

	public bool TryHandle(int hotKeyId)
	{
		if (_actions.TryGetValue(hotKeyId, out Action value))
		{
			value();
			return true;
		}
		return false;
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		foreach (int key in _actions.Keys)
		{
			NativeMethods.UnregisterHotKey(_handle, key);
		}
		_actions.Clear();
		_disposed = true;
	}
}
