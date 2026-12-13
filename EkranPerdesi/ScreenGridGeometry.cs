using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class ScreenGridGeometry
{
	public Screen Screen { get; }

	public ScreenGridSettings Layout { get; }

	public Rectangle UsableBounds { get; }

	public IReadOnlyList<ScreenGridZone> Zones { get; }

	public ScreenGridGeometry(Screen screen, ScreenGridSettings layout, Rectangle usableBounds, IReadOnlyList<ScreenGridZone> zones)
	{
		Screen = screen;
		Layout = layout;
		UsableBounds = usableBounds;
		Zones = zones;
	}
}
