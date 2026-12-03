using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CefSharp;
using CefSharp.WinForms;

namespace HeroLauncher;

public class JanelaDeLogin : Form
{
	public delegate void AoReceber(string json);

	public bool Entregou;

	private readonly string numero;

	private readonly ChromiumWebBrowser tela;

	private readonly AsJanelasDoProvedor popups = new AsJanelasDoProvedor();

	public event AoReceber Recebeu;

	public JanelaDeLogin(string provedor, string numero)
	{
		JanelaDeLogin janelaDeLogin = this;
		this.numero = numero;
		Text = "Entrar com o " + ((provedor == "google") ? "Google" : "Facebook") + " — Hero Legend Online";
		StartPosition = FormStartPosition.CenterParent;
		ClientSize = new Size(520, 660);
		MinimizeBox = false;
		BackColor = Color.FromArgb(11, 8, 6);
		try
		{
			Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		string address = "https://herolegend.com.br/entrar/" + provedor + "?de=launcher&n=" + numero;
		tela = new ChromiumWebBrowser(address, Programa.ContextoDoJogo());
		tela.Dock = DockStyle.Fill;
		tela.MenuHandler = new SemMenu();
		tela.ConsoleMessage += (object s, ConsoleMessageEventArgs e) =>
		{
			string text = e.Message ?? "";
			if (text.StartsWith("[HL-ENTRAR] "))
			{
				string text2 = e.Source ?? "";
				if (text2.StartsWith("https://herolegend.com.br/") || text2 == "https://herolegend.com.br")
				{
					string text3 = text.Substring(12);
					if (text3.IndexOf("\"n\":\"" + numero + "\"", StringComparison.Ordinal) >= 0)
					{
						janelaDeLogin.Entregar(text3);
					}
				}
			}
		};
		tela.AddressChanged += (object s, AddressChangedEventArgs e) =>
		{
			string text = e.Address ?? "";
			if (text.StartsWith("https://herolegend.com.br/"))
			{
				Dictionary<string, string> dictionary = CamposDaVolta(text);
				if (dictionary.TryGetValue("state", out var value) && !(value != "hl-entrar:launcher:" + numero))
				{
					dictionary.TryGetValue("access_token", out var value2);
					dictionary.TryGetValue("error", out var value3);
					janelaDeLogin.Entregar("{\"tipo\":\"hl-entrar\",\"n\":" + JanelaHtml.Json(numero) + ",\"provedor\":\"facebook\",\"credencial\":" + (string.IsNullOrEmpty(value2) ? "null" : JanelaHtml.Json(value2)) + ",\"erro\":" + (string.IsNullOrEmpty(value3) ? "null" : JanelaHtml.Json("O login com o Facebook foi cancelado.")) + "}");
				}
			}
		};
		tela.LifeSpanHandler = popups;
		FormClosing += (object param0, FormClosingEventArgs param1) =>
		{
			popups.FecharTodas();
		};
		Controls.Add(tela);
	}

	private void Entregar(string json)
	{
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				if (!Entregou)
				{
					Entregou = true;
					if (Recebeu != null)
					{
						Recebeu(json);
					}
					Close();
				}
			}));
		}
		catch
		{
		}
	}

	private static Dictionary<string, string> CamposDaVolta(string endereco)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		char[] array = new char[2] { '?', '#' };
		foreach (char c in array)
		{
			int num = endereco.IndexOf(c);
			if (num < 0)
			{
				continue;
			}
			string text = endereco.Substring(num + 1);
			int num2 = ((c == '?') ? text.IndexOf('#') : (-1));
			if (num2 >= 0)
			{
				text = text.Substring(0, num2);
			}
			string[] array2 = text.Split('&');
			foreach (string text2 in array2)
			{
				int num3 = text2.IndexOf('=');
				if (num3 > 0)
				{
					try
					{
						dictionary[Uri.UnescapeDataString(text2.Substring(0, num3))] = Uri.UnescapeDataString(text2.Substring(num3 + 1).Replace('+', ' '));
					}
					catch
					{
					}
				}
			}
		}
		return dictionary;
	}
}
