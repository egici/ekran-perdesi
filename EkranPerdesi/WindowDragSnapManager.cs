using System;
using System.Drawing;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class WindowDragSnapManager : IDisposable
{
	private readonly ScreenGridManager _screenGridManager;

	private readonly Func<nint> _ownHandleProvider;

	private readonly Action<nint> _managedWindowTracker;

	private readonly Timer _timer = new Timer
	{
		Interval = 90
	};

	private nint _dragWindow;

	private ScreenGridZone _previewZone;

	private nint _trackedWindow;

	private Point _trackedStart;

	private bool _trackedMoved;

	public WindowDragSnapManager(ScreenGridManager screenGridManager, Func<nint> ownHandleProvider, Action<nint> managedWindowTracker)
	{
		_screenGridManager = screenGridManager;
		_ownHandleProvider = ownHandleProvider;
		_managedWindowTracker = managedWindowTracker;
		_timer.Tick += (object? _, EventArgs _) =>
		{
			Poll();
		};
	}

	public void SetEnabled(bool enabled)
	{
		if (enabled)
		{
			if (!_timer.Enabled)
			{
				_timer.Start();
			}
		}
		else if (_timer.Enabled)
		{
			_timer.Stop();
			ClearPreview();
		}
	}

	public void Dispose()
	{
		_timer.Stop();
		_screenGridManager.HideGuide();
		_timer.Dispose();
	}

	private void Poll()
	{
		nint foregroundManageableWindow = WindowGuard.GetForegroundManageableWindow(_ownHandleProvider());
		if (foregroundManageableWindow != IntPtr.Zero)
		{
			_managedWindowTracker(foregroundManageableWindow);
		}
		if ((Control.MouseButtons & MouseButtons.Left) == 0)
		{
			CompleteSnap();
			_trackedWindow = IntPtr.Zero;
			_trackedMoved = false;
			return;
		}
		// Yalnızca pencere GERÇEKTEN sürükleniyorsa bölge göster/oturt. Aksi halde Ctrl+tık
		// (Gezgin'de çoklu seçim, tarayıcıda Ctrl+tıkla bağlantı açma, Ctrl ile metin seçme)
		// ön plandaki pencereyi imlecin altındaki bölgeye fırlatıyordu.
		bool isBeingDragged = foregroundManageableWindow != IntPtr.Zero && IsBeingDragged(foregroundManageableWindow);
		if ((Control.ModifierKeys & Keys.Control) == 0 || !isBeingDragged)
		{
			ClearPreview();
			return;
		}
		Point mousePosition = Control.MousePosition;
		if (_screenGridManager.TryGetZoneAtCursor(mousePosition, out var zone))
		{
			_dragWindow = foregroundManageableWindow;
			_previewZone = zone;
			_screenGridManager.ShowZonesAtCursor(mousePosition, zone);
		}
		else
		{
			_previewZone = default;
			_screenGridManager.ShowZonesAtCursor(mousePosition, null);
		}
	}

	private bool IsBeingDragged(nint hWnd)
	{
		if (hWnd != _trackedWindow)
		{
			_trackedWindow = hWnd;
			_trackedMoved = false;
			_trackedStart = (WindowGuard.TryGetWindowBounds(hWnd, out var startBounds) ? startBounds.Location : Point.Empty);
		}
		else if (!_trackedMoved && WindowGuard.TryGetWindowBounds(hWnd, out var bounds) && bounds.Location != _trackedStart)
		{
			// Fare tuşu basılıyken pencerenin konumu değişti: özel başlık çubuklu uygulamalar dahil sürükleme.
			_trackedMoved = true;
		}
		if (_trackedMoved)
		{
			return true;
		}
		// Standart taşıma/boyutlandırma döngüsü (başlık çubuğundan sürükleme).
		uint threadId = NativeMethods.GetWindowThreadProcessId(hWnd, out _);
		NativeMethods.GUITHREADINFO info = new NativeMethods.GUITHREADINFO
		{
			cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.GUITHREADINFO>()
		};
		return threadId != 0 && NativeMethods.GetGUIThreadInfo(threadId, ref info) && (info.flags & NativeMethods.GuiInMoveSize) != 0;
	}

	private void CompleteSnap()
	{
		if (_dragWindow != IntPtr.Zero && _previewZone.Index != 0)
		{
			_screenGridManager.MoveWindowToZone(_dragWindow, _previewZone);
			_managedWindowTracker(_dragWindow);
		}
		ClearPreview();
	}

	private void ClearPreview()
	{
		_dragWindow = IntPtr.Zero;
		_previewZone = default;
		_screenGridManager.HideGuide();
	}
}
