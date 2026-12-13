using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class BrightnessOverlayManager : IDisposable
{
	private readonly Dictionary<string, BrightnessOverlayForm> _overlays = new Dictionary<string, BrightnessOverlayForm>(StringComparer.OrdinalIgnoreCase);

	private readonly DisplayGammaManager _gamma = new DisplayGammaManager();

	public void Apply(AppSettings settings)
	{
		HashSet<string> activeDevices = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Screen[] allScreens = Screen.AllScreens;
		foreach (Screen screen in allScreens)
		{
			int brightnessPercent = settings.GetBrightnessPercent(screen.DeviceName);
			if (brightnessPercent >= 100)
			{
				continue;
			}
			activeDevices.Add(screen.DeviceName);
			ThemePalette theme = settings.GetTheme(screen.DeviceName);
			if (_gamma.Apply(screen.DeviceName, brightnessPercent, theme.OverlayColor))
			{
				hashSet.Add(screen.DeviceName);
				if (_overlays.Remove(screen.DeviceName, out BrightnessOverlayForm value))
				{
					value.Dispose();
				}
				continue;
			}
			if (!_overlays.TryGetValue(screen.DeviceName, out BrightnessOverlayForm value2))
			{
				value2 = new BrightnessOverlayForm();
				_overlays[screen.DeviceName] = value2;
			}
			value2.Apply(screen.Bounds, brightnessPercent, theme.OverlayColor);
			if (!value2.Visible)
			{
				value2.Show();
				value2.Apply(screen.Bounds, brightnessPercent, theme.OverlayColor);
			}
		}
		_gamma.RestoreExcept(hashSet);
		string[] array = _overlays.Keys.Where((string device) => !activeDevices.Contains(device)).ToArray();
		foreach (string key in array)
		{
			_overlays[key].Dispose();
			_overlays.Remove(key);
		}
	}

	/// <summary>Gama rampası dışarıdan sıfırlandıysa true (çağıran yeniden Apply etmeli).</summary>
	public bool NeedsReapply()
	{
		return _gamma.WasResetExternally();
	}

	public void Dispose()
	{
		foreach (BrightnessOverlayForm value in _overlays.Values)
		{
			value.Dispose();
		}
		_overlays.Clear();
		_gamma.Dispose();
	}
}
