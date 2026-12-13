using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace EkranPerdesi;

internal static class MaskColorCatalog
{
	public const string DefaultKey = "black";

	public static readonly IReadOnlyList<MaskColorPalette> All = new MaskColorPalette[5]
	{
		new MaskColorPalette("black", "Siyah", Color.Black),
		new MaskColorPalette("soft-black", "Yumuşak siyah", Color.FromArgb(4, 4, 5)),
		new MaskColorPalette("warm-black", "Sıcak siyah", Color.FromArgb(8, 5, 3)),
		new MaskColorPalette("cold-black", "Soğuk siyah", Color.FromArgb(0, 5, 12)),
		new MaskColorPalette("night-red", "Gece kırmızısı", Color.FromArgb(10, 0, 0))
	};

	public static MaskColorPalette Get(string? key)
	{
		return All.FirstOrDefault((MaskColorPalette color) => string.Equals(color.Key, key, StringComparison.OrdinalIgnoreCase)) ?? All[0];
	}

	public static string NormalizeKey(string? key)
	{
		return Get(key).Key;
	}
}
