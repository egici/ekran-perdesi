using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace EkranPerdesi;

internal static class Program
{
	private const string MutexName = @"Local\EkranPerdesi.SingleInstance";

	private const string ToggleEventName = @"Local\EkranPerdesi.Toggle";

	private static int _errorDialogOpen;

	private static string? _lastErrorText;

	private static long _lastErrorTick;

	public static string Version => typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

	[STAThread]
	private static void Main()
	{
		bool createdNew;
		using (new Mutex(initiallyOwned: true, MutexName, out createdNew))
		{
			if (!createdNew)
			{
				// İkinci kez çalıştırma = çalışan kopyada perdeyi aç/kapat (görev çubuğuna sabitlenen simge böyle çalışır).
				SignalExistingInstance();
				return;
			}
			using EventWaitHandle waitObject = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, ToggleEventName);
			// Yüksek DPI modu (PerMonitorV2) proje dosyasındaki ApplicationHighDpiMode ile ayarlanır.
			ApplicationConfiguration.Initialize();
			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			UiTheme.ApplyDarkMenus();
			Application.ThreadException += (object _, ThreadExceptionEventArgs e) =>
			{
				ReportError("Arayüz iş parçacığında beklenmeyen hata", e.Exception, showDialog: true);
			};
			AppDomain.CurrentDomain.UnhandledException += (object _, UnhandledExceptionEventArgs e) =>
			{
				ReportError("Yakalanmamış hata (uygulama kapanıyor olabilir)", e.ExceptionObject as Exception, showDialog: e.IsTerminating);
			};
			Log.Info($"=== Ekran Perdesi {Version} başladı. PID={Environment.ProcessId}, exe={Environment.ProcessPath}, OS={Environment.OSVersion.Version}, DPI modu={Application.HighDpiMode}");
			Log.Info("Ekranlar: " + string.Join("; ", Screen.AllScreens.Select((Screen s) => $"{s.DeviceName} {s.Bounds.Width}x{s.Bounds.Height}@{s.Bounds.X},{s.Bounds.Y}{(s.Primary ? " birincil" : "")}")));
			AppSettings settings = AppSettings.Load();
			MaskForm form = new MaskForm(settings);
			try
			{
				RegisteredWaitHandle registeredWaitHandle = ThreadPool.RegisterWaitForSingleObject(waitObject, (object? _, bool _) =>
				{
					// Bu geri çağrı iş parçacığı havuzunda çalışır; form henüz hazır değilse ya da
					// kapanıyorsa BeginInvoke istisna fırlatır ve süreci çökertirdi.
					try
					{
						if (form.IsHandleCreated && !form.IsDisposed)
						{
							form.BeginInvoke(() =>
							{
								form.ToggleMaskVisibility(save: true);
							});
						}
					}
					catch (Exception exception)
					{
						Log.Warn("İkinci kopyadan gelen aç/kapat isteği işlenemedi", exception);
					}
				}, null, -1, executeOnlyOnce: false);
				Application.Run(form);
				registeredWaitHandle.Unregister(null);
			}
			finally
			{
				form.Dispose();
				Log.Info("=== Ekran Perdesi kapandı.");
			}
		}
	}

	private static void SignalExistingInstance()
	{
		try
		{
			using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting(ToggleEventName);
			eventWaitHandle.Set();
		}
		catch (Exception)
		{
			// Çalışan kopya henüz hazır değil ya da kapanıyor: sessizce çık.
		}
	}

	/// <summary>
	/// Hatayı günlüğe yazar. İletişim kutusu yalnızca gerektiğinde, aynı anda en fazla bir tane ve
	/// aynı hata için 30 saniyede bir kez gösterilir (zamanlayıcı kaynaklı hata fırtınasını önler).
	/// </summary>
	public static void ReportError(string context, Exception? exception, bool showDialog)
	{
		Log.Error(context, exception);
		if (!showDialog)
		{
			return;
		}
		string text = exception?.Message ?? "Bilinmeyen bir hata oluştu.";
		long now = Environment.TickCount64;
		if (text == _lastErrorText && now - _lastErrorTick < 30000)
		{
			return;
		}
		if (Interlocked.Exchange(ref _errorDialogOpen, 1) == 1)
		{
			return;
		}
		try
		{
			_lastErrorText = text;
			_lastErrorTick = now;
			MessageBox.Show(text + "\n\nAyrıntılar günlük dosyasına yazıldı:\n" + Log.FilePath, "Ekran Perdesi - Hata", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
		catch
		{
		}
		finally
		{
			Interlocked.Exchange(ref _errorDialogOpen, 0);
		}
	}
}
