using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace EkranPerdesi;

internal sealed class DisplayGammaManager : IDisposable
{
	private const int RampChannelLength = 256;

	private const int RampLength = 768;

	private readonly Dictionary<string, ushort[]> _originalRamps = new Dictionary<string, ushort[]>(StringComparer.OrdinalIgnoreCase);

	/// <summary>Her ekrana en son başarıyla uyguladığımız rampa (dışarıdan sıfırlanmayı fark etmek için).</summary>
	private readonly Dictionary<string, ushort[]> _appliedRamps = new Dictionary<string, ushort[]>(StringComparer.OrdinalIgnoreCase);

	public bool Apply(string deviceName, int brightnessPercent, Color themeColor)
	{
		using DisplayDeviceContext displayDeviceContext = DisplayDeviceContext.Create(deviceName);
		if (!displayDeviceContext.IsValid)
		{
			return false;
		}
		if (!_originalRamps.ContainsKey(deviceName))
		{
			ushort[] array = new ushort[768];
			if (!NativeMethods.GetDeviceGammaRamp(displayDeviceContext.Handle, array))
			{
				return false;
			}
			if (LooksDimmed(array))
			{
				// Önceki kopya çöktüyse/zorla kapatıldıysa ekranda bizim kararttığımız rampa kalır.
				// Onu "özgün" sayarsak çıkışta ve "%100"de ekran kalıcı olarak karanlık kalırdı.
				Log.Warn($"{deviceName}: mevcut gama rampası önceden karartılmış görünüyor (R255={array[255]}); özgün değer olarak doğrusal rampa kabul edildi.");
				array = BuildIdentityRamp();
			}
			_originalRamps[deviceName] = array;
		}
		ushort[] ramp = BuildRamp(brightnessPercent, themeColor);
		if (NativeMethods.SetDeviceGammaRamp(displayDeviceContext.Handle, ramp))
		{
			_appliedRamps[deviceName] = ramp;
			return true;
		}
		_appliedRamps.Remove(deviceName);
		return false;
	}

	/// <summary>
	/// Uyguladığımız rampa Windows tarafından sıfırlanmış mı? (uyku/uyanma, kilit, RDP yeniden bağlanma,
	/// tam ekran oyun, sürücü sıfırlaması...). Yalnızca rampa özgün/doğrusal değere dönmüşse true döner;
	/// başka bir programın (ör. f.lux) bilerek ayarladığı rampayla çekişmeyiz.
	/// </summary>
	public bool WasResetExternally()
	{
		foreach (KeyValuePair<string, ushort[]> pair in _appliedRamps)
		{
			using DisplayDeviceContext displayDeviceContext = DisplayDeviceContext.Create(pair.Key);
			if (!displayDeviceContext.IsValid)
			{
				continue;
			}
			ushort[] current = new ushort[768];
			if (!NativeMethods.GetDeviceGammaRamp(displayDeviceContext.Handle, current) || current.AsSpan().SequenceEqual(pair.Value))
			{
				continue;
			}
			bool isOriginal = _originalRamps.TryGetValue(pair.Key, out ushort[]? original) && current.AsSpan().SequenceEqual(original);
			if (isOriginal || current.AsSpan().SequenceEqual(BuildIdentityRamp()))
			{
				return true;
			}
		}
		return false;
	}

	private static bool LooksDimmed(ushort[] ramp)
	{
		int max = Math.Max(ramp[255], Math.Max(ramp[511], ramp[767]));
		return max < 63569;
	}

	private static ushort[] BuildIdentityRamp()
	{
		ushort[] array = new ushort[768];
		FillChannel(array, 0, 1.0);
		FillChannel(array, 256, 1.0);
		FillChannel(array, 512, 1.0);
		return array;
	}

	public void RestoreExcept(IReadOnlySet<string> activeDevices)
	{
		string[] array = _originalRamps.Keys.Where((string device) => !activeDevices.Contains(device)).ToArray();
		foreach (string deviceName in array)
		{
			Restore(deviceName);
		}
	}

	public void Dispose()
	{
		string[] array = _originalRamps.Keys.ToArray();
		foreach (string deviceName in array)
		{
			Restore(deviceName);
		}
	}

	private void Restore(string deviceName)
	{
		if (!_originalRamps.TryGetValue(deviceName, out ushort[] value))
		{
			return;
		}
		using DisplayDeviceContext displayDeviceContext = DisplayDeviceContext.Create(deviceName);
		if (displayDeviceContext.IsValid)
		{
			NativeMethods.SetDeviceGammaRamp(displayDeviceContext.Handle, value);
		}
		_originalRamps.Remove(deviceName);
		_appliedRamps.Remove(deviceName);
	}

	private static ushort[] BuildRamp(int brightnessPercent, Color themeColor)
	{
		double brightness = (double)Math.Clamp(brightnessPercent, 20, 100) / 100.0;
		double tintStrength = ((themeColor.ToArgb() == Color.Black.ToArgb()) ? 0.0 : (Math.Clamp((double)(100 - brightnessPercent) / 100.0, 0.0, 0.65) * 0.45));
		double scale = BuildChannelScale(brightness, tintStrength, themeColor.R);
		double scale2 = BuildChannelScale(brightness, tintStrength, themeColor.G);
		double scale3 = BuildChannelScale(brightness, tintStrength, themeColor.B);
		ushort[] array = new ushort[768];
		FillChannel(array, 0, scale);
		FillChannel(array, 256, scale2);
		FillChannel(array, 512, scale3);
		return array;
	}

	private static double BuildChannelScale(double brightness, double tintStrength, byte colorValue)
	{
		double num = (double)(int)colorValue / 255.0;
		return brightness * (1.0 - tintStrength * (1.0 - num));
	}

	private static void FillChannel(ushort[] ramp, int offset, double scale)
	{
		for (int i = 0; i < 256; i++)
		{
			ramp[offset + i] = (ushort)Math.Clamp((int)Math.Round((double)(i * 257) * scale), 0, 65535);
		}
	}
}
