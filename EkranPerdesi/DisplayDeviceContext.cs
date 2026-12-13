using System;

namespace EkranPerdesi;

internal readonly struct DisplayDeviceContext : IDisposable
{
	public nint Handle { get; }

	public bool IsValid => Handle != IntPtr.Zero;

	private DisplayDeviceContext(nint handle)
	{
		Handle = handle;
	}

	public static DisplayDeviceContext Create(string deviceName)
	{
		return new DisplayDeviceContext(NativeMethods.CreateDC("DISPLAY", deviceName, null, IntPtr.Zero));
	}

	public void Dispose()
	{
		if (IsValid)
		{
			NativeMethods.DeleteDC(Handle);
		}
	}
}
