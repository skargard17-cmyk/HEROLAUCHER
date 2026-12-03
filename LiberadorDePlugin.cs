using CefSharp;

namespace HeroLauncher;

public class LiberadorDePlugin : IRequestContextHandler
{
	public bool OnBeforePluginLoad(string mimeType, string url, bool isMainFrame, string topOriginUrl, WebPluginInfo pluginInfo, ref PluginPolicy pluginPolicy)
	{
		pluginPolicy = PluginPolicy.Allow;
		return true;
	}

	public void OnRequestContextInitialized(IRequestContext requestContext)
	{
	}

	public IResourceRequestHandler GetResourceRequestHandler(IBrowser browser, IFrame frame, IRequest request, bool isNavigation, bool isDownload, string requestInitiator, ref bool disableDefaultHandling)
	{
		return null;
	}
}
