using System;

namespace EkranPerdesi;

internal sealed class ScreenGridSettings
{
	public bool Enabled { get; set; }

	public int Rows { get; set; } = 2;

	public int Columns { get; set; } = 2;

	public bool ExcludeMaskArea { get; set; } = true;

	public bool DragSnapEnabled { get; set; }

	public ScreenGridSettings Normalize()
	{
		return new ScreenGridSettings
		{
			Enabled = Enabled,
			Rows = Math.Clamp(Rows, 1, 6),
			Columns = Math.Clamp(Columns, 1, 6),
			ExcludeMaskArea = ExcludeMaskArea,
			DragSnapEnabled = (DragSnapEnabled && Enabled)
		};
	}
}
