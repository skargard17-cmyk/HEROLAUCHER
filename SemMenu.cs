using CefSharp;

namespace HeroLauncher;

public class SemMenu : IContextMenuHandler
{
	public void OnBeforeContextMenu(IWebBrowser b, IBrowser br, IFrame f, IContextMenuParams p, IMenuModel m)
	{
		m.Clear();
	}

	public bool OnContextMenuCommand(IWebBrowser b, IBrowser br, IFrame f, IContextMenuParams p, CefMenuCommand c, CefEventFlags e)
	{
		return false;
	}

	public void OnContextMenuDismissed(IWebBrowser b, IBrowser br, IFrame f)
	{
	}

	public bool RunContextMenu(IWebBrowser b, IBrowser br, IFrame f, IContextMenuParams p, IMenuModel m, IRunContextMenuCallback c)
	{
		return false;
	}
}
