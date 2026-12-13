using System.Drawing;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class DarkColorTable : ProfessionalColorTable
{
	public override Color ToolStripDropDownBackground => UiTheme.Surface;

	public override Color ImageMarginGradientBegin => UiTheme.Surface;

	public override Color ImageMarginGradientMiddle => UiTheme.Surface;

	public override Color ImageMarginGradientEnd => UiTheme.Surface;

	public override Color MenuBorder => UiTheme.Border;

	public override Color MenuItemBorder => UiTheme.Hover;

	public override Color MenuItemSelected => UiTheme.Hover;

	public override Color MenuItemSelectedGradientBegin => UiTheme.Hover;

	public override Color MenuItemSelectedGradientEnd => UiTheme.Hover;

	public override Color MenuItemPressedGradientBegin => UiTheme.SurfaceAlt;

	public override Color MenuItemPressedGradientEnd => UiTheme.SurfaceAlt;

	public override Color SeparatorDark => UiTheme.Border;

	public override Color SeparatorLight => UiTheme.Border;

	public override Color CheckBackground => UiTheme.Accent;

	public override Color CheckSelectedBackground => UiTheme.Accent;

	public override Color CheckPressedBackground => UiTheme.Accent;

	public DarkColorTable()
	{
		UseSystemColors = false;
	}
}
