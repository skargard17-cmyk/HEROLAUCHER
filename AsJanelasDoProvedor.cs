using System.Collections.Generic;
using CefSharp;

namespace HeroLauncher;

public class AsJanelasDoProvedor : ILifeSpanHandler
{
	private readonly List<IBrowser> abertas = new List<IBrowser>();

	public bool OnBeforePopup(IWebBrowser b, IBrowser br, IFrame f, string url, string nome, WindowOpenDisposition d, bool gesto, IPopupFeatures p, IWindowInfo w, IBrowserSettings s, ref bool semJs, out IWebBrowser nova)
	{
		nova = null;
		return false;
	}

	public void OnAfterCreated(IWebBrowser b, IBrowser br)
	{
		if (br.IsPopup)
		{
			lock (abertas)
			{
				abertas.Add(br);
			}
		}
	}

	public bool DoClose(IWebBrowser b, IBrowser br)
	{
		return false;
	}

	public void OnBeforeClose(IWebBrowser b, IBrowser br)
	{
		lock (abertas)
		{
			abertas.RemoveAll((IBrowser x) => x.Identifier == br.Identifier);
		}
	}

	public void FecharTodas()
	{
		IBrowser[] array;
		lock (abertas)
		{
			array = abertas.ToArray();
		}
		IBrowser[] array2 = array;
		foreach (IBrowser browser in array2)
		{
			try
			{
				browser.GetHost().CloseBrowser(forceClose: true);
			}
			catch
			{
			}
		}
	}
}
