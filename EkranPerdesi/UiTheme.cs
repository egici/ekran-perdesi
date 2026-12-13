using System;
using System.Drawing;
using System.Windows.Forms;

namespace EkranPerdesi;

internal static class UiTheme
{
	public static readonly Color Surface = Color.FromArgb(32, 33, 38);

	public static readonly Color SurfaceAlt = Color.FromArgb(40, 41, 47);

	public static readonly Color Hover = Color.FromArgb(55, 90, 165);

	public static readonly Color Border = Color.FromArgb(60, 62, 70);

	public static readonly Color Text = Color.FromArgb(232, 234, 240);

	public static readonly Color SubtleText = Color.FromArgb(150, 153, 162);

	public static readonly Color Accent = Color.FromArgb(56, 132, 255);

	public static void ApplyDarkMenus()
	{
		ToolStripManager.Renderer = new DarkMenuRenderer();
	}

	public static void ApplyDarkTitleBar(nint handle)
	{
		if (handle != IntPtr.Zero)
		{
			int pvAttribute = 1;
			if (NativeMethods.DwmSetWindowAttribute(handle, 20, ref pvAttribute, 4) != 0)
			{
				NativeMethods.DwmSetWindowAttribute(handle, 19, ref pvAttribute, 4);
			}
		}
	}

	public static void StyleDialog(Form dialog)
	{
		dialog.BackColor = Surface;
		dialog.ForeColor = Text;
		dialog.HandleCreated += (object? _, EventArgs _) =>
		{
			ApplyDarkTitleBar(dialog.Handle);
		};
	}

	public static void StyleButton(Button button)
	{
		button.FlatStyle = FlatStyle.Flat;
		button.BackColor = SurfaceAlt;
		button.ForeColor = Text;
		button.FlatAppearance.BorderColor = Border;
		button.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 54, 62);
	}

	public static void StyleInput(Control input)
	{
		input.BackColor = SurfaceAlt;
		input.ForeColor = Text;
	}
}
