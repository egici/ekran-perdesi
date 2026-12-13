using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace EkranPerdesi;

internal static class ThemeCatalog
{
	public const string DefaultKey = "neutral";

	public static readonly IReadOnlyList<ThemePalette> All = new ThemePalette[6]
	{
		new ThemePalette("neutral", "Nötr siyah", Color.Black, Color.FromArgb(37, 99, 235)),
		new ThemePalette("warm", "Sıcak akşam", Color.FromArgb(42, 24, 10), Color.FromArgb(245, 158, 11)),
		new ThemePalette("amber", "Kehribar", Color.FromArgb(64, 40, 0), Color.FromArgb(217, 119, 6)),
		new ThemePalette("paper", "Okuma modu", Color.FromArgb(43, 35, 25), Color.FromArgb(180, 83, 9)),
		new ThemePalette("night-red", "Gece kırmızısı", Color.FromArgb(70, 0, 0), Color.FromArgb(220, 38, 38)),
		new ThemePalette("cinema", "Sinema mavisi", Color.FromArgb(0, 18, 55), Color.FromArgb(14, 165, 233))
	};

	public static ThemePalette Get(string? key)
	{
		return All.FirstOrDefault((ThemePalette theme) => string.Equals(theme.Key, key, StringComparison.OrdinalIgnoreCase)) ?? All[0];
	}

	public static string NormalizeKey(string? key)
	{
		return Get(key).Key;
	}
}
