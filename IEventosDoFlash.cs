using System.Runtime.InteropServices;

namespace HeroLauncher;

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
[Guid("D27CDB6D-AE6D-11cf-96B8-444553540000")]
public interface IEventosDoFlash
{
	[DispId(-609)]
	void OnReadyStateChange(int estado);

	[DispId(1958)]
	void OnProgress(int porcento);

	[DispId(150)]
	void FSCommand(string comando, string argumentos);

	[DispId(197)]
	void FlashCall(string pedido);
}
