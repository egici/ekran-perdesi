using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
	public DarkMenuRenderer()
		: base(new DarkColorTable())
	{
		RoundedEdges = true;
	}

	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
	{
		if (!e.Item.Enabled)
		{
			e.TextColor = UiTheme.SubtleText;
		}
		else if (e.Item.Selected)
		{
			e.TextColor = Color.White;
		}
		else
		{
			e.TextColor = UiTheme.Text;
		}
		base.OnRenderItemText(e);
	}

	protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
	{
		ToolStripItem? item = e.Item;
		e.ArrowColor = ((item != null && item.Selected) ? Color.White : UiTheme.Text);
		base.OnRenderArrow(e);
	}

	protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
	{
		using SolidBrush brush = new SolidBrush(UiTheme.Surface);
		e.Graphics.FillRectangle(brush, e.AffectedBounds);
	}

	protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
	{
		Rectangle bounds = e.Item.Bounds;
		int num = bounds.Height / 2;
		using Pen pen = new Pen(UiTheme.Border);
		e.Graphics.SmoothingMode = SmoothingMode.None;
		e.Graphics.DrawLine(pen, bounds.Left + 24, num, bounds.Right - 8, num);
	}
}
