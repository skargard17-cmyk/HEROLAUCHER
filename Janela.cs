using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HeroLauncher;

public class Janela : JanelaHtml
{
	private JanelaDoJogo jogo;

	private JanelaDeLogin janelaDeLogin;

	private WebClient baixando;

	public Janela()
		: base("index.html", Programa.TamanhoNaTela(980, 750))
	{
		MaximizeBox = false;
	}

	protected override void AoSerChamado()
	{
		if (jogo == null || jogo.IsDisposed)
		{
			base.AoSerChamado();
			Pausar(sim: false);
		}
	}

	protected override string ScriptDeInicio()
	{
		StringBuilder stringBuilder = new StringBuilder("window.hlIniciar && window.hlIniciar({");
		stringBuilder.Append("\"servidor\":").Append(JanelaHtml.Json(Programa.Servidor));
		stringBuilder.Append(",\"site\":").Append(JanelaHtml.Json("https://herolegend.com.br"));
		stringBuilder.Append(",\"versao\":").Append(JanelaHtml.Json("2.7.5"));
		stringBuilder.Append(",\"arquitetura\":").Append(JanelaHtml.Json(Programa.Arquitetura));
		stringBuilder.Append(",\"lembrado\":").Append(JanelaHtml.Json(LoginLembrado.Ler()));
		return stringBuilder.Append("});").ToString();
	}

	protected override void Atender(string pedido)
	{
		if (pedido.StartsWith("LEMBRAR "))
		{
			LoginLembrado.Guardar(pedido.Substring(8).Trim());
		}
		else if (pedido == "ESQUECER")
		{
			LoginLembrado.Esquecer();
		}
		else if (pedido.StartsWith("ATUALIZAR_LAUNCHER "))
		{
			string text = JanelaHtml.DeBase64(pedido.Substring(19).Trim());
			if (text != null)
			{
				AtualizarLauncher(text);
			}
		}
		else if (pedido.StartsWith("ENTRAR_COM "))
		{
			string[] array = pedido.Substring(11).Trim().Split(' ');
			if (array.Length == 2)
			{
				AbrirJanelaDeLogin(array[0], array[1]);
			}
		}
		else if (pedido == "FECHAR_LOGIN")
		{
			if (janelaDeLogin != null && !janelaDeLogin.IsDisposed)
			{
				try
				{
					janelaDeLogin.Close();
				}
				catch
				{
				}
			}
		}
		else if (pedido.StartsWith("JOGAR "))
		{
			string text2 = JanelaHtml.DeBase64(pedido.Substring(6).Trim());
			if (text2 == null)
			{
				return;
			}
			Programa.EntrouConta(CampoDoJson(text2, "usuario"));
			if (jogo != null && !jogo.IsDisposed)
			{
				jogo.NovaAba(text2);
				jogo.Mostrar();
				Hide();
				Pausar(sim: true);
				return;
			}
			Programa.UsuarioAtual = CampoDoJson(text2, "usuario");
			JanelaDoJogo janelaDoJogo = (jogo = new JanelaDoJogo(text2));
			janelaDoJogo.FormClosed += (object param0, FormClosedEventArgs param1) =>
			{
				Close();
			};
			janelaDoJogo.NovaConta += () =>
			{
				Show();
				Activate();
				Pausar(sim: false);
				Chamar("window.hlAdicionarConta && window.hlAdicionarConta();");
			};
			janelaDoJogo.Show();
			Hide();
			Pausar(sim: true);
		}
		else if ((pedido == "VOLTAR_AO_JOGO" || pedido == "FECHAR") && jogo != null && !jogo.IsDisposed)
		{
			Hide();
			Pausar(sim: true);
			jogo.Mostrar();
		}
		else
		{
			base.Atender(pedido);
		}
	}

	private void Pausar(bool sim)
	{
		Chamar("window.hlPausar && window.hlPausar(" + (sim ? "true" : "false") + ");");
	}

	private void AbrirJanelaDeLogin(string provedor, string numero)
	{
		if ((provedor != "google" && provedor != "facebook") || !Regex.IsMatch(numero, "^[0-9a-z]{8,40}$"))
		{
			return;
		}
		if (janelaDeLogin != null && !janelaDeLogin.IsDisposed)
		{
			try
			{
				janelaDeLogin.Close();
			}
			catch
			{
			}
		}
		JanelaDeLogin j = new JanelaDeLogin(provedor, numero);
		janelaDeLogin = j;
		j.Recebeu += (string json) =>
		{
			Chamar("window.hlCredencial && window.hlCredencial(" + JanelaHtml.Json(json) + ");");
		};
		j.FormClosed += (object param0, FormClosedEventArgs param1) =>
		{
			if (!j.Entregou)
			{
				Chamar("window.hlLoginCancelado && window.hlLoginCancelado(" + JanelaHtml.Json(numero) + ");");
			}
			if (janelaDeLogin == j)
			{
				janelaDeLogin = null;
			}
		};
		j.Show(this);
	}

	private void AtualizarLauncher(string json)
	{
		if (baixando != null)
		{
			return;
		}
		string text = CampoDoJson(json, "url");
		string text2 = CampoDoJson(json, "md5");
		string versao = CampoDoJson(json, "versao");
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2) || text2.Length != 32)
		{
			Chamar("window.hlFalhaDoLauncher && window.hlFalhaDoLauncher('A atualização publicada está incompleta.');");
			return;
		}
		if (text.StartsWith("/"))
		{
			text = Programa.Servidor + text;
		}
		BaixarAtualizacao(text, text2, versao, 1);
	}

	private void BaixarAtualizacao(string url, string md5, string versao, int tentativa)
	{
		string destino = Path.Combine(Path.GetTempPath(), "HeroLegendOnline-" + Programa.Arquitetura + "-" + (versao ?? "novo").Replace("..", "") + ".exe");
		try
		{
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
			baixando = new WebClient();
			baixando.DownloadProgressChanged += (object s, DownloadProgressChangedEventArgs e) =>
			{
				Chamar("window.hlProgressoDoLauncher && window.hlProgressoDoLauncher(" + e.BytesReceived + "," + e.TotalBytesToReceive + ");");
			};
			baixando.DownloadFileCompleted += (object s, AsyncCompletedEventArgs e) =>
			{
				baixando = null;
				if (e.Error != null || e.Cancelled)
				{
					Chamar("window.hlFalhaDoLauncher && window.hlFalhaDoLauncher(" + JanelaHtml.Json("Não consegui baixar a atualização do launcher: " + ((e.Error != null) ? e.Error.Message : "cancelada")) + ");");
				}
				else
				{
					string text = null;
					string erro = null;
					long tamanho = -1L;
					for (int i = 0; i < 3; i++)
					{
						if (text != null)
						{
							break;
						}
						try
						{
							using MD5 mD = MD5.Create();
							using FileStream fileStream = File.OpenRead(destino);
							tamanho = fileStream.Length;
							text = BitConverter.ToString(mD.ComputeHash(fileStream)).Replace("-", "").ToLowerInvariant();
						}
						catch (Exception ex2)
						{
							erro = ex2.Message;
							Thread.Sleep(500);
						}
					}
					if (!(text != md5.ToLowerInvariant()))
					{
						Chamar("window.hlLauncherBaixado && window.hlLauncherBaixado();");
						try
						{
							string directoryName = Path.GetDirectoryName(Programa.PastaDoApp.TrimEnd('\\'));
							Process.Start(new ProcessStartInfo(destino, "--esperar " + Process.GetCurrentProcess().Id + " --pasta \"" + directoryName + "\"")
							{
								UseShellExecute = false
							});
							Application.Exit();
							return;
						}
						catch (Exception ex3)
						{
							Chamar("window.hlFalhaDoLauncher && window.hlFalhaDoLauncher(" + JanelaHtml.Json("Não consegui abrir a atualização: " + ex3.Message) + ");");
							return;
						}
					}
					try
					{
						File.Delete(destino);
					}
					catch
					{
					}
					AvisarAtualizacaoQueFalhou(versao, md5, text, tamanho, tentativa, erro);
					if (tentativa < 2 && text != null)
					{
						BaixarAtualizacao(url + (url.Contains("?") ? "&" : "?") + "t=" + DateTime.UtcNow.Ticks, md5, versao, tentativa + 1);
					}
					else
					{
						Chamar("window.hlFalhaDoLauncher && window.hlFalhaDoLauncher(" + JanelaHtml.Json((text == null) ? "O Windows não deixou abrir a atualização baixada (o antivírus pode ter segurado o arquivo). Tente de novo ou baixe o launcher em herolegend.com.br/download." : "A atualização chegou diferente do publicado (o md5 não confere). Tente de novo ou baixe o launcher em herolegend.com.br/download.") + ");");
					}
				}
			};
			baixando.DownloadFileAsync(new Uri(url), destino);
		}
		catch (Exception ex)
		{
			baixando = null;
			Chamar("window.hlFalhaDoLauncher && window.hlFalhaDoLauncher(" + JanelaHtml.Json("Não consegui baixar a atualização do launcher: " + ex.Message) + ");");
		}
	}

	private static void AvisarAtualizacaoQueFalhou(string versao, string esperado, string veio, long tamanho, int tentativa, string erro)
	{
		ThreadPool.QueueUserWorkItem((object param0) =>
		{
			try
			{
				string requestUriString = Programa.Servidor + "/api/launcher/atualizacao-falhou?de=" + Uri.EscapeDataString("2.7.5") + "&para=" + Uri.EscapeDataString(versao ?? "") + "&arq=" + Uri.EscapeDataString(Programa.Arquitetura ?? "") + "&esperado=" + Uri.EscapeDataString(esperado ?? "") + "&veio=" + Uri.EscapeDataString(veio ?? "") + "&tamanho=" + tamanho + "&tentativa=" + tentativa + "&erro=" + Uri.EscapeDataString(((erro ?? "").Length > 200) ? erro.Substring(0, 200) : (erro ?? ""));
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(requestUriString);
				httpWebRequest.Timeout = 3000;
				httpWebRequest.ReadWriteTimeout = 3000;
				using (httpWebRequest.GetResponse())
				{
				}
			}
			catch
			{
			}
		});
	}

	private static string CampoDoJson(string json, string nome)
	{
		Match match = Regex.Match(json, "\"" + nome + "\"\\s*:\\s*\"([^\"]*)\"");
		if (!match.Success)
		{
			return null;
		}
		return match.Groups[1].Value;
	}
}
