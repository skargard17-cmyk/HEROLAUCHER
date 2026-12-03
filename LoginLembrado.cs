using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace HeroLauncher;

public static class LoginLembrado
{
	private static string Caminho()
	{
		return Path.Combine(Programa.PastaDeDados, "login.dat");
	}

	public static void Guardar(string base64DoJson)
	{
		try
		{
			byte[] array = Convert.FromBase64String(base64DoJson);
			if (array.Length != 0 && array.Length <= 4096)
			{
				File.WriteAllBytes(Caminho(), ProtectedData.Protect(array, null, DataProtectionScope.CurrentUser));
			}
		}
		catch
		{
		}
	}

	public static string Ler()
	{
		try
		{
			if (!File.Exists(Caminho()))
			{
				return null;
			}
			return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Caminho()), null, DataProtectionScope.CurrentUser));
		}
		catch
		{
			return null;
		}
	}

	public static void Esquecer()
	{
		try
		{
			if (File.Exists(Caminho()))
			{
				File.Delete(Caminho());
			}
		}
		catch
		{
		}
	}
}
