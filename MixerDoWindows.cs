using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HeroLauncher;

public static class MixerDoWindows
{
	[ComImport]
	[Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
	private class MMDeviceEnumeratorCom
	{
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
	private interface IMMDeviceEnumerator
	{
		[PreserveSig]
		int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);

		[PreserveSig]
		int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
	private interface IMMDeviceCollection
	{
		[PreserveSig]
		int GetCount(out int count);

		[PreserveSig]
		int Item(int index, out IMMDevice device);
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
	private interface IMMDevice
	{
		[PreserveSig]
		int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
	}

	[ComImport]
	[Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IAudioSessionManager2
	{
		[PreserveSig]
		int GetAudioSessionControl(IntPtr guid, int flags, out IntPtr control);

		[PreserveSig]
		int GetSimpleAudioVolume(IntPtr guid, int flags, out IntPtr volume);

		[PreserveSig]
		int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
	private interface IAudioSessionEnumerator
	{
		[PreserveSig]
		int GetCount(out int count);

		[PreserveSig]
		int GetSession(int index, out IAudioSessionControl2 session);
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d")]
	private interface IAudioSessionControl2
	{
		[PreserveSig]
		int GetState(out int state);

		[PreserveSig]
		int GetDisplayName(out IntPtr name);

		[PreserveSig]
		int SetDisplayName(IntPtr name, IntPtr ctx);

		[PreserveSig]
		int GetIconPath(out IntPtr path);

		[PreserveSig]
		int SetIconPath(IntPtr path, IntPtr ctx);

		[PreserveSig]
		int GetGroupingParam(out Guid g);

		[PreserveSig]
		int SetGroupingParam(IntPtr g, IntPtr ctx);

		[PreserveSig]
		int RegisterAudioSessionNotification(IntPtr n);

		[PreserveSig]
		int UnregisterAudioSessionNotification(IntPtr n);

		[PreserveSig]
		int GetSessionIdentifier(out IntPtr id);

		[PreserveSig]
		int GetSessionInstanceIdentifier(out IntPtr id);

		[PreserveSig]
		int GetProcessId(out uint pid);
	}

	[ComImport]
	[Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface ISimpleAudioVolume
	{
		[PreserveSig]
		int SetMasterVolume(float level, ref Guid ctx);

		[PreserveSig]
		int GetMasterVolume(out float level);

		[PreserveSig]
		int SetMute(bool mute, ref Guid ctx);

		[PreserveSig]
		int GetMute(out bool mute);
	}

	private static void Soltar(object com)
	{
		try
		{
			if (com != null && Marshal.IsComObject(com))
			{
				Marshal.ReleaseComObject(com);
			}
		}
		catch
		{
		}
	}

	private static HashSet<uint> NossosProcessos()
	{
		HashSet<uint> hashSet = new HashSet<uint>();
		hashSet.Add((uint)Process.GetCurrentProcess().Id);
		string value = Programa.PastaDoApp.TrimEnd('\\').ToLowerInvariant();
		Process[] processesByName = Process.GetProcessesByName("CefSharp.BrowserSubprocess");
		foreach (Process process in processesByName)
		{
			try
			{
				if (process.MainModule.FileName.ToLowerInvariant().StartsWith(value))
				{
					hashSet.Add((uint)process.Id);
				}
			}
			catch
			{
			}
		}
		return hashSet;
	}

	public static int Ajustar(bool mudo, float nivel)
	{
		int num = 0;
		HashSet<uint> nossos = NossosProcessos();
		IMMDeviceEnumerator iMMDeviceEnumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
		IMMDeviceCollection devices = null;
		try
		{
			if (iMMDeviceEnumerator.EnumAudioEndpoints(0, 1, out devices) != 0 || devices == null)
			{
				return 0;
			}
			devices.GetCount(out var count);
			for (int i = 0; i < count; i++)
			{
				if (devices.Item(i, out var device) == 0 && device != null)
				{
					try
					{
						num += AjustarNaSaida(device, nossos, mudo, nivel);
					}
					finally
					{
						Soltar(device);
					}
				}
			}
			return num;
		}
		finally
		{
			Soltar(devices);
			Soltar(iMMDeviceEnumerator);
		}
	}

	private static int AjustarNaSaida(IMMDevice disp, HashSet<uint> nossos, bool mudo, float nivel)
	{
		int num = 0;
		Guid iid = typeof(IAudioSessionManager2).GUID;
		if (disp.Activate(ref iid, 23, IntPtr.Zero, out var iface) != 0)
		{
			return 0;
		}
		IAudioSessionEnumerator sessions = null;
		try
		{
			if (((IAudioSessionManager2)iface).GetSessionEnumerator(out sessions) != 0)
			{
				return 0;
			}
			sessions.GetCount(out var count);
			Guid ctx = Guid.Empty;
			for (int i = 0; i < count; i++)
			{
				if (sessions.GetSession(i, out var session) != 0 || session == null)
				{
					continue;
				}
				try
				{
					if (session.GetProcessId(out var pid) == 0 && nossos.Contains(pid) && session is ISimpleAudioVolume simpleAudioVolume)
					{
						simpleAudioVolume.SetMasterVolume(nivel, ref ctx);
						simpleAudioVolume.SetMute(mudo, ref ctx);
						num++;
					}
				}
				finally
				{
					Soltar(session);
				}
			}
			return num;
		}
		finally
		{
			Soltar(sessions);
			Soltar(iface);
		}
	}
}
