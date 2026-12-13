using System.Drawing;

namespace EkranPerdesi;

internal sealed class ThemePalette
{
	public string Key { get; }

	public string Name { get; }

	public Color OverlayColor { get; }

	public Color AccentColor { get; }

	public ThemePalette(string key, string name, Color overlayColor, Color accentColor)
	{
		Key = key;
		Name = name;
		OverlayColor = overlayColor;
		AccentColor = accentColor;
	}
}
