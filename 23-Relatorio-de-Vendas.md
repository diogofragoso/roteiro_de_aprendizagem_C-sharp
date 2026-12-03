# Aula 23 — Relatório de Vendas por Período: UTC, Intervalo Semiaberto e `DateTimePicker` no Designer

**Duração:** 3h30. **Pré-requisito:** [Aula 22](22-Finalizacao-e-Troco.md), com ao menos duas vendas confirmadas no MySQL. **Entrega:** `RelatorioAsync` em `IVendaRepository`, `VendaRepository` (`JOIN usuario`) e `VendaService`, tela `FormRelatorioVendas` construída no **Designer do Visual Studio 2022** com conversão Local → UTC, intervalo semiaberto `[inicioUtc, fimExclusivoUtc)` e totalização de vendas/faturamento (`A23.01`–`A23.05`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Conferir vendas gravadas com `UTC_TIMESTAMP(6)` no phpMyAdmin |
| Explicação | 30 | Instante UTC vs fuso local, intervalo semiaberto `[inicio, proximoDia)` e projeção LINQ |
| Construção | 60 | Implementar `RelatorioAsync` no contrato, repositório (`JOIN`) e serviço |
| Intervalo | 15 | Pausa |
| Prática | 60 | Montar `FormRelatorioVendas` no Designer, conectar em `FormMenuAdmin` e validar fronteiras |
| Entrega | 30 | Conferir massa de fronteiras (`18-fronteiras.sql`), dia vazio e bloqueio de `Caixa` |

---

## 1. Dois Erros Clássicos com Datas em Sistemas Reais (`A23.01`–`A23.03`)

### 1.1 Guardar em UTC no Banco e Converter Só na Tela (`A23.01`)
1. **No MySQL (`DATETIME(6) DEFAULT (UTC_TIMESTAMP(6))`):** toda venda grava o instante universal UTC. Como configuramos `DateTimeKind = MySqlDateTimeKind.Utc` em `ConfiguracaoBanco.cs` (Aula 13), o `leitor.GetDateTime(1)` já chega no C# com `Kind == DateTimeKind.Utc`.
2. **Da tela para o serviço:** convertemos o início do dia local escolhido no `DateTimePicker` usando **`.Value.Date.ToUniversalTime()`**.
3. **Do banco para a grade (`dgvVendas`):** convertemos `venda.CriadoEmUtc` para o relógio do Windows com **`.ToLocalTime()`**.
*(Lembrete: `CultureInfo("pt-BR")` formata moeda e `dd/MM/yyyy`, mas **não** muda o fuso horário do Windows!)*

### 1.2 Intervalo Semiaberto `[inicioUtc, fimExclusivoUtc)` — NUNCA Use `23:59:59`! (`A23.02`)
- **❌ Errado (`<= '2026-06-15 23:59:59'`):** vendas gravadas às `23:59:59.450000` (microssegundos!) ficam de fora do relatório!
- **✅ Certo (`>= @inicio AND < @fim`):**
  ```csharp
  DateTime inicio = dtpDataInicial.Value.Date;     // ex.: 15/06/2026 00:00:00 local
  DateTime fim = dtpDataFinal.Value.Date;          // ex.: 15/06/2026 00:00:00 local
  // Enviamos ao serviço:
  // inicio.ToUniversalTime()          -> 15/06/2026 03:00:00.000000 UTC (em São Paulo UTC-3)
  // fim.AddDays(1).ToUniversalTime()  -> 16/06/2026 03:00:00.000000 UTC (exclusivo!)
  ```
  Inclui até `23:59:59.999999` do dia final e exclui exatamente `00:00:00.000000` do dia seguinte!

---

## 2. Código Completo e Compilável (Camadas de Dados e Serviço)

### Passo 1 — Evoluir `Repositories/IVendaRepository.cs`
```csharp
Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(DateTime inicioUtc, DateTime fimExclusivoUtc);
```

### Passo 2 — Implementar `RelatorioAsync` em `Repositories/VendaRepository.cs`
```csharp
public async Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(DateTime inicioUtc, DateTime fimExclusivoUtc)
{
    await using var conexao = await _banco.OpenConnectionAsync();
    await using var cmd = conexao.CreateCommand();
    cmd.CommandText = """
        SELECT v.id, v.criado_em, u.username, v.forma_pagamento, v.total
        FROM venda v JOIN usuario u ON u.id = v.usuario_id
        WHERE v.criado_em >= @inicio AND v.criado_em < @fim
        ORDER BY v.criado_em, v.id
        """;
    cmd.Parameters.AddWithValue("inicio", inicioUtc);
    cmd.Parameters.AddWithValue("fim", fimExclusivoUtc);

    var resultado = new List<ResumoVendaDto>();
    await using var leitor = await cmd.ExecuteReaderAsync();
    while (await leitor.ReadAsync())
        resultado.Add(new ResumoVendaDto(leitor.GetInt32(0), leitor.GetDateTime(1), leitor.GetString(2),
            leitor.GetString(3), leitor.GetDecimal(4)));
    return resultado;
}
```

### Passo 3 — Implementar `RelatorioAsync` em `Services/VendaService.cs`
```csharp
public Task<IReadOnlyList<ResumoVendaDto>> RelatorioAsync(SessaoUsuario sessao, DateTime inicioUtc, DateTime fimExclusivoUtc)
{
    AutorizacaoService.ExigirAdministrador(sessao); // Caixa NÃO acessa relatório financeiro!
    if (inicioUtc.Kind != DateTimeKind.Utc || fimExclusivoUtc.Kind != DateTimeKind.Utc || fimExclusivoUtc <= inicioUtc)
        throw new ArgumentException("Informe um intervalo UTC válido.");
    return _vendas.RelatorioAsync(inicioUtc, fimExclusivoUtc);
}
```

---

## 3. Montando `Views/FormRelatorioVendas` no Designer do VS 2022 (`Shift+F7`)

### Passo 1 — Criar o Formulário Herdando de `FormBase`
1. Clique direito em **`Views`** → **Adicionar → Formulário (Windows Forms)...** → nomeie **`FormRelatorioVendas.cs`**.
2. Em `FormRelatorioVendas.cs` (`F7`), troque `: Form` por **`: FormBase`** e compile (`Ctrl+Shift+B`).
3. No Designer (`Shift+F7`), configure no formulário (`F4`):
   - `Text` = `MarketFlow | Relatório de vendas`
   - `ClientSize` = `790; 484` | `MinimumSize` = `806; 523`

### Passo 2 — Arrastar Todos os 8 Controles

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblInicio` | `Location = 24; 18`; `Size = 150; 26`; `AutoSize = False`; `Text = Data inicial`; `TabIndex = 0` | *(nenhum)* |
| `DateTimePicker` | `dtpDataInicial` | `Location = 24; 44`; `Size = 149; 28`; `Format = Short`; `TabIndex = 1` | *(nenhum)* |
| `Label` | `lblFim` | `Location = 190; 18`; `Size = 150; 26`; `AutoSize = False`; `Text = Data final`; `TabIndex = 2` | *(nenhum)* |
| `DateTimePicker` | `dtpDataFinal` | `Location = 190; 44`; `Size = 149; 28`; `Format = Short`; `TabIndex = 3` | *(nenhum)* |
| `Button` | `btnConsultar` | `Location = 355; 40`; `Size = 145; 34`; `Text = Consultar`; `TabIndex = 4` (configure `FormRelatorioVendas.AcceptButton = btnConsultar`!) | `Click` → `btnConsultar_Click` |
| `DataGridView` | `dgvVendas` | `Location = 24; 88`; `Size = 742; 340`; `ReadOnly = True`; `AllowUserToAddRows = False`; `AllowUserToDeleteRows = False`; `MultiSelect = False`; `RowHeadersVisible = False`; `SelectionMode = FullRowSelect`; `AutoSizeColumnsMode = Fill`; `Anchor = Top, Bottom, Left, Right`; `TabIndex = 5` | *(nenhum)* |
| `Label` | `lblQuantidadeVendas` | `Location = 24; 443`; `Size = 165; 26`; `AutoSize = False`; `Text = Vendas: 0`; `Anchor = Bottom, Left`; `TabIndex = 6` | *(nenhum)* |
| `Label` | `lblFaturamentoTotal` | `Location = 205; 443`; `Size = 480; 26`; `AutoSize = False`; `Text = Faturamento: R$ 0,00`; `Anchor = Bottom, Left`; `TabIndex = 7` | *(nenhum)* |

### Passo 3 — Configurar as 5 Colunas de `dgvVendas` (`▶` → Editar Colunas...)

| `(Name)` | Tipo da Coluna | `HeaderText` | `DataPropertyName` | `DefaultCellStyle.Format` |
| --- | --- | --- | --- | --- |
| `colId` | `DataGridViewTextBoxColumn` | `Venda` | `Id` | *(padrão)* |
| `colCriadoEmLocal` | `DataGridViewTextBoxColumn` | `Data e hora` | `CriadoEmLocal` | **`dd/MM/yyyy HH:mm:ss`** |
| `colUsername` | `DataGridViewTextBoxColumn` | `Operador` | `Username` | *(padrão)* |
| `colFormaPagamento` | `DataGridViewTextBoxColumn` | `Pagamento` | `FormaPagamento` | *(padrão)* |
| `colTotal` | `DataGridViewTextBoxColumn` | `Total` | `Total` | **`C2`** |

### Arquivo Final: `Views/FormRelatorioVendas.cs`
```csharp
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

public partial class FormRelatorioVendas : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly VendaService _vendas = null!;

    public FormRelatorioVendas()
    {
        InitializeComponent();
        dgvVendas.AutoGenerateColumns = false;
    }

    public FormRelatorioVendas(SessaoUsuario sessao, VendaService vendas) : this()
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        _sessao = sessao;
        _vendas = vendas;
        dtpDataInicial.Value = DateTime.Today;
        dtpDataFinal.Value = DateTime.Today;
    }

    private async void btnConsultar_Click(object? sender, EventArgs e) =>
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            DateTime inicio = dtpDataInicial.Value.Date;
            DateTime fim = dtpDataFinal.Value.Date;
            if (fim < inicio)
                throw new ArgumentException("A data final deve ser igual ou posterior à data inicial.");

            var vendas = await _vendas.RelatorioAsync(_sessao, inicio.ToUniversalTime(), fim.AddDays(1).ToUniversalTime());
            dgvVendas.DataSource = vendas.Select(venda => new
            {
                venda.Id,
                CriadoEmLocal = venda.CriadoEmUtc.ToLocalTime(),
                venda.Username,
                FormaPagamento = venda.FormaPagamento == "PixSimulado" ? "PIX simulado" : venda.FormaPagamento,
                venda.Total
            }).ToList();
            lblQuantidadeVendas.Text = $"Vendas: {vendas.Count}";
            lblFaturamentoTotal.Text = $"Faturamento: {vendas.Sum(venda => venda.Total):C}";
        });
}
```

### Passo 4 — Ligar `btnRelatorio` em `FormMenuAdmin.cs` e `Program.cs`
1. No Designer de `FormMenuAdmin.cs`, altere `btnRelatorio.Enabled = True`.
2. Em `FormMenuAdmin.cs`, adicione `private readonly VendaService _vendas = null!;`. Altere o construtor com dependências para `FormMenuAdmin(SessaoUsuario sessao, ProdutoService produtos, VendaService vendas) : this()` e inclua `_vendas = vendas;` junto de `_produtos = produtos;`. Preserve o construtor vazio. Substitua `btnRelatorio_Click` pelo bloco:
   ```csharp
   private void btnRelatorio_Click(object? sender, EventArgs e)
   {
       using var janela = new FormRelatorioVendas(_sessao, _vendas);
       janela.ShowDialog(this);
   }
   ```
3. Em `Program.cs`, chame `new FormMenuAdmin(sessao, produtoService, vendaService)` no ramo de administrador. O ramo de caixa continua usando `new FormCaixa(sessao, vendaService)`.

---

## 4. Laboratório de Fronteiras UTC no phpMyAdmin (`A23.02` e `A23.04`)

Execute o bloco completo de [database/laboratorio/18-fronteiras.sql](database/laboratorio/18-fronteiras.sql) em um único envio no phpMyAdmin para comprovar o intervalo semiaberto no dia `15/06/2026` em São Paulo (`UTC-03:00`):

```sql
USE marketflow_db;

CREATE TEMPORARY TABLE laboratorio_venda (
    id INT PRIMARY KEY,
    criado_em DATETIME(6) NOT NULL,
    total DECIMAL(12,2) NOT NULL
);

INSERT INTO laboratorio_venda VALUES
    (1, '2026-06-15 02:59:59.999999', 7.00),  -- 14/06 23:59:59.999999 local (FORA)
    (2, '2026-06-15 03:00:00.000000', 60.30), -- 15/06 00:00:00.000000 local (DENTRO)
    (3, '2026-06-16 02:59:59.999999', 8.50),  -- 15/06 23:59:59.999999 local (DENTRO)
    (4, '2026-06-16 03:00:00.000000', 40.00); -- 16/06 00:00:00.000000 local (FORA)

SELECT id, criado_em, total FROM laboratorio_venda
WHERE criado_em >= '2026-06-15 03:00:00' AND criado_em < '2026-06-16 03:00:00'
ORDER BY criado_em;
-- Esperado: ids 2 e 3, total 68,80.
DROP TEMPORARY TABLE laboratorio_venda;
```

Teste também na tela: dia de hoje com vendas reais, dia futuro vazio (`Vendas: 0`, `Faturamento: R$ 0,00`), data final anterior à inicial (recusado!) e chamada de `RelatorioAsync` com sessão de `Caixa` (`UnauthorizedAccessException`).

Registre todas as evidências da [Aula 23 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-23) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 22 — Finalização e troco](22-Finalizacao-e-Troco.md) · [Próxima: Aula 24 — Cadastro de usuários](24-Cadastro-de-Usuarios.md) · [Índice](README.md)
