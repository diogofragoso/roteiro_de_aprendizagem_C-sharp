namespace MarketFlowApp.Models;

/// <summary>Reúne os dados do produto e as regras de cadastro e estoque.</summary>
public sealed class Produto : EntidadeBase
{
    // O limite corresponde à coluna DECIMAL(10,2), com oito dígitos inteiros e dois decimais.
    public const decimal PrecoMaximo = 99_999_999.99m;

    public Produto(int id, string codigo, string nome, decimal preco, int estoque = 0, bool ativo = true)
        : base(id)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(estoque);
        AtualizarCadastro(codigo, nome, preco);
        Estoque = estoque;
        Ativo = ativo;
    }

    // Os setters privados direcionam as mudanças de estado aos métodos do produto.
    public string Codigo { get; private set; } = string.Empty;
    public string Nome { get; private set; } = string.Empty;
    public decimal Preco { get; private set; }
    public int Estoque { get; private set; }
    public bool Ativo { get; private set; }

    public void AtualizarCadastro(string codigo, string nome, decimal preco)
    {
        // Normaliza e valida todos os campos antes de alterar o cadastro, evitando uma edição parcial.
        codigo = codigo.Trim();
        nome = nome.Trim();
        if (codigo.Length is < 1 or > 30)
            throw new ArgumentException("Informe um código de 1 a 30 caracteres.");
        if (nome.Length is < 2 or > 120)
            throw new ArgumentException("Informe um nome de 2 a 120 caracteres.");
        if (preco <= 0 || preco > PrecoMaximo || decimal.Round(preco, 2) != preco)
            throw new ArgumentException("Informe um preço positivo com até duas casas decimais.");
        Codigo = codigo;
        Nome = nome;
        Preco = preco;
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    public void GarantirDisponibilidade(int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);
        if (!Ativo || quantidade > Estoque)
            throw new InvalidOperationException($"Produto {Codigo} inativo ou com estoque insuficiente.");
    }

    public void ReporEstoque(int quantidade)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantidade);
        // Verifica o espaço disponível no tipo int antes de somar ao estoque.
        if (!Ativo || quantidade > int.MaxValue - Estoque)
            throw new InvalidOperationException("O produto está inativo ou a reposição ultrapassa o limite de estoque.");
        Estoque += quantidade;
    }

    public void BaixarEstoque(int quantidade)
    {
        GarantirDisponibilidade(quantidade);
        Estoque -= quantidade;
    }
}
