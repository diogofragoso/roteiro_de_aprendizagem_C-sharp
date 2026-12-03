namespace MarketFlowApp.Models;

public sealed class RegraVendaException : InvalidOperationException
{
    public RegraVendaException(string mensagem) : base(mensagem)
    {
    }
}
