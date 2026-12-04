namespace MarketFlowApp.Models;

/// <summary>Indica uma recusa por regra de negócio que o operador pode revisar no carrinho.</summary>
public sealed class RegraVendaException : InvalidOperationException
{
    public RegraVendaException(string mensagem) : base(mensagem)
    {
    }
}
