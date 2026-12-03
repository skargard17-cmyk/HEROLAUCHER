using System.IO;

namespace HeroLauncher;

public static class Grafico
{
	public const string Motor = "15";

	public static string Qualidade = "medium";

	public static int Velocidade = 30;

	private static string Caminho()
	{
		return Path.Combine(Programa.PastaDeDados, "grafico.txt");
	}

	public static void Carregar()
	{
		try
		{
			if (File.Exists(Caminho()))
			{
				string[] array = File.ReadAllText(Caminho()).Trim().Split(';');
				if (array.Length > 1 && (array[1] == "medium" || array[1] == "high" || array[1] == "low"))
				{
					Qualidade = array[1];
				}
				if (array.Length > 2 && int.TryParse(array[2], out var result) && (result == 30 || result == 45 || result == 60))
				{
					Velocidade = result;
				}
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
			File.WriteAllText(Caminho(), "15;" + Qualidade + ";" + Velocidade);
		}
		catch
		{
		}
	}

	public static string NoEndereco()
	{
		if (Velocidade != 45 && Velocidade != 60)
		{
			return "";
		}
		return "&fps=" + Velocidade;
	}
}
