using System.Drawing;

namespace EkranPerdesi;

internal readonly record struct ScreenGridZone(string DeviceName, int Index, Rectangle Bounds);
