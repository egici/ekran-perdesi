using System.Collections.Generic;

namespace EkranPerdesi;

internal sealed class ScreenGridZoneGroup
{
	public string Label { get; }

	public IReadOnlyList<ScreenGridZone> Zones { get; }

	public ScreenGridZoneGroup(string label, IReadOnlyList<ScreenGridZone> zones)
	{
		Label = label;
		Zones = zones;
	}
}
