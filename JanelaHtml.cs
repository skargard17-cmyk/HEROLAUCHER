using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using CefSharp;
using CefSharp.WinForms;

namespace HeroLauncher;

public abstract class JanelaHtml : Form
{
	private const int WM_NCLBUTTONDOWN = 161;

	private const int HTCAPTION = 2;

	protected readonly ChromiumWebBrowser tela;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.Style |= 131072;
			createParams.ClassStyle |= 131072;
			return createParams;
		}
	}

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr h, int msg, int w, int l);

	protected JanelaHtml(string arquivoDaUi, Size tamanho)
	{
		Text = "Hero Legend Online";
		FormBorderStyle = FormBorderStyle.None;
		StartPosition = FormStartPosition.CenterScreen;
		ClientSize = tamanho;
		BackColor = Color.FromArgb(11, 8, 6);
		try
		{
			Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		string absoluteUri = new Uri(Path.Combine(Programa.PastaDoApp, "ui", arquivoDaUi)).AbsoluteUri;
		tela = new ChromiumWebBrowser(absoluteUri, Programa.ContextoDoJogo());
		tela.Dock = DockStyle.Fill;
		tela.MenuHandler = new SemMenu();
		tela.ConsoleMessage += (object s, ConsoleMessageEventArgs e) =>
		{
			string text = e.Message ?? "";
			if (!text.StartsWith("[HL] "))
			{
				return;
			}
			string pedido = text.Substring(5);
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					Atender(pedido);
				}));
			}
			catch
			{
			}
		};
		tela.FrameLoadEnd += (object s, FrameLoadEndEventArgs e) =>
		{
			if (e.Frame.IsMain)
			{
				e.Frame.ExecuteJavaScriptAsync(ScriptDeInicio());
			}
		};
		Controls.Add(tela);
	}

	protected override void WndProc(ref Message m)
	{
		if (Programa.MSG_MOSTRAR != 0 && m.Msg == Programa.MSG_MOSTRAR)
		{
			try
			{
				AoSerChamado();
				return;
			}
			catch
			{
				return;
			}
		}
		base.WndProc(ref m);
	}

	protected virtual void AoSerChamado()
	{
		if (WindowState == FormWindowState.Minimized)
		{
			WindowState = FormWindowState.Normal;
		}
		Show();
		Activate();
	}

	protected abstract string ScriptDeInicio();

	protected virtual bool Ocupada()
	{
		return false;
	}

	protected virtual void Atender(string pedido)
	{
		switch (pedido)
		{
		case "ARRASTAR":
			if (WindowState != FormWindowState.Maximized && !Ocupada())
			{
				ReleaseCapture();
				SendMessage(Handle, 161, 2, 0);
			}
			return;
		case "MINIMIZAR":
			WindowState = FormWindowState.Minimized;
			return;
		case "FECHAR":
			Close();
			return;
		}
		if (!pedido.StartsWith("ABRIR "))
		{
			return;
		}
		string text = pedido.Substring(6).Trim();
		if (!text.StartsWith("https://herolegend.com.br/"))
		{
			switch (text)
			{
			default:
				return;
			case "https://herolegend.com.br":
			case "https://www.youtube.com/watch?v=7OVknCRuepY":
			case "https://web.facebook.com/profile.php?id=61595496747785":
			case "https://discord.gg/YHNuXQzg98":
				break;
			}
		}
		try
		{
			Process.Start(text);
		}
		catch
		{
		}
	}

	protected void Chamar(string js)
	{
		try
		{
			tela.GetMainFrame().ExecuteJavaScriptAsync(js);
		}
		catch
		{
		}
	}

	public static string Json(string s)
	{
		if (s == null)
		{
			return "null";
		}
		StringBuilder stringBuilder = new StringBuilder("\"");
		foreach (char c in s)
		{
			switch (c)
			{
			case '"':
			case '\\':
				stringBuilder.Append('\\').Append(c);
				break;
			default:
				stringBuilder.AppendFormat("\\u{0:x4}", (int)c);
				break;
			case ' ':
			case '!':
			case '#':
			case '$':
			case '%':
			case '(':
			case ')':
			case '*':
			case '+':
			case ',':
			case '-':
			case '.':
			case '/':
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case ':':
			case ';':
			case '=':
			case '?':
			case '@':
			case 'A':
			case 'B':
			case 'C':
			case 'D':
			case 'E':
			case 'F':
			case 'G':
			case 'H':
			case 'I':
			case 'J':
			case 'K':
			case 'L':
			case 'M':
			case 'N':
			case 'O':
			case 'P':
			case 'Q':
			case 'R':
			case 'S':
			case 'T':
			case 'U':
			case 'V':
			case 'W':
			case 'X':
			case 'Y':
			case 'Z':
			case '[':
			case ']':
			case '^':
			case '_':
			case '`':
			case 'a':
			case 'b':
			case 'c':
			case 'd':
			case 'e':
			case 'f':
			case 'g':
			case 'h':
			case 'i':
			case 'j':
			case 'k':
			case 'l':
			case 'm':
			case 'n':
			case 'o':
			case 'p':
			case 'q':
			case 'r':
			case 's':
			case 't':
			case 'u':
			case 'v':
			case 'w':
			case 'x':
			case 'y':
			case 'z':
			case '{':
			case '|':
			case '}':
			case '~':
				stringBuilder.Append(c);
				break;
			}
		}
		return stringBuilder.Append('"').ToString();
	}

	public static string DeBase64(string b64)
	{
		try
		{
			return Encoding.UTF8.GetString(Convert.FromBase64String(b64));
		}
		catch
		{
			return null;
		}
	}
}
