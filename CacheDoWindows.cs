using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace HeroLauncher;

public static class CacheDoWindows
{
	[DllImport("wininet.dll", CharSet = CharSet.Unicode, EntryPoint = "FindFirstUrlCacheEntryW", SetLastError = true)]
	private static extern IntPtr FindFirstUrlCacheEntry(string filtro, IntPtr info, ref int tamanho);

	[DllImport("wininet.dll", CharSet = CharSet.Unicode, EntryPoint = "FindNextUrlCacheEntryW", SetLastError = true)]
	private static extern bool FindNextUrlCacheEntry(IntPtr busca, IntPtr info, ref int tamanho);

	[DllImport("wininet.dll", SetLastError = true)]
	private static extern bool FindCloseUrlCache(IntPtr busca);

	[DllImport("wininet.dll", CharSet = CharSet.Unicode, EntryPoint = "DeleteUrlCacheEntryW", SetLastError = true)]
	private static extern bool DeleteUrlCacheEntry(string url);

	public static int Apagar(string servidor)
	{
		int num = 0;
		string text;
		try
		{
			text = new Uri(servidor).Host.ToLowerInvariant();
		}
		catch
		{
			return 0;
		}
		List<string> list = new List<string>();
		int tamanho = 0;
		IntPtr intPtr = IntPtr.Zero;
		IntPtr intPtr2 = IntPtr.Zero;
		try
		{
			intPtr2 = FindFirstUrlCacheEntry(null, IntPtr.Zero, ref tamanho);
			if (intPtr2 == IntPtr.Zero && Marshal.GetLastWin32Error() == 122)
			{
				intPtr = Marshal.AllocHGlobal(tamanho);
				intPtr2 = FindFirstUrlCacheEntry(null, intPtr, ref tamanho);
			}
			while (intPtr2 != IntPtr.Zero)
			{
				string text2 = Marshal.PtrToStringUni(Marshal.ReadIntPtr(intPtr, (IntPtr.Size == 8) ? 8 : 4));
				if (text2 != null)
				{
					string text3 = text2.ToLowerInvariant();
					if (text3.StartsWith("http://" + text) || text3.StartsWith("https://" + text))
					{
						list.Add(text2);
					}
				}
				int tamanho2 = tamanho;
				if (!FindNextUrlCacheEntry(intPtr2, intPtr, ref tamanho2))
				{
					if (Marshal.GetLastWin32Error() != 122)
					{
						break;
					}
					Marshal.FreeHGlobal(intPtr);
					intPtr = Marshal.AllocHGlobal(tamanho2);
					tamanho = tamanho2;
					if (!FindNextUrlCacheEntry(intPtr2, intPtr, ref tamanho2))
					{
						break;
					}
				}
			}
		}
		catch
		{
		}
		finally
		{
			if (intPtr2 != IntPtr.Zero)
			{
				FindCloseUrlCache(intPtr2);
			}
			if (intPtr != IntPtr.Zero)
			{
				Marshal.FreeHGlobal(intPtr);
			}
		}
		foreach (string item in list)
		{
			if (DeleteUrlCacheEntry(item))
			{
				num++;
			}
		}
		return num;
	}
}
