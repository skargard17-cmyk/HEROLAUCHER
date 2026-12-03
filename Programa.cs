using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using CefSharp;
using CefSharp.WinForms;

namespace HeroLauncher;

public static class Programa
{
	public const string VERSAO = "2.7.5";

	private const string NOME_DA_TRAVA = "Global\\HeroLegendOnline.Launcher";

	public const string SITE = "https://herolegend.com.br";

	public const string LIVE = "https://www.youtube.com/watch?v=7OVknCRuepY";

	public const string FACEBOOK = "https://web.facebook.com/profile.php?id=61595496747785";

	public const string DISCORD = "https://discord.gg/YHNuXQzg98";

	public const string SERVIDOR_PADRAO = "https://pc.herolegend.com.br";

	private const string MARCA_DE_LIMPAR = "limpar-cache.txt";

	private const string LIMPEZA_DO_CACHE = "2026-10-29-predios";

	private const string MARCA_DA_LIMPEZA = "cache-limpo.txt";

	public static readonly string Arquitetura = (Environment.Is64BitProcess ? "x64" : "x86");

	private static Mutex unico;

	public static bool Reabrindo;

	public static readonly int MSG_MOSTRAR = RegisterWindowMessage("HeroLegendOnline.Launcher.Mostrar");

	private static RequestContext contextoDoJogo;

	public static string PastaDoApp;

	public static string PastaDeDados;

	public static string Servidor;

	public static string UsuarioAtual;

	private static readonly List<string> contas = new List<string>();

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int RegisterWindowMessage(string nome);

	[DllImport("user32.dll")]
	private static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

	public static bool PegarAVez()
	{
		bool createdNew = false;
		try
		{
			unico = new Mutex(initiallyOwned: true, "Global\\HeroLegendOnline.Launcher", out createdNew);
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
		catch
		{
			return true;
		}
		if (createdNew)
		{
			return true;
		}
		if (Reabrindo)
		{
			try
			{
				if (unico.WaitOne(30000))
				{
					return true;
				}
			}
			catch (AbandonedMutexException)
			{
				return true;
			}
		}
		return false;
	}

	[DllImport("user32.dll")]
	private static extern bool AllowSetForegroundWindow(int pid);

	public static void ChamarOAberto()
	{
		try
		{
			AllowSetForegroundWindow(-1);
		}
		catch
		{
		}
		try
		{
			PostMessage((IntPtr)65535, MSG_MOSTRAR, IntPtr.Zero, IntPtr.Zero);
		}
		catch
		{
		}
	}

	public static RequestContext ContextoDoJogo()
	{
		if (contextoDoJogo == null)
		{
			RequestContextSettings requestContextSettings = new RequestContextSettings();
			requestContextSettings.CachePath = Path.Combine(PastaDeDados, "cache", "jogo");
			requestContextSettings.PersistSessionCookies = true;
			requestContextSettings.PersistUserPreferences = true;
			contextoDoJogo = new RequestContext(requestContextSettings, new LiberadorDePlugin());
		}
		return contextoDoJogo;
	}

	public static float EscalaDaTela()
	{
		try
		{
			using Graphics graphics = Graphics.FromHwnd(IntPtr.Zero);
			return Math.Max(1f, graphics.DpiX / 96f);
		}
		catch
		{
			return 1f;
		}
	}

	public static Size TamanhoNaTela(int largura, int altura)
	{
		float num = EscalaDaTela();
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		double num2 = (float)largura * num;
		double num3 = (float)altura * num;
		double num4 = Math.Min(1.0, Math.Min((double)workingArea.Width * 0.95 / num2, (double)workingArea.Height * 0.95 / num3));
		return new Size((int)Math.Round(num2 * num4), (int)Math.Round(num3 * num4));
	}

	public static void EntrouConta(string conta)
	{
		if (string.IsNullOrEmpty(conta))
		{
			return;
		}
		lock (contas)
		{
			if (!contas.Contains(conta))
			{
				contas.Add(conta);
			}
		}
	}

	public static string ContasAbertas()
	{
		lock (contas)
		{
			return string.Join(",", contas);
		}
	}

	public static void LimparCacheEReabrir()
	{
		try
		{
			File.WriteAllText(Path.Combine(PastaDeDados, "limpar-cache.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
		}
		catch
		{
		}
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Application.ExecutablePath, "--esperar " + Process.GetCurrentProcess().Id);
			processStartInfo.WorkingDirectory = PastaDoApp;
			processStartInfo.UseShellExecute = false;
			Process.Start(processStartInfo);
		}
		catch
		{
		}
		Application.Exit();
	}

	private static void LimparCacheSeFoiPedido(string args)
	{
		string path = Path.Combine(PastaDeDados, "limpar-cache.txt");
		int num = args.IndexOf("--esperar ");
		if (num >= 0 && int.TryParse(args.Substring(num + 10).Trim().Split(' ')[0], out var result))
		{
			try
			{
				Process.GetProcessById(result).WaitForExit(15000);
			}
			catch
			{
			}
		}
		if (!File.Exists(path))
		{
			return;
		}
		string path2 = Path.Combine(PastaDeDados, "cache");
		for (int i = 0; i < 20; i++)
		{
			try
			{
				if (Directory.Exists(path2))
				{
					Directory.Delete(path2, recursive: true);
				}
			}
			catch
			{
				Thread.Sleep(500);
				continue;
			}
			break;
		}
		CacheDoWindows.Apagar(Servidor ?? "https://pc.herolegend.com.br");
		try
		{
			File.Delete(path);
		}
		catch
		{
		}
	}

	private static void LimparOCacheHttpUmaVez()
	{
		string path = Path.Combine(PastaDeDados, "cache-limpo.txt");
		try
		{
			if (File.Exists(path) && File.ReadAllText(path).Trim() == "2026-10-29-predios")
			{
				return;
			}
		}
		catch
		{
		}
		string path2 = Path.Combine(PastaDeDados, "cache");
		string[] array = new string[2]
		{
			Path.Combine(path2, "jogo", "Cache"),
			Path.Combine(path2, "Cache")
		};
		foreach (string path3 in array)
		{
			for (int j = 0; j < 10; j++)
			{
				try
				{
					if (Directory.Exists(path3))
					{
						Directory.Delete(path3, recursive: true);
					}
				}
				catch
				{
					Thread.Sleep(300);
					continue;
				}
				break;
			}
		}
		try
		{
			File.WriteAllText(path, "2026-10-29-predios");
		}
		catch
		{
		}
	}

	[STAThread]
	public static int Main(string[] args)
	{
		PastaDoApp = AppDomain.CurrentDomain.BaseDirectory;
		PastaDeDados = PastaDoApp;
		Reabrindo = Array.IndexOf(args, "--esperar") >= 0;
		if (!PegarAVez())
		{
			ChamarOAberto();
			return 0;
		}
		try
		{
			LimparCacheSeFoiPedido(string.Join(" ", args));
		}
		catch
		{
		}
		try
		{
			LimparOCacheHttpUmaVez();
		}
		catch
		{
		}
		try
		{
			return Iniciar();
		}
		catch (Exception ex)
		{
			try
			{
				File.WriteAllText(Path.Combine(PastaDeDados, "falha.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex);
			}
			catch
			{
			}
			MessageBox.Show("O launcher não conseguiu abrir.\n\nDetalhe: " + ex.Message, "Hero Legend Online", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return 1;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Iniciar()
	{
		try
		{
			Cef.EnableHighDPISupport();
		}
		catch
		{
		}
		Servidor = LerServidor() ?? "https://pc.herolegend.com.br";
		try
		{
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls12;
		}
		catch
		{
		}
		PonteLocal.Ligar(Servidor);
		Som.Carregar();
		string text = ProgramasProibidos.Detectar();
		if (text != null)
		{
			ProgramasProibidos.Avisar(text, "na-abertura");
			MessageBox.Show(ProgramasProibidos.Mensagem(text, comOJogo: false), "Hero Legend Online", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return 2;
		}
		CefSettings cefSettings = new CefSettings();
		cefSettings.CachePath = Path.Combine(PastaDeDados, "cache");
		cefSettings.RootCachePath = cefSettings.CachePath;
		cefSettings.LogFile = Path.Combine(PastaDeDados, "cef.log");
		cefSettings.LogSeverity = LogSeverity.Warning;
		cefSettings.BrowserSubprocessPath = Path.Combine(PastaDoApp, "CefSharp.BrowserSubprocess.exe");
		cefSettings.Locale = "pt-BR";
		cefSettings.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win32) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/75.0.3770.100 Safari/537.36 HeroLauncher/2.7.5";
		if (int.TryParse(Environment.GetEnvironmentVariable("HL_DEPURACAO") ?? "", out var result) && result > 1024 && result < 65536)
		{
			cefSettings.RemoteDebuggingPort = result;
			string environmentVariable = Environment.GetEnvironmentVariable("HL_ESCALA");
			if (!string.IsNullOrEmpty(environmentVariable))
			{
				cefSettings.CefCommandLineArgs["force-device-scale-factor"] = environmentVariable;
			}
		}
		cefSettings.CefCommandLineArgs["disable-web-security"] = "1";
		cefSettings.CefCommandLineArgs["allow-file-access-from-files"] = "1";
		cefSettings.CefCommandLineArgs["allow-running-insecure-content"] = "1";
		cefSettings.CefCommandLineArgs["autoplay-policy"] = "no-user-gesture-required";
		if (!Cef.Initialize(cefSettings))
		{
			throw new Exception("o navegador do launcher (CEF) não iniciou (o cef.log ao lado do exe diz por quê)");
		}
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Janela principal = new Janela();
		principal.HandleCreated += (object param0, EventArgs param1) =>
		{
			ProgramasProibidos.Vigiar(principal);
		};
		Application.Run(principal);
		Cef.Shutdown();
		return 0;
	}

	private static string LerServidor()
	{
		try
		{
			string path = Path.Combine(PastaDeDados, "servidor.txt");
			if (!File.Exists(path))
			{
				return null;
			}
			string[] array = File.ReadAllLines(path);
			foreach (string text in array)
			{
				string text2 = text.Trim();
				if (text2.Length != 0 && !text2.StartsWith("#") && (text2.StartsWith("http://") || text2.StartsWith("https://")))
				{
					if (text2.IndexOf("jogo.herolegend.com.br", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						return null;
					}
					return text2.TrimEnd('/');
				}
			}
		}
		catch
		{
		}
		return null;
	}
}
