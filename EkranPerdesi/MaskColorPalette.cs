using System.Drawing;

namespace EkranPerdesi;

internal sealed class MaskColorPalette
{
	public string Key { get; }

	public string Name { get; }

	public Color Color { get; }

	public MaskColorPalette(string key, string name, Color color)
	{
		Key = key;
		Name = name;
		Color = color;
	}
}
