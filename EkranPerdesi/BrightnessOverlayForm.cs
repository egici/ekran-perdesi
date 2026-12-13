using System;
using System.Drawing;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class BrightnessOverlayForm : Form
{
	protected override bool ShowWithoutActivation => true;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 134217888;
			return createParams;
		}
	}

	public BrightnessOverlayForm()
	{
		BackColor = Color.Black;
		DoubleBuffered = true;
		Enabled = false;
		FormBorderStyle = FormBorderStyle.None;
		ShowInTaskbar = false;
		StartPosition = FormStartPosition.Manual;
		TopMost = true;
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 132)
		{
			m.Result = new IntPtr(-1);
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	public void Apply(Rectangle bounds, int brightnessPercent, Color overlayColor)
	{
		BackColor = overlayColor;
		Bounds = bounds;
		Opacity = Math.Clamp((double)(100 - brightnessPercent) / 100.0, 0.0, 0.8);
		if (IsHandleCreated)
		{
			NativeMethods.SetWindowPos(Handle, NativeMethods.HwndTopMost, bounds.X, bounds.Y, bounds.Width, bounds.Height, 80u);
		}
	}
}
