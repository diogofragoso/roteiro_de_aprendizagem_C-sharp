namespace MarketFlowApp.Models;

public abstract class EntidadeBase
{
    protected EntidadeBase(int id)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(id);
        Id = id;
    }

    public int Id { get; }
    public bool EhNovo => Id == 0;
}
