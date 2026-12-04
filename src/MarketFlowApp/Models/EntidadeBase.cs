namespace MarketFlowApp.Models;

/// <summary>Define a identidade compartilhada por produto, usuário e venda.</summary>
public abstract class EntidadeBase
{
    protected EntidadeBase(int id)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(id);
        Id = id;
    }

    public int Id { get; }
    // O identificador zero representa uma entidade ainda sem ID atribuído pelo banco.
    public bool EhNovo => Id == 0;
}
