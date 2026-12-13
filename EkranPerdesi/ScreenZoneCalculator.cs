using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace EkranPerdesi;

internal static class ScreenZoneCalculator
{
	public static ScreenGridGeometry? Calculate(Screen screen, AppSettings settings, Rectangle? maskBounds)
	{
		ScreenGridSettings gridLayout = settings.GetGridLayout(screen.DeviceName);
		if (!gridLayout.Enabled)
		{
			return null;
		}
		Rectangle usableBounds = screen.Bounds;
		if (gridLayout.ExcludeMaskArea && maskBounds.HasValue)
		{
			Rectangle valueOrDefault = maskBounds.GetValueOrDefault();
			if (valueOrDefault.IntersectsWith(screen.Bounds))
			{
				Rectangle rectangle = Rectangle.Intersect(valueOrDefault, screen.Bounds);
				if (rectangle.Left <= usableBounds.Left + 1 && rectangle.Width > 0)
				{
					usableBounds = Rectangle.FromLTRB(Math.Min(usableBounds.Right - 1, rectangle.Right), usableBounds.Top, usableBounds.Right, usableBounds.Bottom);
				}
			}
		}
		if (usableBounds.Width < gridLayout.Columns || usableBounds.Height < gridLayout.Rows)
		{
			return null;
		}
		List<ScreenGridZone> list = new List<ScreenGridZone>();
		int num = 1;
		for (int i = 0; i < gridLayout.Rows; i++)
		{
			int top = usableBounds.Top + i * usableBounds.Height / gridLayout.Rows;
			int bottom = usableBounds.Top + (i + 1) * usableBounds.Height / gridLayout.Rows;
			for (int j = 0; j < gridLayout.Columns; j++)
			{
				int left = usableBounds.Left + j * usableBounds.Width / gridLayout.Columns;
				int right = usableBounds.Left + (j + 1) * usableBounds.Width / gridLayout.Columns;
				list.Add(new ScreenGridZone(screen.DeviceName, num++, Rectangle.FromLTRB(left, top, right, bottom)));
			}
		}
		return new ScreenGridGeometry(screen, gridLayout, usableBounds, list);
	}
}
