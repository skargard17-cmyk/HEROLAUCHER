using System;
using System.IO;
using CefSharp;
using CefSharp.WinForms;

namespace HeroLauncher;

public static class Som
{
	public static bool Mudo;

	public static int Volume = 100;

	private static bool? mudoAplicado;

	public static bool Padrao
	{
		get
		{
			if (!Mudo)
			{
				return Volume == 100;
			}
			return false;
		}
	}

	private static string Caminho()
	{
		return Path.Combine(Programa.PastaDeDados, "som.txt");
	}

	public static void Carregar()
	{
		try
		{
			string[] array = File.ReadAllText(Caminho()).Trim().Split(';');
			Mudo = array[0] == "1";
			if (array.Length > 1 && int.TryParse(array[1], out var result))
			{
				Volume = Math.Max(0, Math.Min(100, result));
			}
		}
		catch
		{
		}
	}

	public static void Salvar()
	{
		try
		{
			File.WriteAllText(Caminho(), (Mudo ? "1" : "0") + ";" + Volume);
		}
		catch
		{
		}
	}

	public static int Aplicar(ChromiumWebBrowser navegador)
	{
		if (mudoAplicado != Mudo)
		{
			try
			{
				IBrowser browser = navegador.GetBrowser();
				if (browser != null)
				{
					browser.GetHost().SetAudioMuted(Mudo);
					mudoAplicado = Mudo;
				}
			}
			catch
			{
			}
		}
		try
		{
			return MixerDoWindows.Ajustar(Mudo, (float)Volume / 100f);
		}
		catch
		{
			return 0;
		}
	}
}
