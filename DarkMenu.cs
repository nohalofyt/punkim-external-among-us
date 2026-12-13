using System.Drawing;
using System.Windows.Forms;

namespace Punkim;

internal sealed class DarkColorTable : ProfessionalColorTable
{
	public override Color ToolStripDropDownBackground => Color.FromArgb(19, 21, 28);

	public override Color ImageMarginGradientBegin => Color.FromArgb(19, 21, 28);

	public override Color ImageMarginGradientMiddle => Color.FromArgb(19, 21, 28);

	public override Color ImageMarginGradientEnd => Color.FromArgb(19, 21, 28);

	public override Color MenuBorder => Color.FromArgb(62, 66, 82);

	public override Color MenuItemBorder => Color.FromArgb(110, Theme.Accent);

	public override Color MenuItemSelected => Color.FromArgb(52, Theme.Accent);

	public override Color MenuItemSelectedGradientBegin => Color.FromArgb(52, Theme.Accent);

	public override Color MenuItemSelectedGradientEnd => Color.FromArgb(52, Theme.Accent);

	public override Color SeparatorDark => Color.FromArgb(45, 48, 60);

	public override Color SeparatorLight => Color.FromArgb(45, 48, 60);
}

internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
	public DarkMenuRenderer()
		: base(new DarkColorTable())
	{
		RoundedEdges = false;
	}

	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
	{
		e.TextColor = e.Item.Selected ? Color.White : Theme.TextDim;
		base.OnRenderItemText(e);
	}
}

internal static class DarkMenu
{
	public static ContextMenuStrip Create()
	{
		ContextMenuStrip menu = new ContextMenuStrip
		{
			BackColor = Color.FromArgb(19, 21, 28),
			ForeColor = Theme.TextDim,
			Renderer = new DarkMenuRenderer(),
			ShowImageMargin = false,
			Font = new Font("Segoe UI", 8.5f, FontStyle.Regular)
		};
		return menu;
	}
}
