using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace HeroLauncher;

public class JanelaDoJogo : JanelaHtml
{
	private class ContaNoFlash
	{
		public string Id;

		public string Servidor;

		public string Usuario;

		public string Token;

		public FlashDoJogo Flash;

		public readonly List<DateTime> Recomecos = new List<DateTime>();

		public bool? TravaXp;

		public bool? TravaXpPendente;

		public bool TravaXpTrabalhando;

		public readonly object TravaXpEstado = new object();

		public bool BotLigado;

		public bool? BotPendente;

		public bool BotTrabalhando;

		public bool BotLendo;

		public DateTime BotLidoEm;

		public readonly object BotEstado = new object();

		public RitmoDoServidor Ritmo;

		public DateTime RitmoLidoEm;

		public bool RitmoLendo;
	}

	private class RitmoDoServidor
	{
		public bool Ligada;

		public int Base = 30;

		public int Disputa = 45;

		public string[] Cenas;

		public int[][] Campanhas = new int[0][];
	}

	private readonly string dados;

	private readonly System.Windows.Forms.Timer relogioDoSom = new System.Windows.Forms.Timer();

	private int tentativasDoSom;

	private readonly bool modoFlash15;

	private readonly Panel areaDoFlash;

	private readonly Dictionary<string, ContaNoFlash> contasNoFlash = new Dictionary<string, ContaNoFlash>();

	private string abaDoFlash;

	private int megafone;

	private double escalaDaTela = 1.0;

	private static readonly Random sorte = new Random();

	private int barra = 70;

	private int alturaDoRecorte = 70;

	private bool telaCheia;

	private bool sobreOJogo;

	private Region regiao;

	private bool ocupando;

	private Rectangle antesDeOcupar;

	public event Action NovaConta;

	private static int RitmoPelaLista(string cena, double campanha, RitmoDoServidor j)
	{
		if (j == null)
		{
			return -1;
		}
		if (!j.Ligada)
		{
			if (j.Base <= 0)
			{
				return 30;
			}
			return j.Base;
		}
		if (j.Cenas == null)
		{
			return 60;
		}
		if (Array.IndexOf(j.Cenas, cena ?? "") >= 0)
		{
			return j.Disputa;
		}
		if (cena == "CAMPAIGN_MAP_SCENE")
		{
			int[][] campanhas = j.Campanhas;
			foreach (int[] array in campanhas)
			{
				if (array.Length == 2 && campanha >= (double)array[0] && campanha <= (double)array[1])
				{
					return j.Disputa;
				}
			}
		}
		return 0;
	}

	private static RitmoDoServidor LerRitmo(string corpo)
	{
		Dictionary<string, object> dictionary = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(corpo);
		RitmoDoServidor ritmoDoServidor = new RitmoDoServidor();
		ritmoDoServidor.Ligada = dictionary.TryGetValue("ligada", out var value) && value is bool && (bool)value;
		if (dictionary.TryGetValue("base", out value) && value != null)
		{
			ritmoDoServidor.Base = Convert.ToInt32(value, CultureInfo.InvariantCulture);
		}
		if (dictionary.TryGetValue("disputa", out value) && value is Dictionary<string, object>)
		{
			Dictionary<string, object> dictionary2 = (Dictionary<string, object>)value;
			if (dictionary2.TryGetValue("ritmo", out value) && value != null)
			{
				ritmoDoServidor.Disputa = Convert.ToInt32(value, CultureInfo.InvariantCulture);
			}
			List<string> list = new List<string>();
			if (dictionary2.TryGetValue("cenas", out value) && value is IEnumerable)
			{
				foreach (object item in (IEnumerable)value)
				{
					if (item != null)
					{
						list.Add(item.ToString());
					}
				}
			}
			ritmoDoServidor.Cenas = list.ToArray();
			List<int[]> list2 = new List<int[]>();
			if (dictionary2.TryGetValue("campanhas", out value) && value is IEnumerable)
			{
				foreach (object item2 in (IEnumerable)value)
				{
					List<int> list3 = new List<int>();
					if (item2 is IEnumerable)
					{
						foreach (object item3 in (IEnumerable)item2)
						{
							list3.Add(Convert.ToInt32(item3, CultureInfo.InvariantCulture));
						}
					}
					if (list3.Count == 2)
					{
						list2.Add(list3.ToArray());
					}
				}
			}
			ritmoDoServidor.Campanhas = list2.ToArray();
		}
		return ritmoDoServidor;
	}

	private void ConsultarRitmo(ContaNoFlash c)
	{
		if (c.RitmoLendo)
		{
			return;
		}
		c.RitmoLendo = true;
		string url = c.Servidor + "/api/velocidade?u=" + Uri.EscapeDataString(c.Usuario ?? "");
		ThreadPool.QueueUserWorkItem((object param0) =>
		{
			try
			{
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
				httpWebRequest.Timeout = 5000;
				httpWebRequest.ReadWriteTimeout = 5000;
				using (WebResponse webResponse = httpWebRequest.GetResponse())
				{
					using StreamReader streamReader = new StreamReader(webResponse.GetResponseStream(), Encoding.UTF8);
					c.Ritmo = LerRitmo(streamReader.ReadToEnd());
				}
				c.RitmoLidoEm = DateTime.UtcNow;
			}
			catch
			{
				if (c.Ritmo == null)
				{
					RitmoDoServidor ritmo = new RitmoDoServidor();
					c.Ritmo = ritmo;
				}
				c.RitmoLidoEm = DateTime.UtcNow.AddSeconds(-100.0);
			}
			c.RitmoLendo = false;
		});
	}

	private string RespostaDoRitmo(ContaNoFlash c, string pedido)
	{
		MatchCollection matchCollection = Regex.Matches(pedido ?? "", "<(string|number)>([^<]*)</\\1>|<(null|undefined)/>");
		string cena = ((matchCollection.Count > 0 && matchCollection[0].Groups[1].Value == "string") ? WebUtility.HtmlDecode(matchCollection[0].Groups[2].Value) : "");
		double result = 0.0;
		if (matchCollection.Count > 1 && matchCollection[1].Groups[1].Value == "number")
		{
			double.TryParse(matchCollection[1].Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out result);
		}
		if (c.Ritmo == null || (DateTime.UtcNow - c.RitmoLidoEm).TotalSeconds > 120.0)
		{
			ConsultarRitmo(c);
		}
		return "<number>" + RitmoPelaLista(cena, result, c.Ritmo) + "</number>";
	}

	public JanelaDoJogo(string dados)
		: base("jogo.html", TamanhoInicial())
	{
		this.dados = dados;
		MinimumSize = Programa.TamanhoNaTela(960, 640);
		Grafico.Carregar();
		modoFlash15 = true;
		if (modoFlash15)
		{
			areaDoFlash = new Panel();
			areaDoFlash.BackColor = Color.Black;
			areaDoFlash.Visible = false;
			areaDoFlash.Resize += (object param0, EventArgs param1) =>
			{
				PosicionarOsFlashes();
			};
			Controls.Add(areaDoFlash);
			tela.Dock = DockStyle.None;
			tela.BringToFront();
			barra = (int)Math.Round(70f * Programa.EscalaDaTela());
			alturaDoRecorte = barra;
			Load += (object param0, EventArgs param1) =>
			{
				AjustarTela();
			};
		}
		relogioDoSom.Interval = 3000;
		relogioDoSom.Tick += (object param0, EventArgs param1) =>
		{
			tentativasDoSom++;
			if (Som.Aplicar(tela) > 0 || tentativasDoSom >= 100)
			{
				relogioDoSom.Stop();
			}
		};
		if (!Som.Padrao)
		{
			relogioDoSom.Start();
		}
		FormClosed += (object param0, FormClosedEventArgs param1) =>
		{
			relogioDoSom.Stop();
		};
	}

	private static Size TamanhoInicial()
	{
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		int val = Math.Min(1440, (int)((double)workingArea.Width * 0.92));
		int val2 = Math.Min(900, (int)((double)workingArea.Height * 0.92));
		return new Size(Math.Max(960, val), Math.Max(640, val2));
	}

	protected override string ScriptDeInicio()
	{
		return "window.hlJogo && window.hlJogo(" + dados + ", {\"mudo\":" + (Som.Mudo ? "true" : "false") + ",\"volume\":" + Som.Volume + "}, {\"flash15\":true,\"qualidade\":" + JanelaHtml.Json(Grafico.Qualidade) + ",\"velocidade\":" + Grafico.Velocidade + "});";
	}

	private void AbrirNoFlash(string id, string servidor, string usuario, string token)
	{
		if (!contasNoFlash.TryGetValue(id, out var value))
		{
			value = new ContaNoFlash();
			value.Id = id;
			contasNoFlash[id] = value;
		}
		value.Servidor = (servidor ?? "").TrimEnd('/');
		value.Usuario = usuario;
		value.Token = token;
		value.Ritmo = null;
		ConsultarRitmo(value);
		if (value.Flash != null)
		{
			try
			{
				areaDoFlash.Controls.Remove(value.Flash);
				value.Flash.Dispose();
			}
			catch
			{
			}
			value.Flash = null;
		}
		if (abaDoFlash == null)
		{
			abaDoFlash = id;
		}
		if (!Flash15.Disponivel())
		{
			Chamar("window.hlFalhaDaConta && window.hlFalhaDaConta(" + JanelaHtml.Json(id) + ", " + JanelaHtml.Json("O Flash do jogo não abriu (" + Flash15.Falha + "). Baixe o launcher de novo em herolegend.com.br/downloads.") + ");");
			return;
		}
		Flash15.PermitirOArmazenamento(value.Servidor);
		FlashDoJogo f = new FlashDoJogo();
		f.Visible = id == abaDoFlash;
		ContaNoFlash dona = value;
		f.Pedido = (string nome, string pedido) => AoPedirDoFlash(dona, nome, pedido);
		Flash15.Dentro(() =>
		{
			areaDoFlash.Controls.Add(f);
			f.CreateControl();
		});
		value.Flash = f;
		PosicionarOsFlashes();
		string text = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds + "-" + sorte.Next(1000000);
		string flashvars = "config=" + Uri.EscapeDataString(value.Servidor + "/client/config.xml?v=" + text) + "&user=" + Uri.EscapeDataString(value.Usuario) + "&username=" + Uri.EscapeDataString(value.Usuario) + "&site=turclas_0114&key=" + Uri.EscapeDataString(value.Token) + "&ran=" + text + "&playfb=0";
		try
		{
			f.Abrir(value.Servidor + "/client/Loading.swf?v=" + text + "&u=" + Uri.EscapeDataString(value.Usuario) + Grafico.NoEndereco(), flashvars, Grafico.Qualidade);
		}
		catch (Exception ex)
		{
			Chamar("window.hlFalhaDaConta && window.hlFalhaDaConta(" + JanelaHtml.Json(id) + ", " + JanelaHtml.Json("O Flash do jogo não abriu (" + ex.Message + "). Feche o launcher e abra de novo; se continuar, baixe o launcher de novo em herolegend.com.br/downloads.") + ");");
		}
		if (!(id == abaDoFlash))
		{
			return;
		}
		try
		{
			f.Focus();
		}
		catch
		{
		}
	}

	private void PosicionarOsFlashes()
	{
		if (areaDoFlash == null)
		{
			return;
		}
		Size clientSize = areaDoFlash.ClientSize;
		int num = Math.Min(clientSize.Width, (int)Math.Round(1490.0 * escalaDaTela));
		int num2 = Math.Min(clientSize.Height, (int)Math.Round(890.0 * escalaDaTela));
		Rectangle bounds = new Rectangle((clientSize.Width - num) / 2, (clientSize.Height - num2) / 2, num, num2);
		foreach (ContaNoFlash value in contasNoFlash.Values)
		{
			if (value.Flash != null)
			{
				value.Flash.Bounds = bounds;
			}
		}
	}

	private void MostrarAba(string id)
	{
		abaDoFlash = id;
		foreach (ContaNoFlash value2 in contasNoFlash.Values)
		{
			if (value2.Flash != null)
			{
				value2.Flash.Visible = value2.Id == id;
			}
		}
		if (contasNoFlash.TryGetValue(id, out var value) && value.Flash != null)
		{
			try
			{
				value.Flash.Focus();
			}
			catch
			{
			}
		}
	}

	private void FecharNoFlash(string id)
	{
		if (!contasNoFlash.TryGetValue(id, out var value))
		{
			return;
		}
		contasNoFlash.Remove(id);
		if (value.Flash == null)
		{
			return;
		}
		try
		{
			areaDoFlash.Controls.Remove(value.Flash);
			value.Flash.Dispose();
		}
		catch
		{
		}
	}

	private void AjustarTela()
	{
		if (modoFlash15)
		{
			Size clientSize = ClientSize;
			if (telaCheia)
			{
				tela.Region = null;
				tela.Bounds = new Rectangle(0, 0, clientSize.Width, clientSize.Height);
			}
			else if (sobreOJogo)
			{
				tela.Bounds = new Rectangle(0, 0, clientSize.Width, clientSize.Height);
				tela.Region = ((regiao != null) ? regiao.Clone() : null);
			}
			else
			{
				tela.Bounds = new Rectangle(0, 0, clientSize.Width, Math.Max(barra, Math.Min(clientSize.Height, alturaDoRecorte)));
				tela.Region = ((regiao != null) ? regiao.Clone() : null);
			}
			areaDoFlash.Bounds = new Rectangle(0, barra, clientSize.Width, Math.Max(0, clientSize.Height - barra));
			areaDoFlash.Visible = true;
			PosicionarOsFlashes();
		}
	}

	protected override void OnClientSizeChanged(EventArgs e)
	{
		base.OnClientSizeChanged(e);
		AjustarTela();
	}

	private void Recortar(string lista)
	{
		Region region = new Region(Rectangle.Empty);
		int val = barra;
		string[] array = (lista ?? "").Split(';');
		foreach (string text in array)
		{
			string[] array2 = text.Split(',');
			if (array2.Length == 4 && int.TryParse(array2[0], out var result) && int.TryParse(array2[1], out var result2) && int.TryParse(array2[2], out var result3) && int.TryParse(array2[3], out var result4) && result3 > 0 && result4 > 0)
			{
				region.Union(new Rectangle(result, result2, result3, result4));
				val = Math.Max(val, result2 + result4);
			}
		}
		if (regiao != null)
		{
			regiao.Dispose();
		}
		regiao = region;
		alturaDoRecorte = val;
		AjustarTela();
	}

	private void GravarATravaDaFila(ContaNoFlash c)
	{
		while (true)
		{
			bool value;
			lock (c.TravaXpEstado)
			{
				if (!c.TravaXpPendente.HasValue)
				{
					c.TravaXpTrabalhando = false;
					break;
				}
				value = c.TravaXpPendente.Value;
				c.TravaXpPendente = null;
			}
			bool? flag = TravaXpDoFlash.Pedir(c.Servidor, c.Token, value);
			bool hasValue;
			lock (c.TravaXpEstado)
			{
				hasValue = c.TravaXpPendente.HasValue;
				if (!hasValue && flag.HasValue)
				{
					c.TravaXp = flag.Value;
				}
			}
			if (flag.HasValue || hasValue)
			{
				continue;
			}
			lock (c.TravaXpEstado)
			{
				c.TravaXp = null;
			}
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					MessageBox.Show(this, "Não foi possível confirmar se a Trava de XP foi salva. Reabra a Configuração para consultar o estado.", "Trava de XP", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				}));
			}
			catch (InvalidOperationException)
			{
			}
		}
	}

	private void GravarOBotDaFila(ContaNoFlash c)
	{
		while (true)
		{
			bool value;
			lock (c.BotEstado)
			{
				if (!c.BotPendente.HasValue)
				{
					c.BotTrabalhando = false;
					break;
				}
				value = c.BotPendente.Value;
				c.BotPendente = null;
			}
			bool? flag = BotDoFlash.Pedir(c.Servidor, c.Token, value, 4000);
			if (!flag.HasValue)
			{
				flag = BotDoFlash.Pedir(c.Servidor, c.Token, null, 4000);
			}
			lock (c.BotEstado)
			{
				if (!c.BotPendente.HasValue && flag.HasValue)
				{
					c.BotLigado = flag.Value;
				}
				c.BotLidoEm = DateTime.UtcNow;
			}
		}
	}

	private string RespostaDoBot(ContaNoFlash c, string nome, string pedido)
	{
		if (nome == "__mudarBotDoLabirinto")
		{
			bool? flag = TravaXpDoFlash.ValorDoPedido(pedido);
			if (!flag.HasValue)
			{
				lock (c.BotEstado)
				{
					return c.BotLigado ? "<true/>" : "<false/>";
				}
			}
			bool flag2;
			lock (c.BotEstado)
			{
				c.BotLigado = flag.Value;
				c.BotPendente = flag.Value;
				flag2 = !c.BotTrabalhando;
				c.BotTrabalhando = true;
			}
			if (flag2)
			{
				ThreadPool.QueueUserWorkItem((object param0) =>
				{
					GravarOBotDaFila(c);
				});
			}
			if (!flag.Value)
			{
				return "<false/>";
			}
			return "<true/>";
		}
		if (nome == "__botDoLabirinto")
		{
			bool botTrabalhando;
			lock (c.BotEstado)
			{
				botTrabalhando = c.BotTrabalhando;
			}
			bool? flag3 = (botTrabalhando ? ((bool?)null) : BotDoFlash.Pedir(c.Servidor, c.Token, null, 2000));
			lock (c.BotEstado)
			{
				if (flag3.HasValue && !c.BotTrabalhando)
				{
					c.BotLigado = flag3.Value;
					c.BotLidoEm = DateTime.UtcNow;
				}
				return c.BotLigado ? "<true/>" : "<false/>";
			}
		}
		bool botLigado;
		bool flag4;
		lock (c.BotEstado)
		{
			botLigado = c.BotLigado;
			flag4 = botLigado && !c.BotLendo && !c.BotTrabalhando && (DateTime.UtcNow - c.BotLidoEm).TotalMilliseconds >= 3000.0;
			if (flag4)
			{
				c.BotLendo = true;
			}
		}
		if (flag4)
		{
			ThreadPool.QueueUserWorkItem((object param0) =>
			{
				bool? flag5 = BotDoFlash.Pedir(c.Servidor, c.Token, null, 4000);
				lock (c.BotEstado)
				{
					c.BotLendo = false;
					c.BotLidoEm = DateTime.UtcNow;
					if (flag5.HasValue && !c.BotTrabalhando)
					{
						c.BotLigado = flag5.Value;
					}
				}
			});
		}
		if (!botLigado)
		{
			return "<false/>";
		}
		return "<true/>";
	}

	private string AoPedirDoFlash(ContaNoFlash c, string nome, string pedido)
	{
		switch (nome)
		{
		case "__ritmoDoAndar":
			return RespostaDoRitmo(c, pedido);
		case "__botDoLabirinto":
		case "__botDoLabirintoGuardado":
		case "__mudarBotDoLabirinto":
			return RespostaDoBot(c, nome, pedido);
		case "__mudarTravaDeXp":
		{
			bool? flag = TravaXpDoFlash.ValorDoPedido(pedido);
			if (!flag.HasValue)
			{
				return "<null/>";
			}
			bool flag2;
			lock (c.TravaXpEstado)
			{
				c.TravaXp = flag.Value;
				c.TravaXpPendente = flag.Value;
				flag2 = !c.TravaXpTrabalhando;
				c.TravaXpTrabalhando = true;
			}
			if (flag2)
			{
				ThreadPool.QueueUserWorkItem((object param0) =>
				{
					GravarATravaDaFila(c);
				});
			}
			if (!flag.Value)
			{
				return "<false/>";
			}
			return "<true/>";
		}
		case "__travaDeXp":
		{
			bool? travaXp;
			lock (c.TravaXpEstado)
			{
				travaXp = c.TravaXp;
			}
			if (travaXp.HasValue)
			{
				if (!travaXp.Value)
				{
					return "<false/>";
				}
				return "<true/>";
			}
			bool? flag3 = TravaXpDoFlash.Pedir(c.Servidor, c.Token, null);
			if (flag3.HasValue)
			{
				lock (c.TravaXpEstado)
				{
					if (!c.TravaXp.HasValue)
					{
						c.TravaXp = flag3.Value;
					}
				}
				if (!flag3.Value)
				{
					return "<false/>";
				}
				return "<true/>";
			}
			BeginInvoke((MethodInvoker)(() =>
			{
				MessageBox.Show(this, "Não foi possível consultar a Trava de XP. Feche e reabra a Configuração para tentar de novo.", "Trava de XP", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}));
			return "<null/>";
		}
		case "showPayPage":
			AbrirARecarga(c);
			return "<number>1</number>";
		case "__abrirOReportar":
			BeginInvoke((MethodInvoker)(() =>
			{
				base.Atender("ABRIR https://herolegend.com.br/conta?reportar=bug");
			}));
			return "<null/>";
		case "__abrirOPasse":
		{
			string servidor = c.Servidor;
			string token = c.Token;
			BeginInvoke((MethodInvoker)(() =>
			{
				Chamar("window.hlAbrirOPasse && window.hlAbrirOPasse(" + JanelaHtml.Json(servidor) + ", " + JanelaHtml.Json(token) + ");");
			}));
			return "<number>1</number>";
		}
		case "__avisoDesceOMegafone":
			return "<number>" + megafone + "</number>";
		case "__espiao":
			return "<number>1</number>";
		default:
			if (nome.IndexOf("__recomecar", StringComparison.Ordinal) >= 0)
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					Recomecar(c);
				}));
				return "<null/>";
			}
			return "<null/>";
		}
	}

	private void Recomecar(ContaNoFlash c)
	{
		DateTime agora = DateTime.UtcNow;
		c.Recomecos.RemoveAll((DateTime t) => (agora - t).TotalMilliseconds >= 120000.0);
		if (c.Recomecos.Count >= 3)
		{
			Chamar("window.hlFalhaDaConta && window.hlFalhaDaConta(" + JanelaHtml.Json(c.Id) + ", " + JanelaHtml.Json("A conexão caiu. Feche o jogo e entre de novo pelo launcher.") + ");");
		}
		else
		{
			c.Recomecos.Add(agora);
			AbrirNoFlash(c.Id, c.Servidor, c.Usuario, c.Token);
		}
	}

	private void AbrirARecarga(ContaNoFlash c)
	{
		string servidor = c.Servidor;
		string token = c.Token;
		ThreadPool.QueueUserWorkItem((object param0) =>
		{
			string url = "https://herolegend.com.br/recarga";
			try
			{
				using WebClient webClient = new WebClient();
				webClient.Headers[HttpRequestHeader.ContentType] = "application/json";
				string text = webClient.UploadString(servidor + "/api/recarga/codigo", "{\"k\":" + JanelaHtml.Json(token) + "}");
				Match match = Regex.Match(text, "\"url\"\\s*:\\s*\"([^\"]+)\"");
				if (text.IndexOf("\"ok\":true", StringComparison.Ordinal) >= 0 && match.Success)
				{
					url = match.Groups[1].Value.Replace("\\/", "/");
				}
			}
			catch
			{
			}
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					base.Atender("ABRIR " + url);
				}));
			}
			catch
			{
			}
		});
	}

	private void ConsultarVelocidade()
	{
		string url = Programa.Servidor + "/api/velocidade?u=" + Uri.EscapeDataString(Programa.UsuarioAtual ?? "");
		ThreadPool.QueueUserWorkItem((object param0) =>
		{
			string ligada = "null";
			try
			{
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
				httpWebRequest.Timeout = 5000;
				httpWebRequest.ReadWriteTimeout = 5000;
				using WebResponse webResponse = httpWebRequest.GetResponse();
				using StreamReader streamReader = new StreamReader(webResponse.GetResponseStream(), Encoding.UTF8);
				string text = streamReader.ReadToEnd();
				ligada = ((text.IndexOf("\"ligada\":true", StringComparison.Ordinal) >= 0) ? "true" : "false");
			}
			catch
			{
			}
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					Chamar("window.hlVelocidade && window.hlVelocidade(" + ligada + ");");
				}));
			}
			catch
			{
			}
		});
	}

	private void AplicarQualidade()
	{
		foreach (ContaNoFlash value in contasNoFlash.Values)
		{
			if (value.Flash == null)
			{
				continue;
			}
			FlashDoJogo f = value.Flash;
			try
			{
				Flash15.Dentro(() =>
				{
					object ocx = f.GetOcx();
					ocx.GetType().InvokeMember("Quality2", BindingFlags.SetProperty, null, ocx, new object[1] { Grafico.Qualidade });
				});
			}
			catch
			{
			}
		}
	}

	protected override bool Ocupada()
	{
		return ocupando;
	}

	private void AlternarMaximizar()
	{
		if (WindowState != FormWindowState.Normal)
		{
			WindowState = FormWindowState.Normal;
		}
		if (ocupando)
		{
			ocupando = false;
			Bounds = antesDeOcupar;
		}
		else
		{
			antesDeOcupar = Bounds;
			ocupando = true;
			Bounds = Screen.FromHandle(Handle).WorkingArea;
		}
		Chamar("window.hlMaximizada && window.hlMaximizada(" + (ocupando ? "true" : "false") + ");");
	}

	private void AplicarSom()
	{
		if (Som.Aplicar(tela) == 0 && !Som.Padrao)
		{
			tentativasDoSom = 0;
			relogioDoSom.Start();
		}
	}

	public void NovaAba(string dadosDaConta)
	{
		Chamar("window.hlNovaAba && window.hlNovaAba(" + dadosDaConta + ");");
	}

	public void Mostrar()
	{
		if (WindowState == FormWindowState.Minimized)
		{
			WindowState = FormWindowState.Normal;
		}
		Show();
		Activate();
	}

	protected override void Atender(string pedido)
	{
		if (pedido == "NOVA_CONTA")
		{
			if (NovaConta != null)
			{
				NovaConta();
			}
		}
		else if (modoFlash15 && pedido.StartsWith("JOGO_ABRIR "))
		{
			string[] array = pedido.Split(' ');
			string text = ((array.Length > 2) ? JanelaHtml.DeBase64(array[2]) : null);
			string[] array2 = ((text != null) ? text.Split('\n') : new string[0]);
			if (array2.Length >= 3)
			{
				AbrirNoFlash(array[1], array2[0], array2[1], array2[2]);
			}
		}
		else if (modoFlash15 && pedido.StartsWith("JOGO_ABA "))
		{
			MostrarAba(pedido.Substring(9).Trim());
		}
		else if (modoFlash15 && pedido.StartsWith("JOGO_FECHAR "))
		{
			FecharNoFlash(pedido.Substring(12).Trim());
		}
		else if (modoFlash15 && pedido.StartsWith("BARRA "))
		{
			string[] array3 = pedido.Split(' ');
			if (array3.Length >= 2 && int.TryParse(array3[1], out var result) && result > 0)
			{
				if (array3.Length >= 3 && double.TryParse(array3[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && result2 > 0.0)
				{
					escalaDaTela = result2;
				}
				barra = result;
				AjustarTela();
			}
		}
		else if (modoFlash15 && pedido.StartsWith("TELA_CHEIA "))
		{
			telaCheia = pedido.EndsWith("1");
			AjustarTela();
		}
		else if (modoFlash15 && pedido.StartsWith("SOBRE "))
		{
			sobreOJogo = pedido.EndsWith("1");
			AjustarTela();
		}
		else if (modoFlash15 && pedido.StartsWith("RECORTE "))
		{
			Recortar(pedido.Substring(8));
		}
		else if (pedido.StartsWith("MEGAFONE "))
		{
			int.TryParse(pedido.Substring(9).Trim(), out megafone);
		}
		else if (pedido.StartsWith("QUALIDADE "))
		{
			string text2 = pedido.Substring(10).Trim();
			switch (text2)
			{
			case "medium":
			case "high":
			case "low":
				Grafico.Qualidade = text2;
				Grafico.Salvar();
				AplicarQualidade();
				break;
			}
		}
		else if (pedido == "VELOCIDADE?")
		{
			ConsultarVelocidade();
		}
		else if (pedido.StartsWith("VELOCIDADE "))
		{
			if (int.TryParse(pedido.Substring(11).Trim(), out var result3) && (result3 == 30 || result3 == 45 || result3 == 60))
			{
				Grafico.Velocidade = result3;
				Grafico.Salvar();
			}
		}
		else if (pedido == "MAXIMIZAR")
		{
			AlternarMaximizar();
		}
		else if (pedido.StartsWith("MUDO "))
		{
			Som.Mudo = pedido.EndsWith("1");
			AplicarSom();
			Som.Salvar();
		}
		else if (pedido == "LIMPAR_CACHE")
		{
			Programa.LimparCacheEReabrir();
		}
		else if (pedido.StartsWith("VOLUME "))
		{
			if (int.TryParse(pedido.Substring(7).Trim(), out var result4))
			{
				Som.Volume = Math.Max(0, Math.Min(100, result4));
				AplicarSom();
				Som.Salvar();
			}
		}
		else
		{
			base.Atender(pedido);
		}
	}
}
