# Aula 15 — Sessão, Autorização por Perfil e Navegação no Designer do VS 2022

**Duração:** 3h30. **Pré-requisito:** [Aula 14](14-Autenticacao-Segura.md). **Entrega:** telas `FormMenuAdmin` e `FormCaixa` (versão inicial) construídas 100% pelo **Designer do Visual Studio 2022** herdando `FormBase`, autorização protegida por `AutorizacaoService` fora da interface gráfica e laço limpo de sessões em `Program.cs` permitindo trocar de usuário sem vazar estado (`A15.01`–`A15.04`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Revisar `SessaoUsuario` (DTO sem hash) e login real da Aula 14 |
| Explicação | 30 | Autenticação vs Autorização, herança de `FormBase` no Designer e laço com `using`/`ShowDialog` |
| Construção | 60 | Montar `FormMenuAdmin` e `FormCaixa` inicial no Designer do Visual Studio 2022 |
| Intervalo | 15 | Pausa |
| Prática | 60 | Implementar `Program.cs`, provar `UnauthorizedAccessException` e alternar perfis |
| Entrega | 30 | Demonstrar matriz de permissões e 3 ciclos completos de troca limpa de sessão |

---

## 1. Autenticação vs Autorização (`A15.01` e `A15.02`)

- **Autenticação ("Quem é você?"):** provar identidade com usuário e senha (`AutenticacaoService.EntrarAsync`, Aula 14).
- **Autorização ("O que você pode fazer?"):** verificar se o `Perfil` da `SessaoUsuario` permite executar aquela operação (`AutorizacaoService`).

| Operação no MarketFlow | Administrador | Caixa |
| --- | :---: | :---: |
| Consultar, cadastrar, editar e inativar produtos | Permitido | Negado |
| Repor estoque e consultar relatório de vendas | Permitido | Negado |
| Cadastrar novos usuários | Permitido | Negado |
| Montar carrinho e finalizar vendas no PDV | Negado | Permitido |
| Trocar de usuário / sair | Permitido | Permitido |

> [!IMPORTANT]
> **Por que não basta esconder botões no menu?**
> Se alguém (ou um teste automatizado) chamar `ProdutoService` ou instanciar `FormMenuAdmin` passando uma `SessaoUsuario` de `Caixa`, a chamada `AutorizacaoService.ExigirAdministrador(sessao)` lança **`UnauthorizedAccessException`** imediatamente! A segurança nunca pode depender apenas de um botão invisível.

---

## 2. Criando `FormMenuAdmin` pelo Designer do Visual Studio 2022 (`A15.03`)

### Passo 1 — Criar o Formulário Herdando de `FormBase`
1. No Gerenciador de Soluções, clique direito na pasta **`Views`** → **Adicionar → Formulário (Windows Forms)...** → nomeie **`FormMenuAdmin.cs`**.
2. Pressione **`F7`** (Exibir Código), troque `: Form` por **`: FormBase`** e pressione **`Ctrl+Shift+B`** para o Visual Studio carregar as propriedades herdadas de `FormBase` (`Segoe UI, 10`, `CenterScreen`, `BackColor`).
3. Pressione **`Shift+F7`** para abrir o Designer visual. Clique na área vazia do formulário, pressione **`F4`** e configure:
   - `Text` = `MarketFlow | Administração`
   - `ClientSize` = `464; 244`
   - `FormBorderStyle` = `FixedDialog`
   - `MaximizeBox` = `False`

### Passo 2 — Arrastar e Configurar Todos os Controles de `FormMenuAdmin`

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblBoasVindas` | `Location = 24; 24`; `Size = 416; 30`; `AutoSize = False`; `Text = Administração`; `Font = Segoe UI, 13, Bold`; `TabIndex = 0` | *(nenhum)* |
| `Button` | `btnProdutos` | `Location = 24; 70`; `Size = 200; 34`; `Text = Produtos e estoque`; `TabIndex = 1`; `Enabled = False` *(habilitamos na Aula 17!)* | `Click` → `btnProdutos_Click` |
| `Button` | `btnUsuarios` | `Location = 240; 70`; `Size = 200; 34`; `Text = Usuários`; `TabIndex = 2`; `Enabled = False` *(habilitamos na Aula 24!)* | `Click` → `btnUsuarios_Click` |
| `Button` | `btnRelatorio` | `Location = 24; 120`; `Size = 200; 34`; `Text = Relatório de vendas`; `TabIndex = 3`; `Enabled = False` *(habilitamos na Aula 23!)* | `Click` → `btnRelatorio_Click` |
| `Button` | `btnSair` | `Location = 24; 185`; `Size = 200; 34`; `Text = Trocar usuário`; `TabIndex = 4` | `Click` → `btnSair_Click` |

### Código Completo de `Views/FormMenuAdmin.cs` (Etapa da Aula 15)

```csharp
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;

namespace MarketFlowApp.Views;

public partial class FormMenuAdmin : FormBase
{
    private readonly SessaoUsuario _sessao = null!;

    public FormMenuAdmin() => InitializeComponent();

    public FormMenuAdmin(SessaoUsuario sessao) : this()
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        _sessao = sessao;
        lblBoasVindas.Text = $"Olá, {sessao.Username}";
    }

    private void btnProdutos_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(this, "A tela de produtos será construída nas Aulas 17–19.", "MarketFlow");
    }

    private void btnUsuarios_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(this, "A tela de usuários será construída na Aula 24.", "MarketFlow");
    }

    private void btnRelatorio_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(this, "O relatório de vendas será construído na Aula 23.", "MarketFlow");
    }

    private void btnSair_Click(object? sender, EventArgs e) => Close();
}
```

---

## 3. Criando `FormCaixa` (Versão Inicial) pelo Designer (`A15.03`)

1. Clique direito na pasta **`Views`** → **Adicionar → Formulário (Windows Forms)...** → nomeie **`FormCaixa.cs`**.
2. Troque `: Form` por **`: FormBase`** no `.cs`, compile (`Ctrl+Shift+B`) e abra o Designer (`Shift+F7`).
3. Configure no formulário (`F4`): `Text = MarketFlow | Caixa`, `ClientSize = 850; 630`, `MinimumSize = 866; 669`.
4. Arraste os controles iniciais abaixo *(na Aula 20 adicionaremos o painel `pnlEdicao` e a grade do carrinho acima deles!)*:

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblStatusOperacao` | `Location = 24; 531`; `Size = 802; 37`; `AutoSize = False`; `Text = Frente de caixa pronta (carrinho entra na Aula 20).`; `Anchor = Bottom, Left, Right`; `TabIndex = 1` | *(nenhum)* |
| `Button` | `btnSair` | `Location = 234; 580`; `Size = 150; 34`; `Text = Trocar usuário`; `Anchor = Bottom, Left`; `TabIndex = 3` | `Click` → `btnSair_Click` |

### Código Completo de `Views/FormCaixa.cs` (Etapa da Aula 15)

```csharp
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;

namespace MarketFlowApp.Views;

public partial class FormCaixa : FormBase
{
    private readonly SessaoUsuario _sessao = null!;

    public FormCaixa() => InitializeComponent();

    public FormCaixa(SessaoUsuario sessao) : this()
    {
        AutorizacaoService.ExigirCaixa(sessao);
        _sessao = sessao;
        Text = $"MarketFlow | Caixa de {sessao.Username}";
    }

    private void btnSair_Click(object? sender, EventArgs e) => Close();
}
```

---

## 4. Ciclo Limpo de Sessões em `Program.cs` (`A15.04`)

Atualize **`Program.cs`** adicionando o laço `while (true)` com `using` para que, ao clicar em **Trocar usuário**, a janela anterior seja completamente descartada da memória e uma nova janela `FormLogin` limpa apareça:

```csharp
using System.Diagnostics;
using System.Globalization;
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MarketFlowApp.Repositories;
using MarketFlowApp.Services;
using MarketFlowApp.Views;

namespace MarketFlowApp;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");
        ApplicationConfiguration.Initialize();

        try
        {
            using var banco = BancoDados.Criar();
            var usuarios = new UsuarioRepository(banco);
            var autenticacao = new AutenticacaoService(usuarios);

            if (args.Contains("--preparar-admin"))
            {
                using var preparacao = new FormLogin(autenticacao, apenasPreparacao: true);
                preparacao.ShowDialog();
                return;
            }

            while (true)
            {
                using var login = new FormLogin(autenticacao);
                if (login.ShowDialog() != DialogResult.OK || login.SessaoAutenticada is not { } sessao)
                    return; // Fechou o Login pelo X -> encerra o programa limpo!

                // Polimorfismo: a variável 'Form janela' aceita FormMenuAdmin OU FormCaixa!
                using Form janela = sessao.Perfil == PerfilUsuario.Administrador
                    ? new FormMenuAdmin(sessao)
                    : new FormCaixa(sessao);
                janela.ShowDialog();
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Falha ao iniciar: {ex.GetType().Name}");
            string mensagem = ex is InvalidOperationException or UnauthorizedAccessException
                ? ex.Message
                : "Confira a configuração do MarketFlow.";
            MessageBox.Show(mensagem, "MarketFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
```

---

## 5. Preparação da Conta `Caixa` e Testes Obrigatórios (`A15.01`–`A15.04`)

> [!NOTE]
> **Como criar sua conta de `Caixa` hoje (antes de construir `FormUsuarios` na Aula 24)?**
> - **Estudando de forma 100% autônoma (na sua própria solução da Aula 15, sem tocar no Designer):** você já tem `AutenticacaoService.CriarAsync` pronto desde a Aula 14! Para gravar uma conta de operador `Caixa` no seu `marketflow_db`:
>   1. Temporariamente em `Views/FormMenuAdmin.cs`, receba também `AutenticacaoService autenticacao` no construtor (`private readonly AutenticacaoService _autenticacao = null!;` e `_autenticacao = autenticacao;`, passando `new FormMenuAdmin(sessao, autenticacao)` no `Program.cs`) e adicione este método temporário (trocando `"DefinaSuaSenha6"` por uma senha fictícia de 6+ caracteres escolhida por você):
>      ```csharp
>      protected override async void OnShown(EventArgs e)
>      {
>          base.OnShown(e);
>          await MarketFlowApp.Views.Helpers.ExecutorSeguroUi.ExecutarAsync(this, async () =>
>          {
>              await _autenticacao.CriarAsync(_sessao, "caixa.lab", "DefinaSuaSenha6", MarketFlowApp.Models.PerfilUsuario.Caixa);
>              MessageBox.Show(this, "Conta 'caixa.lab' gravada no MySQL! Remova este trecho temporário.", "MarketFlow");
>          });
>      }
>      ```
>   2. Pressione **`F5`**, entre com seu `Administrador` (a conta `caixa.lab` ficará salva permanentemente na tabela `usuario` do MySQL com hash + salt) e feche o aplicativo.
>   3. **Restaure imediatamente** `Views/FormMenuAdmin.cs` e `Program.cs` para o código das Seções 2 e 4 (`Ctrl+Z`) antes de prosseguir!
> - **Em laboratório com professor:** o docente também pode abrir o cadastro inicial pela referência com `--preparar-caixa` ([ensino/README.md](ensino/README.md)).

Execute com **`F5`** e comprove:
1. **`A15.01`:** conta de `Administrador` abre `FormMenuAdmin`; conta de `Caixa` abre `FormCaixa`.
2. **`A15.02`:** teste passar uma sessão de `Caixa` para `AutorizacaoService.ExigirAdministrador(sessaoCaixa)` (ou `new FormMenuAdmin(sessaoCaixa)`) comprovando `UnauthorizedAccessException`.
3. **`A15.03`:** abra `FormMenuAdmin.cs` e `FormCaixa.cs` com `Shift+F7`, verifique a fonte `Segoe UI 10` herdada de `FormBase` e a associação única do `btnSair_Click` na aba `⚡`.
4. **`A15.04`:** faça 3 ciclos completos (`Admin → Trocar usuário → Caixa → Trocar usuário → Admin → Trocar usuário → fechar Login pelo X`) confirmando senha limpa e encerramento completo no Visual Studio 2022.

Registre todas as evidências da [Aula 15 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-15) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 14 — Autenticação segura](14-Autenticacao-Segura.md) · [Próxima: Aula 16 — Modelo de produtos](16-Modelo-de-Produtos.md) · [Índice](README.md)
