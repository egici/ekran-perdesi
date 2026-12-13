using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace EkranPerdesi;

internal sealed class AppBarController : IDisposable
{
	private readonly nint _handle;

	private bool _registered;

	public int CallbackMessage { get; }

	public AppBarController(nint handle)
	{
		_handle = handle;
		CallbackMessage = NativeMethods.RegisterWindowMessage("EkranPerdesi.AppBarMessage");
		NativeMethods.APPBARDATA pData = CreateData();
		pData.uCallbackMessage = CallbackMessage;
		_registered = NativeMethods.SHAppBarMessage(0u, ref pData) != IntPtr.Zero;
	}

	public void Reserve(Rectangle bounds)
	{
		if (_registered)
		{
			NativeMethods.APPBARDATA pData = CreateData();
			pData.uEdge = 0u;
			pData.rc = NativeMethods.RECT.FromRectangle(bounds);
			NativeMethods.SHAppBarMessage(2u, ref pData);
			pData.rc.Left = bounds.Left;
			pData.rc.Top = bounds.Top;
			pData.rc.Right = bounds.Right;
			pData.rc.Bottom = bounds.Bottom;
			NativeMethods.SHAppBarMessage(3u, ref pData);
		}
	}

	public void NotifyActivate()
	{
		if (_registered)
		{
			NativeMethods.APPBARDATA pData = CreateData();
			NativeMethods.SHAppBarMessage(6u, ref pData);
		}
	}

	public void NotifyWindowPosChanged()
	{
		if (_registered)
		{
			NativeMethods.APPBARDATA pData = CreateData();
			NativeMethods.SHAppBarMessage(9u, ref pData);
		}
	}

	public void Dispose()
	{
		if (_registered)
		{
			NativeMethods.APPBARDATA pData = CreateData();
			NativeMethods.SHAppBarMessage(1u, ref pData);
			_registered = false;
		}
	}

	private NativeMethods.APPBARDATA CreateData()
	{
		return new NativeMethods.APPBARDATA
		{
			cbSize = Marshal.SizeOf<NativeMethods.APPBARDATA>(),
			hWnd = _handle
		};
	}
}
