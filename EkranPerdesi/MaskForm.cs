using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class MaskForm : Form
{
	private const int EdgeGripWidth = 16;

	private const int MinimumMaskPixels = 160;

	private const int MinimumUsablePixels = 260;

	private static readonly int[] BrightnessPresets = new int[9] { 100, 90, 80, 70, 60, 50, 40, 30, 20 };

	private readonly AppSettings _settings;

	private readonly ContextMenuStrip _menu = new ContextMenuStrip();

	private readonly Timer _windowGuardTimer = new Timer
	{
		Interval = 700
	};

	private readonly Timer _saveTimer = new Timer
	{
		Interval = 500
	};

	private readonly BrightnessOverlayManager _brightnessOverlays = new BrightnessOverlayManager();

	private readonly ScreenGridManager _screenGridManager;

	private readonly WindowDragSnapManager _dragSnapManager;

	private readonly KeyboardHook _keyboardHook = new KeyboardHook();

	private readonly BreakReminder _breakReminder = new BreakReminder();

	private readonly NotifyIcon _trayIcon = new NotifyIcon();

	private ToolStripMenuItem? _screenMenuItem;

	private ToolStripMenuItem? _gridMenuItem;

	private ToolStripMenuItem? _moveWindowMenuItem;

	private ToolStripMenuItem? _autoArrangeMenuItem;

	private ToolStripMenuItem? _brightnessMenuItem;

	private ToolStripMenuItem? _themeMenuItem;

	private ToolStripMenuItem? _maskVisibilityMenuItem;

	private ToolStripMenuItem? _maskColorMenuItem;

	private ToolStripMenuItem? _zoneMenuItem;

	private ToolStripMenuItem? _behaviorMenuItem;

	private ToolStripMenuItem? _startupItem;

	private ToolStripMenuItem? _breakReminderItem;

	private AppBarController? _appBar;

	private HotKeyManager? _hotKeys;

	private Icon? _trayIconHandle;

	private Rectangle _maskBounds;

	private nint _lastManagedWindow;

	private bool _preventWindowOverlap;

	private bool _maskEnabled;

	private bool _isDraggingGrip;

	private bool _savePending;

	private readonly TrayWheelHook _trayWheelHook;

	private NativeWindow? _trayIconWindow;

	private int _trayIconId;

	private bool _trayIconIdFound;

	private bool _trayIconReflectionTried;

	// --- 1.2.0 ---

	/// <summary>Ekran/oturum/güç değişikliklerinden sonra gecikmeli (ve iki kez) yeniden uygulama.</summary>
	private readonly Timer _environmentTimer = new Timer
	{
		Interval = 1200
	};

	/// <summary>Gama rampası dışarıdan sıfırlandı mı diye seyrek denetim.</summary>
	private readonly Timer _gammaWatchdogTimer = new Timer
	{
		Interval = 10000
	};

	private readonly List<string> _failedHotKeys = new List<string>();

	private readonly Dictionary<string, long> _lastLoggedFailure = new Dictionary<string, long>();

	private ToolStripMenuItem? _hotKeyWarningItem;

	private int _environmentPassesLeft;

	private bool _appBarStale;

	private bool _started;

	private bool _sessionNotificationRegistered;

	private int _saveFailures;

	private int _taskbarCreatedMessage;

	protected override bool ShowWithoutActivation => true;

	protected override CreateParams CreateParams
	{
		get
		{
			// WS_EX_TOOLWINDOW: perde Alt+Tab listesinde ayrı bir pencere olarak görünmesin.
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 128;
			return createParams;
		}
	}

	public MaskForm(AppSettings settings)
	{
		_settings = settings;
		_preventWindowOverlap = settings.PreventWindowOverlap;
		_maskEnabled = settings.MaskEnabled;
		_maskBounds = CalculateMaskBounds(settings);
		_screenGridManager = new ScreenGridManager(_settings, () => (!_maskEnabled) ? ((Rectangle?)null) : new Rectangle?(_maskBounds));
		_dragSnapManager = new WindowDragSnapManager(_screenGridManager, () => Handle, (nint hWnd) =>
		{
			_lastManagedWindow = hWnd;
		});
		Text = "Ekran Perdesi";
		BackColor = Color.Black;
		DoubleBuffered = true;
		FormBorderStyle = FormBorderStyle.None;
		ShowInTaskbar = false;
		TopMost = true;
		Opacity = settings.Opacity;
		StartPosition = FormStartPosition.Manual;
		Bounds = _maskBounds;
		ApplyMaskColor();
		BuildMenu();
		ConfigureTrayIcon();
		KeyPreview = true;
		KeyDown += (object? _, KeyEventArgs e) =>
		{
			if (e.KeyCode == Keys.Escape)
			{
				HideMask(save: true);
			}
		};
		_windowGuardTimer.Tick += (object? _, EventArgs _) =>
		{
			Safe("pencere koruması", () =>
			{
				if (_maskEnabled && _preventWindowOverlap)
				{
					WindowGuard.KeepWindowsOutOf(_maskBounds, Handle);
				}
			});
		};
		_saveTimer.Tick += (object? _, EventArgs _) =>
		{
			Safe("ayar kaydı", FlushSave);
		};
		_environmentTimer.Tick += (object? _, EventArgs _) =>
		{
			Safe("ortam yenileme", RunEnvironmentRefresh);
		};
		_gammaWatchdogTimer.Tick += (object? _, EventArgs _) =>
		{
			Safe("gama denetimi", () =>
			{
				if (_brightnessOverlays.NeedsReapply())
				{
					Log.Info("Gama rampası dışarıdan sıfırlanmış; parlaklık yeniden uygulanıyor.");
					ApplyBrightnessOverlays();
				}
			});
		};
		_breakReminder.ReminderDue += () =>
		{
			ShowStatusBalloon("Göz molası: 20 saniye boyunca uzağa bak (20-20-20 kuralı).");
		};
		_breakReminder.Enabled = settings.BreakReminderEnabled;
		_keyboardHook.DoubleControlTapped += OnDoubleControlTapped;
		_trayWheelHook = new TrayWheelHook(GetTrayIconRect);
		_trayWheelHook.Scrolled += (int sign) =>
		{
			BeginInvoke(() =>
			{
				AdjustAllScreensBrightness(sign * 5);
			});
		};
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		RegisterHotKeys();
		// Kilit açma / RDP-konsol yeniden bağlanma bildirimleri (WM_WTSSESSION_CHANGE).
		_sessionNotificationRegistered = NativeMethods.WTSRegisterSessionNotification(Handle, 0);
		_taskbarCreatedMessage = NativeMethods.RegisterWindowMessage("TaskbarCreated");
	}

	protected override void OnHandleDestroyed(EventArgs e)
	{
		if (_sessionNotificationRegistered)
		{
			NativeMethods.WTSUnRegisterSessionNotification(Handle);
			_sessionNotificationRegistered = false;
		}
		base.OnHandleDestroyed(e);
	}

	/// <summary>
	/// Application.Run formu görünür yapmak ister. Eskiden form önce gösterilip (perde kapalıysa)
	/// hemen gizleniyordu: her açılışta hedef ekranda siyah bir şerit yanıp sönüyordu. Artık ilk
	/// çağrıda yalnızca pencere tanıtıcısı oluşturulur; perde gerçekten açıksa gösterilir.
	/// </summary>
	protected override void SetVisibleCore(bool value)
	{
		if (!_started)
		{
			_started = true;
			if (!IsHandleCreated)
			{
				CreateHandle();
			}
			StartRuntime();
			return;
		}
		base.SetVisibleCore(value);
	}

	private void StartRuntime()
	{
		_keyboardHook.Install();
		_trayWheelHook.Install();
		_dragSnapManager.SetEnabled(_settings.HasAnyEnabledGrid());
		ApplyBrightnessOverlays();
		_gammaWatchdogTimer.Start();
		if (_maskEnabled)
		{
			ShowMask(save: false);
		}
		StartupManager.RepairIfStale();
		if (_settings.LoadWarning != null)
		{
			ShowWarningBalloon(_settings.LoadWarning);
		}
		else if (_failedHotKeys.Count > 0)
		{
			ShowWarningBalloon("Şu kısayollar başka bir program tarafından kullanılıyor, çalışmayacak: " + string.Join(", ", _failedHotKeys));
		}
		ShowOnboardingIfNeeded();
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		FlushSave();
		_saveTimer.Dispose();
		_environmentTimer.Dispose();
		_gammaWatchdogTimer.Dispose();
		_windowGuardTimer.Dispose();
		_hotKeys?.Dispose();
		_keyboardHook.Dispose();
		_trayWheelHook.Dispose();
		_breakReminder.Dispose();
		_trayIcon.Visible = false;
		_trayIcon.Dispose();
		_trayIconHandle?.Dispose();
		_dragSnapManager.Dispose();
		_screenGridManager.Dispose();
		_brightnessOverlays.Dispose();
		_appBar?.Dispose();
		base.OnFormClosed(e);
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 274 && (((IntPtr)m.WParam).ToInt64() & 0xFFF0) == 61536)
		{
			// Alt+F4 (SC_CLOSE): perde odaktayken tüm uygulamayı kapatıyordu. Artık Esc gibi yalnızca
			// perdeyi gizler; uygulamadan çıkış tepsi menüsündeki "Uygulamadan çık" ile yapılır.
			HideMask(save: true);
			return;
		}
		base.WndProc(ref m);
		if (m.Msg == 536)
		{
			int powerEvent = ((IntPtr)m.WParam).ToInt32();
			if (powerEvent == 7 || powerEvent == 18)
			{
				ScheduleEnvironmentRefresh("uykudan uyanma");
			}
		}
		else if (m.Msg == 689)
		{
			int sessionEvent = ((IntPtr)m.WParam).ToInt32();
			if (sessionEvent == 1 || sessionEvent == 3 || sessionEvent == 8)
			{
				ScheduleEnvironmentRefresh(sessionEvent == 8 ? "oturum kilidi açıldı" : "oturum yeniden bağlandı (konsol/RDP)");
			}
		}
		else if (m.Msg == 736)
		{
			ScheduleEnvironmentRefresh("DPI değişti");
		}
		else if (_taskbarCreatedMessage != 0 && m.Msg == _taskbarCreatedMessage)
		{
			// Explorer yeniden başladı: çalışma alanı (AppBar) kaydımız yeni Explorer'da yok.
			_appBarStale = true;
			ScheduleEnvironmentRefresh("Explorer yeniden başladı");
		}
		else if (m.Msg == 786)
		{
			_hotKeys?.TryHandle(((IntPtr)m.WParam).ToInt32());
		}
		else if (_appBar != null && m.Msg == _appBar.CallbackMessage)
		{
			if (((IntPtr)m.WParam).ToInt32() == 1)
			{
				BeginInvoke(ApplyLayout);
			}
		}
		else if (m.Msg == 126)
		{
			BeginInvoke(() =>
			{
				ApplyLayout();
				ApplyBrightnessOverlays();
				RefreshScreenMenu();
				RefreshGridMenu();
				RefreshMoveWindowMenu();
				RefreshBrightnessMenu();
				RefreshThemeMenu();
				RefreshMaskVisibilityMenu();
				_screenGridManager.HideGuide();
				_dragSnapManager.SetEnabled(_settings.HasAnyEnabledGrid());
			});
			// Ekran düzeni çoğu zaman birkaç adımda oturur (özellikle RDP/Parsec ve uyku sonrası);
			// kısa bir gecikmeyle bir kez daha uygula.
			ScheduleEnvironmentRefresh("ekran yapılandırması değişti");
		}
		else if (_appBar != null && m.Msg == 71)
		{
			_appBar.NotifyWindowPosChanged();
		}
		else if (_appBar != null && m.Msg == 6)
		{
			_appBar.NotifyActivate();
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		using Pen pen = new Pen(Color.FromArgb(70, 70, 70), 1f);
		e.Graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);
		int num = Height / 2;
		using Pen pen2 = new Pen(Color.FromArgb(125, 125, 125), 2f);
		for (int i = -2; i <= 2; i++)
		{
			int num2 = num + i * 8;
			e.Graphics.DrawLine(pen2, Width - 10, num2, Width - 4, num2);
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left && IsOverGrip(e.Location))
		{
			_isDraggingGrip = true;
			Capture = true;
			Cursor = Cursors.SizeWE;
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (_isDraggingGrip)
		{
			UpdateWidthFromScreenX(PointToScreen(e.Location).X, save: false, live: true);
		}
		else
		{
			Cursor = (IsOverGrip(e.Location) ? Cursors.SizeWE : Cursors.Default);
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (_isDraggingGrip)
		{
			_isDraggingGrip = false;
			Capture = false;
			UpdateWidthFromScreenX(PointToScreen(e.Location).X, save: true, live: false);
			Cursor = (IsOverGrip(e.Location) ? Cursors.SizeWE : Cursors.Default);
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		if (!_isDraggingGrip)
		{
			Cursor = Cursors.Default;
		}
	}

	private void RegisterHotKeys()
	{
		_hotKeys?.Dispose();
		_hotKeys = new HotKeyManager(Handle);
		_failedHotKeys.Clear();
		_keyboardHook.ClearLeftAltHotKeys();
		RegisterHotKey("Ctrl+Alt+P", Keys.P, () =>
		{
			ToggleMaskVisibility(save: true);
		});
		RegisterHotKey("Ctrl+Alt+Artı", Keys.Oemplus, () =>
		{
			AdjustTargetScreenBrightness(10);
		});
		RegisterHotKey("Ctrl+Alt+Artı (sayısal)", Keys.Add, () =>
		{
			AdjustTargetScreenBrightness(10);
		});
		RegisterHotKey("Ctrl+Alt+Eksi", Keys.OemMinus, () =>
		{
			AdjustTargetScreenBrightness(-10);
		});
		RegisterHotKey("Ctrl+Alt+Eksi (sayısal)", Keys.Subtract, () =>
		{
			AdjustTargetScreenBrightness(-10);
		});
		RegisterHotKey("Ctrl+Alt+G", Keys.G, AutoArrangeUnderCursor);
		RegisterHotKey("Ctrl+Alt+Sol", Keys.Left, () =>
		{
			MoveActiveWindowDirection(GridDirection.Left);
		});
		RegisterHotKey("Ctrl+Alt+Sağ", Keys.Right, () =>
		{
			MoveActiveWindowDirection(GridDirection.Right);
		});
		RegisterHotKey("Ctrl+Alt+Yukarı", Keys.Up, () =>
		{
			MoveActiveWindowDirection(GridDirection.Up);
		});
		RegisterHotKey("Ctrl+Alt+Aşağı", Keys.Down, () =>
		{
			MoveActiveWindowDirection(GridDirection.Down);
		});
		if (_hotKeyWarningItem != null)
		{
			_hotKeyWarningItem.Visible = _failedHotKeys.Count > 0;
			_hotKeyWarningItem.Text = "Kaydedilemeyen (başka programda): " + string.Join(", ", _failedHotKeys);
		}
	}

	/// <summary>
	/// Kısayolu kaydeder; başarısızlık artık sessizce yutulmaz (günlük + tepsi uyarısı + menü satırı).
	/// AltGr sorunu: Türkçe Q gibi düzenlerde AltGr = Ctrl+Alt olduğundan AltGr+"-" (yani "|" karakteri)
	/// Ctrl+Alt+Eksi kısayoluna takılıp yazılamıyordu. Kurulu klavye düzenlerinden birinde AltGr ile
	/// karakter üreten tuşlar RegisterHotKey yerine klavye kancasında, yalnızca SOL Alt için ele alınır.
	/// </summary>
	private void RegisterHotKey(string label, Keys key, Action action)
	{
		if (_hotKeys == null)
		{
			return;
		}
		if (ProducesAltGrCharacter(key))
		{
			_keyboardHook.SetLeftAltHotKey((int)key, () =>
			{
				BeginInvoke(action);
			});
			Log.Info($"Kısayol {label}: bu tuş AltGr ile karakter ürettiği için yalnızca Ctrl + SOL Alt ile çalışır; AltGr ile karakter yazılır.");
			return;
		}
		if (!_hotKeys.Register(3u, key, action))
		{
			_failedHotKeys.Add(label);
			Log.Warn($"Kısayol kaydedilemedi: {label} (Win32 hata {_hotKeys.LastError}{(_hotKeys.LastError == 1409 ? " = başka bir program kullanıyor" : "")})");
		}
	}

	/// <summary>Kurulu klavye düzenlerinden herhangi birinde AltGr (Ctrl+Alt) + tuş bir karakter üretiyor mu?</summary>
	private static bool ProducesAltGrCharacter(Keys key)
	{
		try
		{
			int count = NativeMethods.GetKeyboardLayoutList(0, null);
			if (count <= 0)
			{
				return false;
			}
			nint[] layouts = new nint[count];
			count = NativeMethods.GetKeyboardLayoutList(count, layouts);
			byte[] keyState = new byte[256];
			keyState[17] = 128;
			keyState[18] = 128;
			char[] buffer = new char[8];
			for (int i = 0; i < count; i++)
			{
				uint scanCode = NativeMethods.MapVirtualKeyEx((uint)key, 0u, layouts[i]);
				// wFlags bit 2: çekirdek klavye durumunu (ölü tuşlar) değiştirme.
				if (scanCode != 0 && NativeMethods.ToUnicodeEx((uint)key, scanCode, keyState, buffer, buffer.Length, 4u, layouts[i]) != 0)
				{
					return true;
				}
			}
		}
		catch (Exception exception)
		{
			Log.Warn("Klavye düzeni incelenemedi", exception);
		}
		return false;
	}

	/// <summary>Zamanlayıcı gövdelerini korur: hata günlüğe (adı başına dakikada en çok bir kez) yazılır, hata penceresi fırtınası olmaz.</summary>
	private void Safe(string name, Action action)
	{
		try
		{
			action();
		}
		catch (Exception exception)
		{
			long now = Environment.TickCount64;
			if (!_lastLoggedFailure.TryGetValue(name, out long last) || now - last > 60000)
			{
				_lastLoggedFailure[name] = now;
				Log.Error("Zamanlayıcı hatası (" + name + ")", exception);
			}
		}
	}

	private void ScheduleEnvironmentRefresh(string reason)
	{
		Log.Info("Ortam değişikliği: " + reason + " -> düzen, parlaklık ve kancalar yeniden uygulanacak.");
		_environmentPassesLeft = 2;
		_environmentTimer.Stop();
		_environmentTimer.Interval = 1200;
		_environmentTimer.Start();
	}

	private void RunEnvironmentRefresh()
	{
		_environmentTimer.Stop();
		if (_appBarStale)
		{
			_appBarStale = false;
			_appBar?.Dispose();
			_appBar = null;
			SyncWindowExclusion();
		}
		ApplyLayout();
		ApplyBrightnessOverlays();
		_keyboardHook.Reinstall();
		_trayWheelHook.Reinstall();
		_screenGridManager.HideGuide();
		_dragSnapManager.SetEnabled(_settings.HasAnyEnabledGrid());
		if (--_environmentPassesLeft > 0)
		{
			// İkinci geçiş: sürücüler/uzak oturum birkaç saniye sonra gamayı yeniden sıfırlayabiliyor.
			_environmentTimer.Interval = 4000;
			_environmentTimer.Start();
		}
	}

	private void OnDoubleControlTapped()
	{
		BeginInvoke(() =>
		{
			if ((Control.MouseButtons & MouseButtons.Left) != 0)
			{
				_screenGridManager.AutoArrangeMonitorAt(Control.MousePosition, Handle);
			}
		});
	}

	private void AutoArrangeUnderCursor()
	{
		_screenGridManager.AutoArrangeMonitorAt(Control.MousePosition, Handle);
	}

	private void MoveActiveWindowDirection(GridDirection direction)
	{
		// 1.2.1: önce ÖN PLANDAKİ pencere (kılavuzdaki "aktif pencere"); eskiden en son oturtulan
		// pencere öncelikliydi ve başka bir pencereye geçilse bile kısayol eskisini taşıyordu.
		nint num = WindowGuard.GetForegroundManageableWindow(Handle);
		if (num == IntPtr.Zero)
		{
			num = _lastManagedWindow;
			if (num == IntPtr.Zero || !WindowGuard.CanManageWindow(num, Handle))
			{
				return;
			}
		}
		bool wasMaximized = NativeMethods.IsZoomed(num);
		if (_screenGridManager.TryGetDirectionalTarget(num, direction, out var target, out var plainScreenMove))
		{
			WindowGuard.MoveWindowToBounds(num, target);
			if (wasMaximized && plainScreenMove)
			{
				NativeMethods.ShowWindowAsync(num, 3);
			}
			_screenGridManager.HideGuide();
			_lastManagedWindow = num;
		}
	}

	private void BuildMenu()
	{
		_menu.ShowImageMargin = true;
		_menu.ShowCheckMargin = true;
		_menu.RenderMode = ToolStripRenderMode.ManagerRenderMode;
		_menu.BackColor = UiTheme.Surface;
		_menu.ForeColor = UiTheme.Text;
		_menu.MouseWheel += (object? _, MouseEventArgs e) =>
		{
			AdjustAllScreensBrightness((e.Delta > 0) ? 5 : (-5));
		};
		_menu.Opening += (object? _, CancelEventArgs _) =>
		{
			RefreshScreenMenu();
			RefreshGridMenu();
			RefreshMoveWindowMenu();
			RefreshAutoArrangeMenu();
			RefreshBrightnessMenu();
			RefreshThemeMenu();
			RefreshMaskColorMenu();
			RefreshMaskVisibilityMenu();
			if (_startupItem != null)
			{
				_startupItem.Checked = StartupManager.IsEnabled();
			}
		};
		_menu.Items.Add(CreateHeaderItem());
		_menu.Items.Add(new ToolStripSeparator());
		_maskVisibilityMenuItem = CreateMenuItem("", MenuGlyph.Zone(), (object? _, EventArgs _) =>
		{
			ToggleMaskVisibility(save: true);
		});
		RefreshMaskVisibilityMenu();
		_menu.Items.Add(_maskVisibilityMenuItem);
		_screenMenuItem = CreateMenuItem("Karartılacak ekran", MenuGlyph.Screen(), null);
		RefreshScreenMenu();
		_menu.Items.Add(_screenMenuItem);
		_gridMenuItem = CreateMenuItem("Ekran düzeni", MenuGlyph.Grid(), null);
		RefreshGridMenu();
		_menu.Items.Add(_gridMenuItem);
		_moveWindowMenuItem = CreateMenuItem("Aktif pencereyi bölgeye taşı", MenuGlyph.MoveWindow(), null);
		RefreshMoveWindowMenu();
		_menu.Items.Add(_moveWindowMenuItem);
		_autoArrangeMenuItem = CreateMenuItem("Pencereleri otomatik yerleştir", MenuGlyph.Grid(), null);
		RefreshAutoArrangeMenu();
		_menu.Items.Add(_autoArrangeMenuItem);
		_brightnessMenuItem = CreateMenuItem("Parlaklık", MenuGlyph.Brightness(), null);
		RefreshBrightnessMenu();
		_menu.Items.Add(_brightnessMenuItem);
		_themeMenuItem = CreateMenuItem("Parlaklık renk teması", MenuGlyph.Palette(), null);
		RefreshThemeMenu();
		_menu.Items.Add(_themeMenuItem);
		_menu.Items.Add(new ToolStripSeparator());
		_zoneMenuItem = CreateMenuItem("Karartma alanı", MenuGlyph.Zone(), null);
		_zoneMenuItem.DropDownItems.Add(CreateMenuItem("Genişlik: üçte bir (1/3)", MenuGlyph.Width(), (object? _, EventArgs _) =>
		{
			SetWidthFraction(1.0 / 3.0);
		}));
		_zoneMenuItem.DropDownItems.Add(CreateMenuItem("Genişlik: yarım (1/2)", MenuGlyph.Width(), (object? _, EventArgs _) =>
		{
			SetWidthFraction(0.5);
		}));
		_zoneMenuItem.DropDownItems.Add(CreateMenuItem("Genişlik: üçte iki (2/3)", MenuGlyph.Width(), (object? _, EventArgs _) =>
		{
			SetWidthFraction(2.0 / 3.0);
		}));
		_zoneMenuItem.DropDownItems.Add(new ToolStripSeparator());
		_zoneMenuItem.DropDownItems.Add(CreateMenuItem("Alan opaklığı %100", MenuGlyph.Opacity(), (object? _, EventArgs _) =>
		{
			SetOpacity(1.0);
		}));
		_zoneMenuItem.DropDownItems.Add(CreateMenuItem("Alan opaklığı %85", MenuGlyph.Opacity(), (object? _, EventArgs _) =>
		{
			SetOpacity(0.85);
		}));
		_zoneMenuItem.DropDownItems.Add(CreateMenuItem("Alan opaklığı %70", MenuGlyph.Opacity(), (object? _, EventArgs _) =>
		{
			SetOpacity(0.7);
		}));
		_zoneMenuItem.DropDownItems.Add(new ToolStripSeparator());
		_maskColorMenuItem = CreateMenuItem("Karartma rengi", MenuGlyph.Swatch(GetMaskColor().Color), null);
		RefreshMaskColorMenu();
		_zoneMenuItem.DropDownItems.Add(_maskColorMenuItem);
		_menu.Items.Add(_zoneMenuItem);
		_behaviorMenuItem = CreateMenuItem("Davranış", MenuGlyph.Pin(), null);
		ToolStripMenuItem preventOverlapItem = CreateMenuItem("Pencereleri karartma alanından uzak tut", MenuGlyph.Guard(), null);
		preventOverlapItem.Checked = _preventWindowOverlap;
		preventOverlapItem.CheckOnClick = true;
		preventOverlapItem.CheckedChanged += (object? _, EventArgs _) =>
		{
			_preventWindowOverlap = preventOverlapItem.Checked;
			_settings.PreventWindowOverlap = _preventWindowOverlap;
			_settings.Save();
			SyncWindowExclusion();
			ApplyLayout();
		};
		_behaviorMenuItem.DropDownItems.Add(preventOverlapItem);
		_startupItem = CreateMenuItem("Windows ile başlat", MenuGlyph.Startup(), null);
		_startupItem.Checked = StartupManager.IsEnabled();
		_startupItem.Click += (object? _, EventArgs _) =>
		{
			bool flag = !StartupManager.IsEnabled();
			StartupManager.SetEnabled(flag);
			if (_startupItem != null)
			{
				_startupItem.Checked = flag;
			}
		};
		_behaviorMenuItem.DropDownItems.Add(_startupItem);
		_breakReminderItem = CreateMenuItem("Göz molası hatırlatıcısı (20 dk)", MenuGlyph.Brightness(), null);
		_breakReminderItem.Checked = _settings.BreakReminderEnabled;
		_breakReminderItem.Click += (object? _, EventArgs _) =>
		{
			bool flag = !_settings.BreakReminderEnabled;
			_settings.BreakReminderEnabled = flag;
			_settings.Save();
			_breakReminder.Enabled = flag;
			if (_breakReminderItem != null)
			{
				_breakReminderItem.Checked = flag;
			}
		};
		_behaviorMenuItem.DropDownItems.Add(_breakReminderItem);
		_behaviorMenuItem.DropDownItems.Add(CreateMenuItem("Yenile", MenuGlyph.Refresh(), (object? _, EventArgs _) =>
		{
			ApplyLayout();
			ApplyBrightnessOverlays();
		}));
		_behaviorMenuItem.DropDownItems.Add(CreateMenuItem("Tüm parlaklıklar %100", MenuGlyph.Reset(), (object? _, EventArgs _) =>
		{
			_settings.ResetBrightness();
			_settings.Save();
			ApplyBrightnessOverlays();
			RefreshBrightnessMenu();
		}));
		_behaviorMenuItem.DropDownItems.Add(new ToolStripSeparator());
		ToolStripMenuItem toolStripMenuItem = CreateMenuItem("Klavye kısayolları", MenuGlyph.App(GetTheme().AccentColor), null);
		toolStripMenuItem.Enabled = false;
		_behaviorMenuItem.DropDownItems.Add(toolStripMenuItem);
		_behaviorMenuItem.DropDownItems.Add(CreateInfoItem("Aç / kapat:   Ctrl + Alt + P"));
		_behaviorMenuItem.DropDownItems.Add(CreateInfoItem("Parlaklık + / − :   Ctrl + Alt + Artı / Eksi"));
		_behaviorMenuItem.DropDownItems.Add(CreateInfoItem("Bölgeye taşı:   Ctrl + Alt + Ok tuşları"));
		_behaviorMenuItem.DropDownItems.Add(CreateInfoItem("Otomatik yerleştir:   Ctrl + Alt + G"));
		_behaviorMenuItem.DropDownItems.Add(CreateInfoItem("Sürüklerken bölge göster:   Ctrl (basılı tut)"));
		_behaviorMenuItem.DropDownItems.Add(CreateInfoItem("Otomatik diz:   sürüklerken çift Ctrl"));
		_hotKeyWarningItem = CreateInfoItem("");
		_hotKeyWarningItem.Visible = false;
		_behaviorMenuItem.DropDownItems.Add(_hotKeyWarningItem);
		_behaviorMenuItem.DropDownItems.Add(new ToolStripSeparator());
		_behaviorMenuItem.DropDownItems.Add(CreateMenuItem("Günlük dosyasını aç", MenuGlyph.Refresh(), (object? _, EventArgs _) =>
		{
			try
			{
				System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Log.FilePath)
				{
					UseShellExecute = true
				})?.Dispose();
			}
			catch (Exception exception)
			{
				Log.Warn("Günlük dosyası açılamadı", exception);
			}
		}));
		_behaviorMenuItem.DropDownItems.Add(CreateInfoItem("Sürüm " + Program.Version));
		_menu.Items.Add(_behaviorMenuItem);
		_menu.Items.Add(new ToolStripSeparator());
		_menu.Items.Add(CreateMenuItem("Uygulamadan çık", MenuGlyph.Exit(), (object? _, EventArgs _) =>
		{
			Close();
		}));
		ContextMenuStrip = _menu;
	}

	private void ConfigureTrayIcon()
	{
		UpdateTrayIcon();
		_trayIcon.Text = "Ekran Perdesi";
		_trayIcon.ContextMenuStrip = _menu;
		_trayIcon.DoubleClick += (object? _, EventArgs _) =>
		{
			ToggleMaskVisibility(save: true);
		};
		_trayIcon.Visible = true;
	}

	private void UpdateTrayIcon()
	{
		Icon? trayIconHandle = _trayIconHandle;
		_trayIconHandle = IconFactory.CreateTrayIcon(GetTheme());
		_trayIcon.Icon = _trayIconHandle;
		trayIconHandle?.Dispose();
	}

	private ToolStripMenuItem CreateHeaderItem()
	{
		ToolStripMenuItem toolStripMenuItem = CreateMenuItem("Ekran Perdesi", MenuGlyph.App(GetTheme().AccentColor), null);
		toolStripMenuItem.Enabled = false;
		return toolStripMenuItem;
	}

	private static ToolStripMenuItem CreateMenuItem(string text, Image image, EventHandler? onClick)
	{
		ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem(text)
		{
			Image = image
		};
		if (onClick != null)
		{
			toolStripMenuItem.Click += onClick;
		}
		return toolStripMenuItem;
	}

	private static ToolStripMenuItem CreateInfoItem(string text)
	{
		return new ToolStripMenuItem(text)
		{
			Enabled = false
		};
	}

	private ThemePalette GetTheme()
	{
		return ThemeCatalog.Get(_settings.ThemeKey);
	}

	private MaskColorPalette GetMaskColor()
	{
		return MaskColorCatalog.Get(_settings.MaskColorKey);
	}

	private void ApplyMaskColor()
	{
		BackColor = GetMaskColor().Color;
		Invalidate();
	}

	private void RefreshScreenMenu()
	{
		if (_screenMenuItem == null)
		{
			return;
		}
		_screenMenuItem.DropDownItems.Clear();
		Screen screen = PickTargetScreen(_settings);
		Screen[] array = (from s in Screen.AllScreens
			orderby s.Bounds.Left, s.Bounds.Top
			select s).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			Screen screen2 = array[num];
			ToolStripMenuItem item = new ToolStripMenuItem(BuildScreenMenuLabel(screen2, num + 1))
			{
				Checked = string.Equals(screen2.DeviceName, screen.DeviceName, StringComparison.OrdinalIgnoreCase),
				Tag = screen2.DeviceName
			};
			item.Click += (object? _, EventArgs _) =>
			{
				if (item.Tag is string deviceName)
				{
					SelectTargetScreen(deviceName);
				}
			};
			_screenMenuItem.DropDownItems.Add(item);
		}
	}

	private void SelectTargetScreen(string deviceName)
	{
		_settings.TargetDeviceName = deviceName;
		_settings.Save();
		ApplyLayout();
		RefreshScreenMenu();
	}

	private void RefreshGridMenu()
	{
		if (_gridMenuItem == null)
		{
			return;
		}
		_gridMenuItem.DropDownItems.Clear();
		Screen[] array = (from s in Screen.AllScreens
			orderby s.Bounds.Left, s.Bounds.Top
			select s).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			Screen screen = array[num];
			ScreenGridSettings layout = _settings.GetGridLayout(screen.DeviceName);
			ToolStripMenuItem toolStripMenuItem = CreateMenuItem(layout.Enabled ? $"{BuildScreenMenuLabel(screen, num + 1)} - {layout.Columns}x{layout.Rows}" : (BuildScreenMenuLabel(screen, num + 1) + " - Kapalı"), MenuGlyph.Grid(), null);
			ToolStripMenuItem toolStripMenuItem2 = CreateMenuItem("Kapalı", MenuGlyph.Exit(), (object? _, EventArgs _) =>
			{
				SetGridLayoutPreset(screen.DeviceName, enabled: false, 1, 1);
			});
			toolStripMenuItem2.Checked = !layout.Enabled;
			toolStripMenuItem.DropDownItems.Add(toolStripMenuItem2);
			ToolStripMenuItem toolStripMenuItem3 = CreateMenuItem("2x2", MenuGlyph.Grid(), (object? _, EventArgs _) =>
			{
				SetGridLayoutPreset(screen.DeviceName, enabled: true, 2, 2);
			});
			toolStripMenuItem3.Checked = layout.Enabled && layout.Columns == 2 && layout.Rows == 2;
			toolStripMenuItem.DropDownItems.Add(toolStripMenuItem3);
			ToolStripMenuItem toolStripMenuItem4 = CreateMenuItem("3x2", MenuGlyph.Grid(), (object? _, EventArgs _) =>
			{
				SetGridLayoutPreset(screen.DeviceName, enabled: true, 3, 2);
			});
			toolStripMenuItem4.Checked = layout.Enabled && layout.Columns == 3 && layout.Rows == 2;
			toolStripMenuItem.DropDownItems.Add(toolStripMenuItem4);
			ToolStripMenuItem toolStripMenuItem5 = CreateMenuItem("2x3", MenuGlyph.Grid(), (object? _, EventArgs _) =>
			{
				SetGridLayoutPreset(screen.DeviceName, enabled: true, 2, 3);
			});
			toolStripMenuItem5.Checked = layout.Enabled && layout.Columns == 2 && layout.Rows == 3;
			toolStripMenuItem.DropDownItems.Add(toolStripMenuItem5);
			ToolStripMenuItem value = CreateMenuItem("Özel...", MenuGlyph.Grid(), (object? _, EventArgs _) =>
			{
				(int, int)? tuple = ShowGridLayoutDialog(layout.Columns, layout.Rows);
				if (tuple.HasValue)
				{
					var (columns, rows) = tuple.GetValueOrDefault();
					SetGridLayoutPreset(screen.DeviceName, enabled: true, columns, rows);
				}
			});
			toolStripMenuItem.DropDownItems.Add(value);
			toolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
			ToolStripMenuItem excludeMaskItem = CreateMenuItem("Karartma alanını hariç tut", MenuGlyph.Zone(), null);
			excludeMaskItem.Checked = layout.ExcludeMaskArea;
			excludeMaskItem.CheckOnClick = true;
			excludeMaskItem.CheckedChanged += (object? _, EventArgs _) =>
			{
				ToggleGridExcludeMask(screen.DeviceName, excludeMaskItem.Checked);
			};
			toolStripMenuItem.DropDownItems.Add(excludeMaskItem);
			_gridMenuItem.DropDownItems.Add(toolStripMenuItem);
		}
	}

	private void RefreshMoveWindowMenu()
	{
		if (_moveWindowMenuItem == null)
		{
			return;
		}
		_moveWindowMenuItem.DropDownItems.Clear();
		IReadOnlyList<ScreenGridZoneGroup> zoneGroups = _screenGridManager.GetZoneGroups();
		if (zoneGroups.Count == 0)
		{
			ToolStripMenuItem value = new ToolStripMenuItem("Önce bir ekran düzeni seç")
			{
				Enabled = false
			};
			_moveWindowMenuItem.DropDownItems.Add(value);
			return;
		}
		foreach (ScreenGridZoneGroup item in zoneGroups)
		{
			ToolStripMenuItem toolStripMenuItem = CreateMenuItem(item.Label, MenuGlyph.Grid(), null);
			foreach (ScreenGridZone zone in item.Zones)
			{
				int zoneIndex = zone.Index;
				ToolStripMenuItem value2 = CreateMenuItem($"Bölge {zoneIndex}", MenuGlyph.MoveWindow(), (object? _, EventArgs _) =>
				{
					MoveLastManagedWindowToZone(zone.DeviceName, zoneIndex);
				});
				toolStripMenuItem.DropDownItems.Add(value2);
			}
			_moveWindowMenuItem.DropDownItems.Add(toolStripMenuItem);
		}
	}

	private void RefreshAutoArrangeMenu()
	{
		if (_autoArrangeMenuItem == null)
		{
			return;
		}
		_autoArrangeMenuItem.DropDownItems.Clear();
		Screen[] array = (from s in Screen.AllScreens
			orderby s.Bounds.Left, s.Bounds.Top
			select s).ToArray();
		bool flag = false;
		for (int num = 0; num < array.Length; num++)
		{
			Screen screen = array[num];
			ScreenGridSettings gridLayout = _settings.GetGridLayout(screen.DeviceName);
			if (gridLayout.Enabled)
			{
				flag = true;
				string deviceName = screen.DeviceName;
				ToolStripMenuItem value = CreateMenuItem($"{BuildScreenMenuLabel(screen, num + 1)} - {gridLayout.Columns}x{gridLayout.Rows}", MenuGlyph.Grid(), (object? _, EventArgs _) =>
				{
					AutoArrangeMonitor(deviceName);
				});
				_autoArrangeMenuItem.DropDownItems.Add(value);
			}
		}
		if (!flag)
		{
			_autoArrangeMenuItem.DropDownItems.Add(new ToolStripMenuItem("Önce bir ekran düzeni seç")
			{
				Enabled = false
			});
		}
	}

	private void AutoArrangeMonitor(string deviceName)
	{
		Screen screen = Screen.AllScreens.FirstOrDefault((Screen s) => string.Equals(s.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
		if (screen != null)
		{
			Point cursor = new Point(screen.Bounds.Left + screen.Bounds.Width / 2, screen.Bounds.Top + screen.Bounds.Height / 2);
			_screenGridManager.AutoArrangeMonitorAt(cursor, Handle);
		}
	}

	private void SetGridLayoutPreset(string deviceName, bool enabled, int columns, int rows)
	{
		_settings.SetGridLayout(deviceName, enabled, columns, rows);
		_settings.Save();
		RefreshGridMenu();
		RefreshMoveWindowMenu();
		_screenGridManager.HideGuide();
		_dragSnapManager.SetEnabled(_settings.HasAnyEnabledGrid());
	}

	private void ToggleGridExcludeMask(string deviceName, bool excludeMaskArea)
	{
		_settings.SetGridExcludeMask(deviceName, excludeMaskArea);
		_settings.Save();
		RefreshGridMenu();
		RefreshMoveWindowMenu();
		_screenGridManager.HideGuide();
	}

	private (int columns, int rows)? ShowGridLayoutDialog(int currentColumns, int currentRows)
	{
		using Form form = new Form
		{
			Text = "Ekran düzeni",
			FormBorderStyle = FormBorderStyle.FixedDialog,
			StartPosition = FormStartPosition.CenterScreen,
			ClientSize = new Size(310, 145),
			MaximizeBox = false,
			MinimizeBox = false,
			ShowInTaskbar = false,
			TopMost = true
		};
		UiTheme.StyleDialog(form);
		using Label label = new Label
		{
			Text = "Sütun",
			AutoSize = false,
			Location = new Point(14, 16),
			Size = new Size(100, 20)
		};
		using Label label2 = new Label
		{
			Text = "Satır",
			AutoSize = false,
			Location = new Point(160, 16),
			Size = new Size(100, 20)
		};
		using NumericUpDown numericUpDown = new NumericUpDown
		{
			Minimum = 1m,
			Maximum = 6m,
			Value = Math.Clamp(currentColumns, 1, 6),
			Location = new Point(14, 42),
			Size = new Size(100, 24)
		};
		using NumericUpDown numericUpDown2 = new NumericUpDown
		{
			Minimum = 1m,
			Maximum = 6m,
			Value = Math.Clamp(currentRows, 1, 6),
			Location = new Point(160, 42),
			Size = new Size(100, 24)
		};
		using Button button = new Button
		{
			Text = "Tamam",
			DialogResult = DialogResult.OK,
			Location = new Point(134, 96),
			Size = new Size(75, 28)
		};
		using Button button2 = new Button
		{
			Text = "İptal",
			DialogResult = DialogResult.Cancel,
			Location = new Point(219, 96),
			Size = new Size(75, 28)
		};
		UiTheme.StyleInput(numericUpDown);
		UiTheme.StyleInput(numericUpDown2);
		UiTheme.StyleButton(button);
		UiTheme.StyleButton(button2);
		form.Controls.AddRange(label, label2, numericUpDown, numericUpDown2, button, button2);
		form.AcceptButton = button;
		form.CancelButton = button2;
		return (form.ShowDialog(this) == DialogResult.OK) ? new (int, int)?(((int)numericUpDown.Value, (int)numericUpDown2.Value)) : (((int, int)?)null);
	}

	private void MoveLastManagedWindowToZone(string deviceName, int zoneIndex)
	{
		nint num = _lastManagedWindow;
		if (num == IntPtr.Zero || !WindowGuard.CanManageWindow(num, Handle))
		{
			num = WindowGuard.GetForegroundManageableWindow(Handle);
		}
		if (num != IntPtr.Zero && _screenGridManager.TryGetZone(deviceName, zoneIndex, out var zone))
		{
			_screenGridManager.MoveWindowToZone(num, zone);
			_lastManagedWindow = num;
		}
	}

	private void RefreshThemeMenu()
	{
		if (_themeMenuItem == null)
		{
			return;
		}
		_themeMenuItem.DropDownItems.Clear();
		ThemePalette themePalette = ThemeCatalog.Get(_settings.ThemeKey);
		ToolStripMenuItem toolStripMenuItem = CreateMenuItem("Tüm ekranlar", MenuGlyph.Swatch(themePalette.AccentColor), null);
		foreach (ThemePalette theme in ThemeCatalog.All)
		{
			ToolStripMenuItem toolStripMenuItem2 = CreateMenuItem(theme.Name, MenuGlyph.Swatch(theme.AccentColor), (object? _, EventArgs _) =>
			{
				SetGlobalTheme(theme.Key);
			});
			toolStripMenuItem2.Checked = string.Equals(theme.Key, _settings.ThemeKey, StringComparison.OrdinalIgnoreCase);
			toolStripMenuItem.DropDownItems.Add(toolStripMenuItem2);
		}
		_themeMenuItem.DropDownItems.Add(toolStripMenuItem);
		_themeMenuItem.DropDownItems.Add(new ToolStripSeparator());
		Screen[] array = (from s in Screen.AllScreens
			orderby s.Bounds.Left, s.Bounds.Top
			select s).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			Screen screen = array[num];
			ThemePalette theme2 = _settings.GetTheme(screen.DeviceName);
			ToolStripMenuItem toolStripMenuItem3 = CreateMenuItem(BuildScreenMenuLabel(screen, num + 1) + " - " + theme2.Name, MenuGlyph.Swatch(theme2.AccentColor), null);
			ToolStripMenuItem toolStripMenuItem4 = CreateMenuItem("Tüm ekranlarla aynı kullan", MenuGlyph.Swatch(themePalette.AccentColor), (object? _, EventArgs _) =>
			{
				ClearScreenTheme(screen.DeviceName);
			});
			toolStripMenuItem4.Checked = !_settings.HasScreenTheme(screen.DeviceName);
			toolStripMenuItem3.DropDownItems.Add(toolStripMenuItem4);
			toolStripMenuItem3.DropDownItems.Add(new ToolStripSeparator());
			foreach (ThemePalette item in ThemeCatalog.All)
			{
				string deviceName = screen.DeviceName;
				string themeKey = item.Key;
				ToolStripMenuItem toolStripMenuItem5 = CreateMenuItem(item.Name, MenuGlyph.Swatch(item.AccentColor), (object? _, EventArgs _) =>
				{
					SetScreenTheme(deviceName, themeKey);
				});
				toolStripMenuItem5.Checked = string.Equals(item.Key, theme2.Key, StringComparison.OrdinalIgnoreCase);
				toolStripMenuItem3.DropDownItems.Add(toolStripMenuItem5);
			}
			_themeMenuItem.DropDownItems.Add(toolStripMenuItem3);
		}
	}

	private void SetGlobalTheme(string key)
	{
		_settings.SetGlobalTheme(key);
		_settings.Save();
		ApplyBrightnessOverlays();
		RefreshThemeMenu();
		UpdateTrayIcon();
	}

	private void SetScreenTheme(string deviceName, string key)
	{
		_settings.SetScreenTheme(deviceName, key);
		_settings.Save();
		ApplyBrightnessOverlays();
		RefreshThemeMenu();
	}

	private void ClearScreenTheme(string deviceName)
	{
		_settings.ClearScreenTheme(deviceName);
		_settings.Save();
		ApplyBrightnessOverlays();
		RefreshThemeMenu();
	}

	private void RefreshMaskColorMenu()
	{
		if (_maskColorMenuItem == null)
		{
			return;
		}
		_maskColorMenuItem.Image = MenuGlyph.Swatch(GetMaskColor().Color);
		_maskColorMenuItem.DropDownItems.Clear();
		foreach (MaskColorPalette color in MaskColorCatalog.All)
		{
			ToolStripMenuItem toolStripMenuItem = CreateMenuItem(color.Name, MenuGlyph.Swatch(color.Color), (object? _, EventArgs _) =>
			{
				SetMaskColor(color.Key);
			});
			toolStripMenuItem.Checked = string.Equals(color.Key, _settings.MaskColorKey, StringComparison.OrdinalIgnoreCase);
			_maskColorMenuItem.DropDownItems.Add(toolStripMenuItem);
		}
	}

	private void SetMaskColor(string key)
	{
		_settings.MaskColorKey = key;
		_settings.Save();
		ApplyMaskColor();
		RefreshMaskColorMenu();
	}

	public void ToggleMaskVisibility(bool save)
	{
		if (_maskEnabled)
		{
			HideMask(save);
		}
		else
		{
			ShowMask(save);
		}
		ShowStatusBalloon(_maskEnabled ? "Karartma perdesi açıldı" : "Karartma perdesi kapatıldı");
	}

	private void ShowMask(bool save)
	{
		_maskEnabled = true;
		_settings.MaskEnabled = true;
		if (save)
		{
			_settings.Save();
		}
		if (!Visible)
		{
			Show();
		}
		SyncWindowExclusion();
		ApplyLayout();
		RefreshMaskVisibilityMenu();
	}

	private void HideMask(bool save)
	{
		_maskEnabled = false;
		_settings.MaskEnabled = false;
		if (save)
		{
			_settings.Save();
		}
		_windowGuardTimer.Stop();
		_appBar?.Dispose();
		_appBar = null;
		Hide();
		RefreshMaskVisibilityMenu();
	}

	private void SyncWindowExclusion()
	{
		if (!_maskEnabled || !_preventWindowOverlap)
		{
			_windowGuardTimer.Stop();
			_appBar?.Dispose();
			_appBar = null;
			return;
		}
		if (_appBar == null)
		{
			_appBar = new AppBarController(Handle);
		}
		_windowGuardTimer.Start();
	}

	private void RefreshMaskVisibilityMenu()
	{
		if (_maskVisibilityMenuItem != null)
		{
			_maskVisibilityMenuItem.Text = (_maskEnabled ? "Karartma perdesini kapat" : "Karartma perdesini aç");
			_maskVisibilityMenuItem.Image = MenuGlyph.Zone();
		}
	}

	private void RefreshBrightnessMenu()
	{
		if (_brightnessMenuItem == null)
		{
			return;
		}
		_brightnessMenuItem.DropDownItems.Clear();
		Screen[] array = (from s in Screen.AllScreens
			orderby s.Bounds.Left, s.Bounds.Top
			select s).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			Screen screen = array[num];
			int brightnessPercent = _settings.GetBrightnessPercent(screen.DeviceName);
			ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem($"{BuildScreenMenuLabel(screen, num + 1)} - %{brightnessPercent}");
			int[] brightnessPresets = BrightnessPresets;
			foreach (int num3 in brightnessPresets)
			{
				string deviceName = screen.DeviceName;
				int percent = num3;
				ToolStripMenuItem toolStripMenuItem2 = new ToolStripMenuItem($"%{percent}")
				{
					Checked = (brightnessPercent == percent)
				};
				toolStripMenuItem2.Click += (object? _, EventArgs _) =>
				{
					SetScreenBrightness(deviceName, percent);
				};
				toolStripMenuItem.DropDownItems.Add(toolStripMenuItem2);
			}
			toolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
			string customDeviceName = screen.DeviceName;
			int customPercent = brightnessPercent;
			ToolStripMenuItem toolStripMenuItem3 = new ToolStripMenuItem("Özel değer...");
			toolStripMenuItem3.Click += (object? _, EventArgs _) =>
			{
				int? num4 = ShowBrightnessDialog(screen, customPercent);
				if (num4.HasValue)
				{
					int valueOrDefault = num4.GetValueOrDefault();
					SetScreenBrightness(customDeviceName, valueOrDefault);
				}
			};
			toolStripMenuItem.DropDownItems.Add(toolStripMenuItem3);
			toolStripMenuItem.DropDown.MouseWheel += (object? _, MouseEventArgs e) =>
			{
				AdjustScreenBrightness(customDeviceName, (e.Delta > 0) ? 5 : (-5));
			};
			_brightnessMenuItem.DropDownItems.Add(toolStripMenuItem);
		}
		_brightnessMenuItem.DropDownItems.Add(new ToolStripSeparator());
		_brightnessMenuItem.DropDownItems.Add("Tüm ekranlar %100", null, (object? _, EventArgs _) =>
		{
			_settings.ResetBrightness();
			_settings.Save();
			ApplyBrightnessOverlays();
			RefreshBrightnessMenu();
		});
	}

	private void SetScreenBrightness(string deviceName, int percent)
	{
		_settings.SetBrightnessPercent(deviceName, percent);
		RequestSave();
		ApplyBrightnessOverlays();
		RefreshBrightnessMenu();
	}

	private void AdjustTargetScreenBrightness(int delta)
	{
		AdjustScreenBrightness(PickTargetScreen(_settings).DeviceName, delta);
	}

	private void AdjustScreenBrightness(string deviceName, int delta)
	{
		int brightnessPercent = _settings.GetBrightnessPercent(deviceName);
		SetScreenBrightness(deviceName, Math.Clamp(brightnessPercent + delta, 20, 100));
	}

	private void ApplyBrightnessOverlays()
	{
		_brightnessOverlays.Apply(_settings);
	}

	private void AdjustAllScreensBrightness(int delta)
	{
		Screen[] allScreens = Screen.AllScreens;
		foreach (Screen screen in allScreens)
		{
			int brightnessPercent = _settings.GetBrightnessPercent(screen.DeviceName);
			_settings.SetBrightnessPercent(screen.DeviceName, Math.Clamp(brightnessPercent + delta, 20, 100));
		}
		RequestSave();
		ApplyBrightnessOverlays();
		RefreshBrightnessMenu();
	}

	private Rectangle? GetTrayIconRect()
	{
		if (!_trayIconReflectionTried)
		{
			_trayIconReflectionTried = true;
			try
			{
				FieldInfo[] fields = typeof(NotifyIcon).GetFields(BindingFlags.Instance | BindingFlags.NonPublic);
				foreach (FieldInfo fieldInfo in fields)
				{
					if (_trayIconWindow == null && typeof(NativeWindow).IsAssignableFrom(fieldInfo.FieldType))
					{
						_trayIconWindow = fieldInfo.GetValue(_trayIcon) as NativeWindow;
					}
					else if (!_trayIconIdFound && fieldInfo.FieldType == typeof(int) && fieldInfo.Name.Contains("id", StringComparison.OrdinalIgnoreCase) && fieldInfo.GetValue(_trayIcon) is int trayIconId)
					{
						_trayIconId = trayIconId;
						_trayIconIdFound = true;
					}
				}
			}
			catch
			{
				_trayIconWindow = null;
			}
		}
		nint num = _trayIconWindow?.Handle ?? IntPtr.Zero;
		if (num == IntPtr.Zero)
		{
			return null;
		}
		int[] array = ((!_trayIconIdFound) ? new int[3] { _trayIconId, 1, 0 } : new int[1] { _trayIconId });
		foreach (int uID in array)
		{
			NativeMethods.NOTIFYICONIDENTIFIER identifier = new NativeMethods.NOTIFYICONIDENTIFIER
			{
				cbSize = Marshal.SizeOf<NativeMethods.NOTIFYICONIDENTIFIER>(),
				hWnd = num,
				uID = (uint)uID,
				guidItem = Guid.Empty
			};
			if (NativeMethods.Shell_NotifyIconGetRect(ref identifier, out var iconLocation) == 0)
			{
				Rectangle value = iconLocation.ToRectangle();
				if (!value.IsEmpty)
				{
					return value;
				}
			}
		}
		return null;
	}

	private int? ShowBrightnessDialog(Screen screen, int currentPercent)
	{
		using Form form = new Form
		{
			Text = "Ekran parlaklığı",
			FormBorderStyle = FormBorderStyle.FixedDialog,
			StartPosition = FormStartPosition.CenterScreen,
			ClientSize = new Size(300, 135),
			MaximizeBox = false,
			MinimizeBox = false,
			ShowInTaskbar = false,
			TopMost = true
		};
		UiTheme.StyleDialog(form);
		using Label label = new Label
		{
			AutoSize = false,
			Text = screen.DeviceName + " parlaklık yüzdesi",
			Location = new Point(14, 14),
			Size = new Size(270, 22)
		};
		using NumericUpDown numericUpDown = new NumericUpDown
		{
			Minimum = 20m,
			Maximum = 100m,
			Value = Math.Clamp(currentPercent, 20, 100),
			Location = new Point(14, 44),
			Size = new Size(90, 24)
		};
		using Button button = new Button
		{
			Text = "Tamam",
			DialogResult = DialogResult.OK,
			Location = new Point(126, 92),
			Size = new Size(75, 28)
		};
		using Button button2 = new Button
		{
			Text = "İptal",
			DialogResult = DialogResult.Cancel,
			Location = new Point(209, 92),
			Size = new Size(75, 28)
		};
		UiTheme.StyleInput(numericUpDown);
		UiTheme.StyleButton(button);
		UiTheme.StyleButton(button2);
		form.Controls.AddRange(label, numericUpDown, button, button2);
		form.AcceptButton = button;
		form.CancelButton = button2;
		return (form.ShowDialog(this) == DialogResult.OK) ? new int?((int)numericUpDown.Value) : ((int?)null);
	}

	private static string BuildScreenMenuLabel(Screen screen, int index)
	{
		string value = (screen.Primary ? " (birincil)" : "");
		return $"Ekran {index}{value} • {screen.Bounds.Width}×{screen.Bounds.Height}";
	}

	private void SetOpacity(double value)
	{
		Opacity = value;
		_settings.Opacity = value;
		_settings.Save();
	}

	private void SetWidthFraction(double fraction)
	{
		_settings.WidthFraction = Math.Clamp(fraction, 0.05, 0.95);
		_settings.Save();
		ApplyLayout();
	}

	private bool IsOverGrip(Point location)
	{
		return location.X >= Width - 16;
	}

	private void UpdateWidthFromScreenX(int screenX, bool save, bool live)
	{
		Rectangle bounds = PickTargetScreen(_settings).Bounds;
		int max = Math.Max(160, bounds.Width - 260);
		int num = Math.Clamp(screenX - bounds.Left, 160, max);
		_settings.WidthFraction = (double)num / (double)bounds.Width;
		if (live)
		{
			ApplyLayoutLight();
			return;
		}
		ApplyLayout();
		if (save)
		{
			_settings.Save();
		}
	}

	private void ApplyLayout()
	{
		if (_maskEnabled)
		{
			Rectangle rectangle = CalculateMaskBounds(_settings);
			if (_settings.ReserveWorkArea && _preventWindowOverlap && _appBar != null)
			{
				_appBar.Reserve(rectangle);
			}
			_maskBounds = rectangle;
			Bounds = _maskBounds;
			NativeMethods.SetWindowPos(Handle, NativeMethods.HwndTopMost, _maskBounds.X, _maskBounds.Y, _maskBounds.Width, _maskBounds.Height, 80u);
			Invalidate();
			if (_preventWindowOverlap)
			{
				WindowGuard.KeepWindowsOutOf(_maskBounds, Handle);
			}
		}
	}

	private void ApplyLayoutLight()
	{
		if (_maskEnabled)
		{
			_maskBounds = CalculateMaskBounds(_settings);
			Bounds = _maskBounds;
			NativeMethods.SetWindowPos(Handle, NativeMethods.HwndTopMost, _maskBounds.X, _maskBounds.Y, _maskBounds.Width, _maskBounds.Height, 80u);
			Invalidate();
		}
	}

	private void RequestSave()
	{
		_savePending = true;
		_saveTimer.Stop();
		_saveTimer.Start();
	}

	private void FlushSave()
	{
		_saveTimer.Stop();
		if (_savePending)
		{
			_savePending = false;
			if (_settings.Save())
			{
				_saveFailures = 0;
			}
			else if (++_saveFailures <= 5 && !IsDisposed && !Disposing)
			{
				// Dosya geçici olarak kilitliyse (virüs tarayıcı, yedekleme...) değişiklik kaybolmasın.
				_savePending = true;
				_saveTimer.Start();
			}
		}
	}

	private void ShowStatusBalloon(string text)
	{
		try
		{
			_trayIcon.BalloonTipTitle = "Ekran Perdesi";
			_trayIcon.BalloonTipText = text;
			_trayIcon.ShowBalloonTip(1000);
		}
		catch
		{
		}
	}

	private void ShowWarningBalloon(string text)
	{
		try
		{
			_trayIcon.ShowBalloonTip(8000, "Ekran Perdesi", text, ToolTipIcon.Warning);
		}
		catch
		{
		}
	}

	private void ShowOnboardingIfNeeded()
	{
		if (_settings.OnboardingShown)
		{
			return;
		}
		_settings.OnboardingShown = true;
		_settings.Save();
		try
		{
			_trayIcon.ShowBalloonTip(5000, "Ekran Perdesi", "Ayarlar için tepsi simgesine sağ tıklayın. Perdeyi açıp kapatmak için Ctrl + Alt + P.", ToolTipIcon.Info);
		}
		catch
		{
		}
	}

	private static Rectangle CalculateMaskBounds(AppSettings settings)
	{
		Screen screen = PickTargetScreen(settings);
		int width = Math.Max(1, (int)Math.Round((double)screen.Bounds.Width * settings.WidthFraction));
		return new Rectangle(screen.Bounds.Left, screen.Bounds.Top, width, screen.Bounds.Height);
	}

	private static Screen PickTargetScreen(AppSettings settings)
	{
		Screen[] allScreens = Screen.AllScreens;
		Screen screen = allScreens.FirstOrDefault((Screen s) => string.Equals(s.DeviceName, settings.TargetDeviceName, StringComparison.OrdinalIgnoreCase));
		if (screen != null)
		{
			return screen;
		}
		return allScreens.Where((Screen s) => !s.Primary).OrderByDescending(ScreenArea).FirstOrDefault() ?? allScreens.OrderByDescending(ScreenArea).First();
	}

	private static long ScreenArea(Screen screen)
	{
		return (long)screen.Bounds.Width * (long)screen.Bounds.Height;
	}
}
