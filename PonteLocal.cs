using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace HeroLauncher;

public static class PonteLocal
{
	private class Ponte
	{
		private readonly TcpClient flash;

		private readonly TcpClient servidor;

		private readonly Stream doFlash;

		private readonly Stream ws;

		private readonly object travaDoWs = new object();

		private readonly RandomNumberGenerator sorte = RandomNumberGenerator.Create();

		private MemoryStream pendente = new MemoryStream();

		private MemoryStream mensagem = new MemoryStream();

		private int fechada;

		public Ponte(TcpClient f, TcpClient s, Stream df, Stream w)
		{
			flash = f;
			servidor = s;
			doFlash = df;
			ws = w;
		}

		public void Rodar()
		{
			Thread thread = new Thread(Ida);
			thread.IsBackground = true;
			thread.Start();
			Volta();
		}

		private void Ida()
		{
			byte[] array = new byte[16384];
			try
			{
				while (true)
				{
					int num = doFlash.Read(array, 0, array.Length);
					if (num > 0)
					{
						ParaOServidor(array, num);
						continue;
					}
					break;
				}
			}
			catch
			{
			}
			Fechar(peloFlash: true);
		}

		private void Volta()
		{
			byte[] array = new byte[16384];
			try
			{
				int num;
				do
				{
					num = ws.Read(array, 0, array.Length);
				}
				while (num > 0 && DoServidor(array, num));
			}
			catch
			{
			}
			Fechar(peloFlash: false);
		}

		public void ParaOServidor(byte[] dados, int n)
		{
			Mandar(2, dados, n);
		}

		private void Mandar(int op, byte[] dados, int n)
		{
			int num;
			if (n < 126)
			{
				num = 2;
			}
			else
			{
				num = ((n < 65536) ? 4 : 10);
			}
			byte[] array = new byte[num + 4 + n];
			array[0] = (byte)(0x80 | op);
			if (n < 126)
			{
				array[1] = (byte)(0x80 | n);
			}
			else if (n < 65536)
			{
				array[1] = 254;
				array[2] = (byte)(n >> 8);
				array[3] = (byte)n;
			}
			else
			{
				array[1] = byte.MaxValue;
				for (int i = 0; i < 8; i++)
				{
					array[2 + i] = (byte)((i >= 4) ? ((uint)(n >> 8 * (7 - i))) : 0u);
				}
			}
			byte[] array2 = new byte[4];
			lock (sorte)
			{
				sorte.GetBytes(array2);
			}
			Array.Copy(array2, 0, array, num, 4);
			for (int j = 0; j < n; j++)
			{
				array[num + 4 + j] = (byte)(dados[j] ^ array2[j & 3]);
			}
			lock (travaDoWs)
			{
				ws.Write(array, 0, array.Length);
				ws.Flush();
			}
		}

		public bool DoServidor(byte[] dados, int n)
		{
			pendente.Write(dados, 0, n);
			byte[] array = pendente.ToArray();
			int num = 0;
			while (array.Length - num >= 2)
			{
				bool flag = (array[num] & 0x80) != 0;
				int num2 = array[num] & 0xF;
				bool flag2 = (array[num + 1] & 0x80) != 0;
				long num3 = array[num + 1] & 0x7F;
				int num4 = num + 2;
				if (num3 == 126)
				{
					if (array.Length - num4 < 2)
					{
						break;
					}
					num3 = (array[num4] << 8) | array[num4 + 1];
					num4 += 2;
				}
				else if (num3 == 127)
				{
					if (array.Length - num4 < 8)
					{
						break;
					}
					num3 = 0L;
					for (int i = 0; i < 8; i++)
					{
						num3 = (num3 << 8) | array[num4 + i];
					}
					num4 += 8;
					if (num3 > 16777216)
					{
						return false;
					}
				}
				byte[] array2 = null;
				if (flag2)
				{
					if (array.Length - num4 < 4)
					{
						break;
					}
					array2 = new byte[4];
					Array.Copy(array, num4, array2, 0, 4);
					num4 += 4;
				}
				if (array.Length - num4 < num3)
				{
					break;
				}
				byte[] array3 = new byte[num3];
				Array.Copy(array, num4, array3, 0, (int)num3);
				if (array2 != null)
				{
					for (int j = 0; j < array3.Length; j++)
					{
						array3[j] ^= array2[j & 3];
					}
				}
				num = num4 + (int)num3;
				switch (num2)
				{
				case 8:
					return false;
				case 9:
					Mandar(10, array3, array3.Length);
					continue;
				case 10:
					continue;
				}
				mensagem.Write(array3, 0, array3.Length);
				if (flag)
				{
					byte[] array4 = mensagem.ToArray();
					mensagem = new MemoryStream();
					if (array4.Length > 0)
					{
						doFlash.Write(array4, 0, array4.Length);
						doFlash.Flush();
					}
				}
			}
			MemoryStream memoryStream = new MemoryStream();
			memoryStream.Write(array, num, array.Length - num);
			pendente = memoryStream;
			return true;
		}

		private void Fechar(bool peloFlash)
		{
			if (Interlocked.Exchange(ref fechada, 1) == 1)
			{
				return;
			}
			if (peloFlash)
			{
				try
				{
					lock (travaDoWs)
					{
						byte[] array = new byte[8] { 136, 130, 0, 0, 0, 0, 3, 232 };
						ws.Write(array, 0, array.Length);
						ws.Flush();
					}
				}
				catch
				{
				}
			}
			try
			{
				flash.Close();
			}
			catch
			{
			}
			try
			{
				ws.Close();
			}
			catch
			{
			}
			try
			{
				servidor.Close();
			}
			catch
			{
			}
		}
	}

	public const int PORTA = 15000;

	private const string GUID_WS = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

	private static string host;

	private static int porta;

	private static bool comTls;

	private static string cabecalhoHost;

	private static readonly object travaDoLog = new object();

	public static bool Escutando;

	public static void Ligar(string servidor)
	{
		try
		{
			Uri uri = new Uri(servidor);
			host = uri.Host;
			comTls = uri.Scheme == "https";
			porta = uri.Port;
			cabecalhoHost = (uri.IsDefaultPort ? uri.Host : (uri.Host + ":" + uri.Port));
		}
		catch (Exception ex)
		{
			Log("o endereço do servidor não serve para a ponte (" + servidor + "): " + ex.Message);
			return;
		}
		Thread thread = new Thread(Escutar);
		thread.IsBackground = true;
		thread.Name = "PonteLocal";
		thread.Start();
	}

	private static void Escutar()
	{
		int num = 0;
		while (true)
		{
			TcpListener tcpListener = null;
			try
			{
				tcpListener = new TcpListener(IPAddress.Loopback, 15000);
				tcpListener.Start();
				Escutando = true;
				if (num > 0)
				{
					Log("a porta " + 15000 + " abriu depois de " + num + " tentativa(s)");
				}
				num = 0;
				while (true)
				{
					TcpClient parameter = tcpListener.AcceptTcpClient();
					Thread thread = new Thread(Atender);
					thread.IsBackground = true;
					thread.Start(parameter);
				}
			}
			catch (Exception ex)
			{
				Escutando = false;
				num++;
				if (num == 1 || num % 20 == 0)
				{
					Log("não consegui escutar na porta " + 15000 + " (" + ex.Message + "); tento de novo em 3 s");
				}
				try
				{
					tcpListener?.Stop();
				}
				catch
				{
				}
				Thread.Sleep(3000);
			}
		}
	}

	private static void Atender(object o)
	{
		TcpClient tcpClient = (TcpClient)o;
		TcpClient tcpClient2 = null;
		try
		{
			tcpClient.NoDelay = true;
			NetworkStream stream = tcpClient.GetStream();
			byte[] array = new byte[8192];
			int num = stream.Read(array, 0, array.Length);
			if (num <= 0)
			{
				tcpClient.Close();
				return;
			}
			if (array[0] == 60)
			{
				string s = "<?xml version=\"1.0\"?><cross-domain-policy><allow-access-from domain=\"*\" to-ports=\"" + 15000 + "\"/></cross-domain-policy>\0";
				byte[] bytes = Encoding.ASCII.GetBytes(s);
				stream.Write(bytes, 0, bytes.Length);
				stream.Flush();
				Thread.Sleep(200);
				tcpClient.Close();
				return;
			}
			tcpClient2 = new TcpClient();
			tcpClient2.NoDelay = true;
			tcpClient2.Connect(host, porta);
			Stream stream2 = tcpClient2.GetStream();
			if (comTls)
			{
				SslStream sslStream = new SslStream(stream2, leaveInnerStreamOpen: false);
				sslStream.AuthenticateAsClient(host, null, SslProtocols.Tls12, checkCertificateRevocation: false);
				stream2 = sslStream;
			}
			byte[] array2 = AbrirOWebSocket(stream2);
			Ponte ponte = new Ponte(tcpClient, tcpClient2, stream, stream2);
			ponte.ParaOServidor(array, num);
			if (array2 != null && array2.Length > 0)
			{
				ponte.DoServidor(array2, array2.Length);
			}
			ponte.Rodar();
		}
		catch (Exception ex)
		{
			Log("a conexão do Flash não passou pela ponte: " + ex.Message);
			try
			{
				tcpClient.Close();
			}
			catch
			{
			}
			try
			{
				tcpClient2?.Close();
			}
			catch
			{
			}
		}
	}

	private static byte[] AbrirOWebSocket(Stream ws)
	{
		byte[] array = new byte[16];
		using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
		{
			randomNumberGenerator.GetBytes(array);
		}
		string text = Convert.ToBase64String(array);
		string s = "GET /ws-jogo?pc=flash&v=2.7.5 HTTP/1.1\r\nHost: " + cabecalhoHost + "\r\nUser-Agent: Mozilla/5.0 (Windows NT 10.0; Win32) HeroLauncher/2.7.5\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: " + text + "\r\nSec-WebSocket-Version: 13\r\n\r\n";
		byte[] bytes = Encoding.ASCII.GetBytes(s);
		ws.Write(bytes, 0, bytes.Length);
		ws.Flush();
		MemoryStream memoryStream = new MemoryStream();
		byte[] array2 = new byte[4096];
		int num = -1;
		while (num < 0)
		{
			int num2 = ws.Read(array2, 0, array2.Length);
			if (num2 <= 0)
			{
				throw new IOException("o servidor fechou no aperto de mão");
			}
			memoryStream.Write(array2, 0, num2);
			if (memoryStream.Length > 65536)
			{
				throw new IOException("resposta grande demais no aperto de mão");
			}
			byte[] array3 = memoryStream.ToArray();
			for (int i = 3; i < array3.Length; i++)
			{
				if (array3[i - 3] == 13 && array3[i - 2] == 10 && array3[i - 1] == 13 && array3[i] == 10)
				{
					num = i + 1;
					break;
				}
			}
		}
		byte[] array4 = memoryStream.ToArray();
		string text2 = Encoding.ASCII.GetString(array4, 0, num);
		if (!text2.StartsWith("HTTP/1.1 101"))
		{
			throw new IOException("o servidor não abriu o WebSocket: " + text2.Split('\r')[0]);
		}
		string value;
		using (SHA1 sHA = SHA1.Create())
		{
			value = Convert.ToBase64String(sHA.ComputeHash(Encoding.ASCII.GetBytes(text + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
		}
		if (text2.IndexOf(value, StringComparison.Ordinal) < 0)
		{
			throw new IOException("o Sec-WebSocket-Accept não confere");
		}
		byte[] array5 = new byte[array4.Length - num];
		Array.Copy(array4, num, array5, 0, array5.Length);
		return array5;
	}

	public static void Log(string texto)
	{
		try
		{
			lock (travaDoLog)
			{
				string text = Path.Combine(Programa.PastaDeDados ?? Path.GetTempPath(), "ponte.log");
				try
				{
					if (File.Exists(text) && new FileInfo(text).Length > 524288)
					{
						File.Delete(text);
					}
				}
				catch
				{
				}
				File.AppendAllText(text, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + texto + "\r\n");
			}
		}
		catch
		{
		}
	}
}
