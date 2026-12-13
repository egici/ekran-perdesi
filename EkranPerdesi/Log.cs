using System;
using System.IO;
using System.Text;

namespace EkranPerdesi;

/// <summary>
/// Küçük, bağımlılıksız günlük (log) yazıcısı.
/// Dosya: %APPDATA%\EkranPerdesi\EkranPerdesi.log (512 KB'ı geçince .1 olarak döndürülür).
/// Hiçbir koşulda istisna fırlatmaz; günlük yazılamıyorsa uygulama çalışmaya devam eder.
/// </summary>
internal static class Log
{
	private const long MaxBytes = 512 * 1024;

	private static readonly object Gate = new object();

	public static string FilePath => Path.Combine(AppSettings.SettingsDirectory, "EkranPerdesi.log");

	public static void Info(string message)
	{
		Write("BILGI", message, null);
	}

	public static void Warn(string message, Exception? exception = null)
	{
		Write("UYARI", message, exception);
	}

	public static void Error(string message, Exception? exception = null)
	{
		Write("HATA ", message, exception);
	}

	private static void Write(string level, string message, Exception? exception)
	{
		try
		{
			StringBuilder builder = new StringBuilder();
			builder.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
			builder.Append(" [").Append(level).Append("] ").Append(message);
			if (exception != null)
			{
				builder.Append(" | ").Append(exception);
			}
			builder.Append("\r\n");
			lock (Gate)
			{
				string path = FilePath;
				Directory.CreateDirectory(Path.GetDirectoryName(path)!);
				try
				{
					FileInfo info = new FileInfo(path);
					if (info.Exists && info.Length > MaxBytes)
					{
						File.Move(path, path + ".1", overwrite: true);
					}
				}
				catch
				{
				}
				File.AppendAllText(path, builder.ToString(), Encoding.UTF8);
			}
		}
		catch
		{
		}
	}
}
