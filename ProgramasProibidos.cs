using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace HeroLauncher;

public static class ProgramasProibidos
{
	private static readonly string[] NOMES = new string[11]
	{
		"cheatengine", "cheat engine", "artmoney", "speedgear", "speed gear", "speederxp", "wpe pro", "wpepro", "tsearch", "kiwicheat",
		"squalr"
	};

	private static readonly string[] MARCAS = new string[10] { "cheat engine", "cheatengine", "artmoney", "speed gear", "speedgear", "speederxp", "wpe pro", "squalr", "dark byte", "eric heijnen" };

	private static readonly string[] MODULOS = new string[5] { "speedhack-", "vehdebug-", "luaclient-", "allochook-", "winhook-" };

	private static readonly string[] NOMES_BONITOS = new string[8] { "Cheat Engine", "ArtMoney", "Speed Gear", "SpeederXP", "WPE Pro", "TSearch", "Squalr", "Kiwi Cheat" };

	private static readonly Dictionary<string, string> conferidos = new Dictionary<string, string>();

	public static string UltimaProva = "";

	private static readonly Dictionary<string, string> provas = new Dictionary<string, string>();

	private static int rodada;

	private static readonly byte[] CHAVE_A = new byte[16]
	{
		76, 126, 33, 147, 213, 10, 111, 184, 18, 228,
		55, 201, 93, 160, 134, 43
	};

	private static int proximaBatida;

	private static System.Threading.Timer relogio;

	private static int fechando;

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr OpenProcess(uint acesso, bool herdar, int pid);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder texto, ref int tamanho);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr h);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool CheckRemoteDebuggerPresent(IntPtr h, ref bool presente);

	public static string MarcaNoTexto(string tudo)
	{
		tudo = (tudo ?? "").ToLowerInvariant();
		string[] mARCAS = MARCAS;
		foreach (string text in mARCAS)
		{
			for (int num = tudo.IndexOf(text, StringComparison.Ordinal); num >= 0; num = tudo.IndexOf(text, num + 1, StringComparison.Ordinal))
			{
				if (num <= 0 || !char.IsLetterOrDigit(tudo[num - 1]))
				{
					string input = tudo.Substring(Math.Max(0, num - 6), num - Math.Max(0, num - 6));
					if (!Regex.IsMatch(input, "anti[\\s\\-_.]*$"))
					{
						return text;
					}
				}
			}
		}
		return null;
	}

	private static string Bonito(string achado)
	{
		string text = achado.ToLowerInvariant().Replace(" ", "");
		string[] nOMES_BONITOS = NOMES_BONITOS;
		foreach (string text2 in nOMES_BONITOS)
		{
			if (text.StartsWith(text2.ToLowerInvariant().Replace(" ", "")))
			{
				return text2;
			}
		}
		return achado;
	}

	private static string CaminhoDo(int pid)
	{
		IntPtr intPtr = OpenProcess(4096u, herdar: false, pid);
		if (intPtr == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			StringBuilder stringBuilder = new StringBuilder(1024);
			int tamanho = stringBuilder.Capacity;
			return QueryFullProcessImageName(intPtr, 0, stringBuilder, ref tamanho) ? stringBuilder.ToString() : null;
		}
		finally
		{
			CloseHandle(intPtr);
		}
	}

	public static string Detectar()
	{
		int id = Process.GetCurrentProcess().Id;
		Process[] processes;
		try
		{
			processes = Process.GetProcesses();
		}
		catch
		{
			return null;
		}
		HashSet<string> hashSet = new HashSet<string>();
		string text = null;
		Process[] array = processes;
		foreach (Process process in array)
		{
			try
			{
				if (process.Id == id || process.Id <= 4)
				{
					continue;
				}
				string text2 = (process.ProcessName ?? "").ToLowerInvariant();
				string[] nOMES = NOMES;
				foreach (string text3 in nOMES)
				{
					if (text2.StartsWith(text3))
					{
						text = Bonito(text3);
						UltimaProva = "nome do processo '" + process.ProcessName + "'";
						break;
					}
				}
				if (text != null)
				{
					break;
				}
				string text4 = "";
				try
				{
					text4 = process.MainWindowTitle ?? "";
				}
				catch
				{
				}
				if (Regex.IsMatch(text4, "^Cheat Engine( \\d+(\\.\\d+)*)?$"))
				{
					text = "Cheat Engine";
					UltimaProva = "título da janela '" + text4 + "' do processo '" + process.ProcessName + "'";
					break;
				}
				string text5 = CaminhoDo(process.Id);
				if (text5 == null)
				{
					continue;
				}
				string text6 = process.Id + "|" + text5;
				hashSet.Add(text6);
				if (!conferidos.TryGetValue(text6, out var value))
				{
					value = "";
					string value2 = "";
					try
					{
						FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(text5);
						string text7 = ((versionInfo.ProductName ?? "") + "|" + (versionInfo.FileDescription ?? "") + "|" + (versionInfo.OriginalFilename ?? "") + "|" + (versionInfo.InternalName ?? "") + "|" + (versionInfo.CompanyName ?? "") + "|" + (versionInfo.LegalCopyright ?? "")).ToLowerInvariant();
						try
						{
							text7 = text7 + "|" + X509Certificate.CreateFromSignedFile(text5).Subject.ToLowerInvariant();
						}
						catch
						{
						}
						string text8 = MarcaNoTexto(text7);
						if (text8 != null)
						{
							value = Bonito(text8);
							value2 = "marca '" + text8 + "' no exe '" + Path.GetFileName(text5) + "' (" + (versionInfo.ProductName ?? "") + " / " + (versionInfo.FileDescription ?? "") + " / " + (versionInfo.CompanyName ?? "") + ")";
						}
					}
					catch
					{
					}
					conferidos[text6] = value;
					provas[text6] = value2;
				}
				if (!(value != ""))
				{
					continue;
				}
				text = value;
				UltimaProva = (provas.TryGetValue(text6, out var value3) ? value3 : "");
				break;
			}
			catch
			{
			}
			finally
			{
				process.Dispose();
			}
		}
		if (text == null && conferidos.Count > hashSet.Count + 200)
		{
			List<string> list = new List<string>();
			foreach (string key in conferidos.Keys)
			{
				if (!hashSet.Contains(key))
				{
					list.Add(key);
				}
			}
			foreach (string item in list)
			{
				conferidos.Remove(item);
				provas.Remove(item);
			}
		}
		return text ?? DentroDosNossosProcessos();
	}

	private static List<Process> NossosProcessos()
	{
		List<Process> list = new List<Process>();
		string value = Programa.PastaDoApp.TrimEnd('\\').ToLowerInvariant();
		list.Add(Process.GetCurrentProcess());
		Process[] processesByName = Process.GetProcessesByName("CefSharp.BrowserSubprocess");
		foreach (Process process in processesByName)
		{
			try
			{
				if (process.MainModule.FileName.ToLowerInvariant().StartsWith(value))
				{
					list.Add(process);
				}
			}
			catch
			{
			}
		}
		return list;
	}

	private static string DentroDosNossosProcessos()
	{
		if (++rodada % 4 != 0)
		{
			return null;
		}
		foreach (Process item in NossosProcessos())
		{
			try
			{
				bool presente = false;
				if (item.Id != Process.GetCurrentProcess().Id && CheckRemoteDebuggerPresent(item.Handle, ref presente) && presente)
				{
					UltimaProva = "depurador preso no processo " + item.Id + " (" + item.ProcessName + ")";
					return "Um depurador";
				}
				foreach (ProcessModule module in item.Modules)
				{
					string text = (module.ModuleName ?? "").ToLowerInvariant();
					string[] mODULOS = MODULOS;
					foreach (string value in mODULOS)
					{
						if (text.StartsWith(value))
						{
							UltimaProva = "módulo '" + module.ModuleName + "' dentro do processo " + item.ProcessName;
							return "Cheat Engine";
						}
					}
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private static void FecharOJogoAgora()
	{
		foreach (Process item in NossosProcessos())
		{
			try
			{
				if (item.Id != Process.GetCurrentProcess().Id)
				{
					item.Kill();
				}
			}
			catch
			{
			}
		}
	}

	private static string Chave()
	{
		byte[] array = new byte[64]
		{
			45, 77, 71, 170, 230, 56, 14, 142, 113, 208,
			82, 175, 105, 196, 177, 30, 41, 78, 25, 171,
			228, 58, 12, 139, 115, 128, 1, 253, 57, 152,
			228, 26, 121, 27, 21, 242, 229, 56, 14, 140,
			113, 221, 7, 250, 108, 144, 191, 28, 46, 29,
			66, 242, 229, 50, 13, 136, 34, 210, 83, 168,
			107, 150, 176, 78
		};
		for (int i = 0; i < array.Length; i++)
		{
			array[i] ^= CHAVE_A[i % CHAVE_A.Length];
		}
		return Encoding.ASCII.GetString(array);
	}

	private static void Bater()
	{
		string text = Programa.ContasAbertas();
		if (text == "")
		{
			return;
		}
		string text2 = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
		string s = text + "|2.7.5|" + text2 + "|1";
		string text3;
		using (HMACSHA256 hMACSHA = new HMACSHA256(Encoding.ASCII.GetBytes(Chave())))
		{
			text3 = BitConverter.ToString(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").ToLowerInvariant();
		}
		string url = Programa.Servidor + "/api/launcher/vivo?contas=" + Uri.EscapeDataString(text) + "&v=" + Uri.EscapeDataString("2.7.5") + "&ts=" + text2 + "&limpo=1&h=" + text3;
		ThreadPool.QueueUserWorkItem((object param0) =>
		{
			try
			{
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
				httpWebRequest.Timeout = 5000;
				httpWebRequest.ConnectionGroupName = "HeroLegend-Presenca";
				httpWebRequest.ReadWriteTimeout = 5000;
				using WebResponse webResponse = httpWebRequest.GetResponse();
				using Stream stream = webResponse.GetResponseStream();
				stream?.CopyTo(Stream.Null);
			}
			catch (Exception ex)
			{
				WebException ex2 = ex as WebException;
				string text4 = ((ex2 == null) ? ex.GetType().Name : ex2.Status.ToString());
				if (ex2 != null && ex2.Response != null)
				{
					using WebResponse webResponse2 = ex2.Response;
					if (webResponse2 is HttpWebResponse httpWebResponse)
					{
						text4 = text4 + " HTTP " + (int)httpWebResponse.StatusCode;
					}
				}
				try
				{
					File.WriteAllText(Path.Combine(Programa.PastaDeDados, "presenca-falha.txt"), DateTime.UtcNow.ToString("o") + " " + text4);
				}
				catch
				{
				}
			}
		});
	}

	public static void Avisar(string programa, string quando)
	{
		try
		{
			string requestUriString = Programa.Servidor + "/api/programa-proibido?programa=" + Uri.EscapeDataString(programa) + "&quando=" + Uri.EscapeDataString(quando) + "&versao=" + Uri.EscapeDataString("2.7.5") + "&u=" + Uri.EscapeDataString(Programa.UsuarioAtual ?? "") + "&contas=" + Uri.EscapeDataString(Programa.ContasAbertas()) + "&prova=" + Uri.EscapeDataString(((UltimaProva ?? "").Length > 300) ? UltimaProva.Substring(0, 300) : (UltimaProva ?? ""));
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
	}

	public static string Mensagem(string programa, bool comOJogo)
	{
		return "Encontramos um programa não permitido aberto no seu computador:\n\n    " + programa + "\n\n" + (comOJogo ? "O jogo foi fechado. " : "") + "Feche esse programa e abra o Hero Legend Online de novo.\n\nProgramas que alteram o jogo não são permitidos (as regras do jogo).";
	}

	public static void Vigiar(Form principal)
	{
		relogio = new System.Threading.Timer((object param0) =>
		{
			if (fechando == 0)
			{
				string p = Detectar();
				if (p == null)
				{
					if (--proximaBatida <= 0)
					{
						proximaBatida = 6;
						Bater();
					}
				}
				else if (Interlocked.Exchange(ref fechando, 1) == 0)
				{
					bool tinhaJogo = Programa.ContasAbertas() != "";
					FecharOJogoAgora();
					try
					{
						principal.BeginInvoke((MethodInvoker)(() =>
						{
							bool flag = false;
							List<Form> list = new List<Form>();
							foreach (Form openForm in Application.OpenForms)
							{
								list.Add(openForm);
								if (openForm is JanelaDoJogo)
								{
									flag = true;
								}
							}
							foreach (Form item in list)
							{
								try
								{
									item.Hide();
								}
								catch
								{
								}
							}
							flag = flag || tinhaJogo;
							string quando = (flag ? "no-jogo" : "no-launcher");
							Thread thread = new Thread(() =>
							{
								Avisar(p, quando);
							});
							thread.IsBackground = true;
							thread.Start();
							using (Form form2 = new Form())
							{
								form2.TopMost = true;
								form2.ShowInTaskbar = false;
								form2.StartPosition = FormStartPosition.CenterScreen;
								form2.FormBorderStyle = FormBorderStyle.None;
								form2.Size = new Size(1, 1);
								form2.Opacity = 0.0;
								form2.Show();
								MessageBox.Show(form2, Mensagem(p, flag), "Hero Legend Online", MessageBoxButtons.OK, MessageBoxIcon.Hand);
							}
							thread.Join(3000);
							Application.Exit();
						}));
					}
					catch
					{
						Environment.Exit(3);
					}
				}
			}
		}, null, 1500, 1500);
	}
}
