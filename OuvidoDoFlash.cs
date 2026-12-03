using System.Runtime.InteropServices;

namespace HeroLauncher;

[ClassInterface(ClassInterfaceType.None)]
public class OuvidoDoFlash : IEventosDoFlash
{
	private readonly FlashDoJogo dono;

	public OuvidoDoFlash(FlashDoJogo dono)
	{
		this.dono = dono;
	}

	public void OnReadyStateChange(int estado)
	{
	}

	public void OnProgress(int porcento)
	{
	}

	public void FSCommand(string comando, string argumentos)
	{
	}

	public void FlashCall(string pedido)
	{
		dono.AoChamar(pedido);
	}
}
