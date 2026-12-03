using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HeroLauncher;

public class FlashDoJogo : AxHost
{
	public delegate string AoPedir(string nome, string pedido);

	private ConnectionPointCookie ouvido;

	public AoPedir Pedido;

	public FlashDoJogo()
		: base("d27cdb6e-ae6d-11cf-96b8-444553540000")
	{
	}

	protected override void CreateSink()
	{
		try
		{
			ouvido = new ConnectionPointCookie(GetOcx(), new OuvidoDoFlash(this), typeof(IEventosDoFlash));
		}
		catch
		{
			ouvido = null;
		}
	}

	protected override void DetachSink()
	{
		try
		{
			if (ouvido != null)
			{
				ouvido.Disconnect();
			}
		}
		catch
		{
		}
		ouvido = null;
	}

	private void Por(string nome, object valor)
	{
		object ocx = GetOcx();
		ocx.GetType().InvokeMember(nome, BindingFlags.SetProperty, null, ocx, new object[1] { valor });
	}

	public void Abrir(string filme, string flashvars, string qualidade)
	{
		Flash15.Dentro(() =>
		{
			Por("WMode", "Window");
			Por("Quality2", qualidade);
			Por("AllowScriptAccess", "always");
			Por("AllowNetworking", "all");
			Por("BGColor", "000000");
			Por("FlashVars", flashvars);
			Por("Movie", filme);
		});
	}

	public void AoChamar(string pedido)
	{
		Match match = Regex.Match(pedido ?? "", "<invoke name=\"([^\"]*)\"");
		string nome = (match.Success ? WebUtility.HtmlDecode(match.Groups[1].Value) : "");
		string resposta = "<null/>";
		try
		{
			if (Pedido != null)
			{
				resposta = Pedido(nome, pedido) ?? "<null/>";
			}
		}
		catch
		{
		}
		try
		{
			Flash15.Dentro(() =>
			{
				object ocx = GetOcx();
				ocx.GetType().InvokeMember("SetReturnValue", BindingFlags.InvokeMethod, null, ocx, new object[1] { resposta });
			});
		}
		catch
		{
		}
	}
}
