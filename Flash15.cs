using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace HeroLauncher;

public static class Flash15
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct ACTCTX
	{
		public int cbSize;

		public uint dwFlags;

		public string lpSource;

		public ushort wProcessorArchitecture;

		public ushort wLangId;

		public string lpAssemblyDirectory;

		public string lpResourceName;

		public string lpApplicationName;

		public IntPtr hModule;
	}

	public static readonly string OCX = (Environment.Is64BitProcess ? "Flash64_15_0_0_239.ocx" : "Flash32_15_0_0_239.ocx");

	private static IntPtr contexto = IntPtr.Zero;

	private static bool tentou;

	public static string Falha = "";

	public static string Pasta => Path.Combine(Programa.PastaDoApp, "flash");

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr CreateActCtx(ref ACTCTX a);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool ActivateActCtx(IntPtr h, out IntPtr cookie);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool DeactivateActCtx(int flags, IntPtr cookie);

	public static bool Disponivel()
	{
		if (tentou)
		{
			return contexto != IntPtr.Zero;
		}
		tentou = true;
		string text = Path.Combine(Pasta, "flash.manifest");
		if (!File.Exists(text) || !File.Exists(Path.Combine(Pasta, OCX)))
		{
			Falha = "a pasta flash não está no launcher";
			return false;
		}
		ACTCTX a = new ACTCTX
		{
			cbSize = Marshal.SizeOf(typeof(ACTCTX)),
			lpSource = text
		};
		IntPtr intPtr = CreateActCtx(ref a);
		if (intPtr == new IntPtr(-1))
		{
			Falha = "o manifesto do Flash não abriu (erro " + Marshal.GetLastWin32Error() + ")";
			return false;
		}
		contexto = intPtr;
		return true;
	}

	public static void PermitirOArmazenamento(string servidor)
	{
		try
		{
			string host = new Uri(servidor).Host;
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Macromedia", "Flash Player", "macromedia.com", "support", "flashplayer", "sys", "#" + host);
			string path = Path.Combine(text, "settings.sol");
			if (!File.Exists(path))
			{
				byte[] bytes = Encoding.ASCII.GetBytes(host + "/settings");
				List<byte> list = new List<byte>();
				list.AddRange(Encoding.ASCII.GetBytes("TCSO"));
				list.AddRange(new byte[6] { 0, 4, 0, 0, 0, 0 });
				list.Add((byte)(bytes.Length >> 8));
				list.Add((byte)bytes.Length);
				list.AddRange(bytes);
				byte[] collection = new byte[4];
				list.AddRange(collection);
				list.AddRange(new byte[2] { 0, 5 });
				list.AddRange(Encoding.ASCII.GetBytes("allow"));
				list.AddRange(new byte[3] { 1, 0, 0 });
				list.AddRange(new byte[2] { 0, 6 });
				list.AddRange(Encoding.ASCII.GetBytes("always"));
				list.AddRange(new byte[3] { 1, 0, 0 });
				list.AddRange(new byte[2] { 0, 6 });
				list.AddRange(Encoding.ASCII.GetBytes("klimit"));
				list.AddRange(new byte[10] { 0, 192, 0, 0, 0, 0, 0, 0, 0, 0 });
				List<byte> list2 = new List<byte>(new byte[6]
				{
					0,
					191,
					(byte)(list.Count >> 24),
					(byte)(list.Count >> 16),
					(byte)(list.Count >> 8),
					(byte)list.Count
				});
				list2.AddRange(list);
				Directory.CreateDirectory(text);
				File.WriteAllBytes(path, list2.ToArray());
			}
		}
		catch
		{
		}
	}

	public static void Dentro(MethodInvoker f)
	{
		IntPtr cookie = IntPtr.Zero;
		bool flag = contexto != IntPtr.Zero && ActivateActCtx(contexto, out cookie);
		try
		{
			f();
		}
		finally
		{
			if (flag)
			{
				DeactivateActCtx(0, cookie);
			}
		}
	}
}
