using System;
using System.IO;
using Microsoft.Win32;

namespace EkranPerdesi;

internal static class StartupManager
{
	private const string RunKeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string ValueName = "EkranPerdesi";

	public static bool IsEnabled()
	{
		try
		{
			using RegistryKey? registryKey = Registry.CurrentUser.OpenSubKey(RunKeyPath);
			return registryKey?.GetValue(ValueName) is string value && !string.IsNullOrWhiteSpace(value);
		}
		catch
		{
			return false;
		}
	}

	/// <summary>
	/// "Windows ile başlat" açıkken exe taşınmış/yeniden adlandırılmışsa kayıt eski (artık olmayan) yolu
	/// gösterir: menüde işaretli görünür ama Windows açılışında hiçbir şey başlamaz. Kayıt, yalnızca
	/// gösterdiği dosya artık yoksa, çalışan exe'nin yoluna güncellenir.
	/// </summary>
	public static void RepairIfStale()
	{
		try
		{
			string? processPath = Environment.ProcessPath;
			if (string.IsNullOrWhiteSpace(processPath))
			{
				return;
			}
			using RegistryKey? registryKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
			if (registryKey?.GetValue(ValueName) is not string value || string.IsNullOrWhiteSpace(value))
			{
				return;
			}
			string registeredPath = value.Trim().Trim('"');
			if (string.Equals(registeredPath, processPath, StringComparison.OrdinalIgnoreCase) || File.Exists(registeredPath))
			{
				return;
			}
			registryKey.SetValue(ValueName, "\"" + processPath + "\"");
			Log.Warn("'Windows ile başlat' kaydı artık olmayan bir dosyayı gösteriyordu (" + registeredPath + "); şu anki exe yoluna güncellendi: " + processPath);
		}
		catch (Exception exception)
		{
			Log.Warn("'Windows ile başlat' kaydı denetlenemedi", exception);
		}
	}

	public static void SetEnabled(bool enabled)
	{
		try
		{
			using RegistryKey? registryKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true) ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);
			if (registryKey == null)
			{
				return;
			}
			if (enabled)
			{
				string? processPath = Environment.ProcessPath;
				if (!string.IsNullOrWhiteSpace(processPath))
				{
					registryKey.SetValue(ValueName, "\"" + processPath + "\"");
				}
			}
			else
			{
				registryKey.DeleteValue(ValueName, throwOnMissingValue: false);
			}
		}
		catch (Exception exception)
		{
			Log.Warn("'Windows ile başlat' ayarı değiştirilemedi", exception);
		}
	}
}
