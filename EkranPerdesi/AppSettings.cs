using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class AppSettings
{
	public const int MinimumBrightnessPercent = 20;

	/// <summary>Ayar dizinini değiştiren ortam değişkeni (test ve taşınabilir kullanım için). Boşsa %APPDATA%\EkranPerdesi.</summary>
	public const string SettingsDirectoryVariable = "EKRANPERDESI_AYAR_DIZINI";

	private static readonly JsonSerializerOptions ReadOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		AllowTrailingCommas = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		NumberHandling = JsonNumberHandling.AllowReadingFromString
	};

	private static readonly JsonSerializerOptions WriteOptions = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	internal static string SettingsDirectory
	{
		get
		{
			string? overrideDirectory = Environment.GetEnvironmentVariable(SettingsDirectoryVariable);
			if (!string.IsNullOrWhiteSpace(overrideDirectory))
			{
				return overrideDirectory;
			}
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EkranPerdesi");
		}
	}

	/// <summary>Son yüklemede kullanıcıya gösterilmesi gereken uyarı (ör. bozuk ayar dosyası); yoksa null.</summary>
	[JsonIgnore]
	public string? LoadWarning { get; private set; }

	/// <summary>Bu sürümün tanımadığı alanlar (daha yeni/eski sürümlerden) kaydederken korunur.</summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? ExtraFields { get; set; }

	private static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

	private static string LegacySettingsPath => Path.Combine(AppContext.BaseDirectory, "settings.json");

	public string TargetDeviceName { get; set; } = "\\\\.\\DISPLAY2";

	public double WidthFraction { get; set; } = 0.5;

	public double Opacity { get; set; } = 1.0;

	public bool ReserveWorkArea { get; set; } = true;

	public bool PreventWindowOverlap { get; set; } = true;

	public bool MaskEnabled { get; set; }

	public bool OnboardingShown { get; set; }

	public bool BreakReminderEnabled { get; set; }

	public string ThemeKey { get; set; } = "neutral";

	public string MaskColorKey { get; set; } = "black";

	public Dictionary<string, int> ScreenBrightnessPercent { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, string> ScreenThemeKey { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, ScreenGridSettings> ScreenGridLayouts { get; set; } = new Dictionary<string, ScreenGridSettings>(StringComparer.OrdinalIgnoreCase);

	public static AppSettings Load()
	{
		string? path;
		if (File.Exists(SettingsPath))
		{
			path = SettingsPath;
		}
		else
		{
			path = (File.Exists(LegacySettingsPath) ? LegacySettingsPath : null);
		}
		if (path == null)
		{
			Log.Info("Ayar dosyası yok, varsayılan ayarlarla başlanıyor: " + SettingsPath);
			return new AppSettings();
		}
		try
		{
			string json = ReadAllTextShared(path);
			AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json, ReadOptions);
			if (loaded == null)
			{
				throw new JsonException("Ayar dosyası boş (null).");
			}
			AppSettings normalized = loaded.Normalize();
			Log.Info($"Ayarlar okundu: {path} (perde={(normalized.MaskEnabled ? "açık" : "kapalı")}, hedef={normalized.TargetDeviceName}, genişlik={normalized.WidthFraction:0.###}, opaklık={normalized.Opacity:0.##}, tema={normalized.ThemeKey}, parlaklık=[{string.Join(", ", normalized.ScreenBrightnessPercent.Select((KeyValuePair<string, int> pair) => pair.Key + "=%" + pair.Value))}])");
			return normalized;
		}
		catch (Exception exception)
		{
			// Bozuk dosyayı sessizce varsayılanlarla ezmek yerine yedeğe al, kullanıcıya haber ver.
			string? backupPath = QuarantineCorruptFile(path);
			Log.Error("Ayar dosyası okunamadı, varsayılan ayarlar kullanılacak: " + path + ((backupPath != null) ? (" (bozuk kopya: " + backupPath + ")") : ""), exception);
			return new AppSettings
			{
				LoadWarning = "Ayar dosyası okunamadı; varsayılan ayarlar yüklendi." + ((backupPath != null) ? (" Eski dosya şuraya kopyalandı: " + Path.GetFileName(backupPath)) : "")
			};
		}
	}

	/// <summary>Ayarları atomik olarak (geçici dosya + yer değiştirme) yazar. Başarılıysa true döner.</summary>
	public bool Save()
	{
		Exception? lastError = null;
		for (int attempt = 0; attempt < 3; attempt++)
		{
			try
			{
				Directory.CreateDirectory(SettingsDirectory);
				string contents = JsonSerializer.Serialize(Normalize(), WriteOptions);
				string temporaryPath = SettingsPath + ".tmp";
				File.WriteAllText(temporaryPath, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				File.Move(temporaryPath, SettingsPath, overwrite: true);
				return true;
			}
			catch (Exception exception)
			{
				lastError = exception;
				Thread.Sleep(40);
			}
		}
		Log.Error("Ayarlar kaydedilemedi: " + SettingsPath, lastError);
		return false;
	}

	private static string ReadAllTextShared(string path)
	{
		using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
		using StreamReader reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
		return reader.ReadToEnd();
	}

	private static string? QuarantineCorruptFile(string path)
	{
		try
		{
			string backupPath = Path.Combine(SettingsDirectory, "settings.bozuk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
			Directory.CreateDirectory(SettingsDirectory);
			File.Copy(path, backupPath, overwrite: true);
			return backupPath;
		}
		catch
		{
			return null;
		}
	}

	public int GetBrightnessPercent(string deviceName)
	{
		foreach (KeyValuePair<string, int> item in ScreenBrightnessPercent ?? new Dictionary<string, int>())
		{
			if (string.Equals(item.Key, deviceName, StringComparison.OrdinalIgnoreCase))
			{
				return ClampBrightness(item.Value);
			}
		}
		return 100;
	}

	public void SetBrightnessPercent(string deviceName, int percent)
	{
		if (!string.IsNullOrWhiteSpace(deviceName))
		{
			if (ScreenBrightnessPercent == null)
			{
				Dictionary<string, int> dictionary = (ScreenBrightnessPercent = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
			}
			percent = ClampBrightness(percent);
			if (percent >= 100)
			{
				ScreenBrightnessPercent.Remove(deviceName);
			}
			else
			{
				ScreenBrightnessPercent[deviceName] = percent;
			}
		}
	}

	public void ResetBrightness()
	{
		if (ScreenBrightnessPercent == null)
		{
			Dictionary<string, int> dictionary = (ScreenBrightnessPercent = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
		}
		ScreenBrightnessPercent.Clear();
	}

	public ThemePalette GetTheme(string deviceName)
	{
		if (ScreenThemeKey != null)
		{
			foreach (KeyValuePair<string, string> item in ScreenThemeKey)
			{
				if (string.Equals(item.Key, deviceName, StringComparison.OrdinalIgnoreCase))
				{
					return ThemeCatalog.Get(item.Value);
				}
			}
		}
		return ThemeCatalog.Get(ThemeKey);
	}

	public void SetGlobalTheme(string key)
	{
		ThemeKey = ThemeCatalog.NormalizeKey(key);
		if (ScreenThemeKey == null)
		{
			Dictionary<string, string> dictionary = (ScreenThemeKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
		}
		ScreenThemeKey.Clear();
	}

	public void SetScreenTheme(string deviceName, string key)
	{
		if (!string.IsNullOrWhiteSpace(deviceName))
		{
			if (ScreenThemeKey == null)
			{
				Dictionary<string, string> dictionary = (ScreenThemeKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
			}
			ScreenThemeKey[deviceName] = ThemeCatalog.NormalizeKey(key);
		}
	}

	public void ClearScreenTheme(string deviceName)
	{
		if (!string.IsNullOrWhiteSpace(deviceName))
		{
			if (ScreenThemeKey == null)
			{
				Dictionary<string, string> dictionary = (ScreenThemeKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
			}
			ScreenThemeKey.Remove(deviceName);
		}
	}

	public bool HasScreenTheme(string deviceName)
	{
		return ScreenThemeKey?.ContainsKey(deviceName) ?? false;
	}

	public ScreenGridSettings GetGridLayout(string deviceName)
	{
		if (ScreenGridLayouts == null)
		{
			Dictionary<string, ScreenGridSettings> dictionary = (ScreenGridLayouts = new Dictionary<string, ScreenGridSettings>(StringComparer.OrdinalIgnoreCase));
		}
		if (ScreenGridLayouts.TryGetValue(deviceName, out ScreenGridSettings value))
		{
			return value.Normalize();
		}
		return new ScreenGridSettings();
	}

	public void SetGridLayout(string deviceName, bool enabled, int columns, int rows)
	{
		if (!string.IsNullOrWhiteSpace(deviceName))
		{
			ScreenGridSettings gridLayout = GetGridLayout(deviceName);
			bool enabled2 = gridLayout.Enabled;
			gridLayout.Enabled = enabled;
			gridLayout.Columns = Math.Clamp(columns, 1, 6);
			gridLayout.Rows = Math.Clamp(rows, 1, 6);
			gridLayout.DragSnapEnabled = enabled;
			if (!enabled2 & enabled)
			{
				gridLayout.ExcludeMaskArea = true;
			}
			ScreenGridLayouts[deviceName] = gridLayout.Normalize();
		}
	}

	public void SetGridExcludeMask(string deviceName, bool excludeMaskArea)
	{
		if (!string.IsNullOrWhiteSpace(deviceName))
		{
			ScreenGridSettings gridLayout = GetGridLayout(deviceName);
			gridLayout.ExcludeMaskArea = excludeMaskArea;
			ScreenGridLayouts[deviceName] = gridLayout.Normalize();
		}
	}

	/// <summary>
	/// Şu anda BAĞLI ekranlardan en az birinde ızgara açık mı? (Artık bağlı olmayan ekranların
	/// eski kayıtları sürükle-bırak yoklama zamanlayıcısını boşuna çalıştırmasın.)
	/// </summary>
	public bool HasAnyEnabledGrid()
	{
		if (ScreenGridLayouts == null)
		{
			return false;
		}
		foreach (Screen screen in Screen.AllScreens)
		{
			if (ScreenGridLayouts.TryGetValue(screen.DeviceName, out ScreenGridSettings? value) && value != null && value.Enabled)
			{
				return true;
			}
		}
		return false;
	}

	private AppSettings Normalize()
	{
		return new AppSettings
		{
			TargetDeviceName = (string.IsNullOrWhiteSpace(TargetDeviceName) ? "\\\\.\\DISPLAY2" : TargetDeviceName),
			WidthFraction = (double.IsFinite(WidthFraction) ? Math.Clamp(WidthFraction, 0.05, 0.95) : 0.5),
			Opacity = (double.IsFinite(Opacity) ? Math.Clamp(Opacity, 0.2, 1.0) : 1.0),
			ReserveWorkArea = ReserveWorkArea,
			PreventWindowOverlap = PreventWindowOverlap,
			MaskEnabled = MaskEnabled,
			OnboardingShown = OnboardingShown,
			BreakReminderEnabled = BreakReminderEnabled,
			ThemeKey = ThemeCatalog.NormalizeKey(ThemeKey),
			MaskColorKey = MaskColorCatalog.NormalizeKey(MaskColorKey),
			ScreenBrightnessPercent = NormalizeBrightness(),
			ScreenThemeKey = NormalizeScreenThemes(),
			ScreenGridLayouts = NormalizeGridLayouts(),
			ExtraFields = ExtraFields
		};
	}

	private Dictionary<string, int> NormalizeBrightness()
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		if (ScreenBrightnessPercent == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<string, int> item in ScreenBrightnessPercent)
		{
			if (!string.IsNullOrWhiteSpace(item.Key))
			{
				int num = ClampBrightness(item.Value);
				if (num < 100)
				{
					dictionary[item.Key] = num;
				}
			}
		}
		return dictionary;
	}

	private Dictionary<string, string> NormalizeScreenThemes()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (ScreenThemeKey == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<string, string> item in ScreenThemeKey)
		{
			if (!string.IsNullOrWhiteSpace(item.Key))
			{
				dictionary[item.Key] = ThemeCatalog.NormalizeKey(item.Value);
			}
		}
		return dictionary;
	}

	private Dictionary<string, ScreenGridSettings> NormalizeGridLayouts()
	{
		Dictionary<string, ScreenGridSettings> dictionary = new Dictionary<string, ScreenGridSettings>(StringComparer.OrdinalIgnoreCase);
		if (ScreenGridLayouts == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<string, ScreenGridSettings> screenGridLayout in ScreenGridLayouts)
		{
			if (!string.IsNullOrWhiteSpace(screenGridLayout.Key))
			{
				dictionary[screenGridLayout.Key] = (screenGridLayout.Value ?? new ScreenGridSettings()).Normalize();
			}
		}
		return dictionary;
	}

	private static int ClampBrightness(int percent)
	{
		return Math.Clamp(percent, 20, 100);
	}
}
