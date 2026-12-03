# Aula 24 — Cadastro de Usuários no Designer (`ComboBox` + `Enum`), Reuso de Serviço e Composição Final

**Duração:** 3h30. **Pré-requisito:** [Aula 23](23-Relatorio-de-Vendas.md). **Entrega:** tela definitiva `FormUsuarios` montada no **Designer do Visual Studio 2022** com `ComboBox` fechado (`DropDownList`) vinculado a `PerfilUsuario`, reutilizando `AutenticacaoService.CriarAsync` sem duplicar hash nem SQL, integrada ao `FormMenuAdmin` e `Program.cs` finais (`A24.01`–`A24.06`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Revisar `AutenticacaoService.CriarAsync` construído na Aula 14 |
| Explicação | 30 | Reuso da camada de serviço, `ComboBox` com `Enum` e defesa em profundidade |
| Construção | 60 | Montar `FormUsuarios` no Designer, finalizar `FormMenuAdmin.cs` e `Program.cs` |
| Intervalo | 15 | Pausa |
| Prática | 60 | Cadastrar contas `Caixa` e `Administrador`, testar limites de tamanho e duplicidade `1062` |
| Entrega | 30 | Demonstrar login da conta criada, bloqueio de `Caixa` e limites de escopo (`A24.01`–`A24.06`) |

---

## 1. O Poder da Arquitetura em Camadas + `ComboBox` Vinculado a `Enum` (`A24.01` e `A24.04`)

Repare como **`FormUsuarios.cs` tem apenas 36 linhas!** Toda a lógica crítica — exigir administrador, normalizar `username`, validar 12 a 128 caracteres sem `Trim()`, verificar `Enum.IsDefined`, gerar **Hash + Salt** com `PasswordHasher<string>` e executar `INSERT` parametrizado — já foi construída e testada na Aula 14 dentro de `AutenticacaoService.CriarAsync`!

- **`DropDownStyle = ComboBoxStyle.DropDownList`:** impede digitação livre de perfis inventados na tela.
- **`cmbPerfil.DataSource = Enum.GetValues<PerfilUsuario>();`:** preenche automaticamente as opções `Administrador` e `Caixa` direto do `enum`.
- **`cmbPerfil.SelectedItem = PerfilUsuario.Caixa;`:** seleciona `Caixa` como padrão seguro (evita criar administradores por descuido!).

---

## 2. Montando `Views/FormUsuarios` no Designer do Visual Studio 2022 (`Shift+F7`)

### Passo 1 — Criar o Formulário Herdando de `FormBase`
1. Clique direito em **`Views`** → **Adicionar → Formulário (Windows Forms)...** → nomeie **`FormUsuarios.cs`**.
2. Em `FormUsuarios.cs` (`F7`), troque `: Form` por **`: FormBase`** e compile (`Ctrl+Shift+B`).
3. No Designer (`Shift+F7`), configure no formulário (`F4`):
   - `Text` = `MarketFlow | Cadastro de usuários`
   - `ClientSize` = `464; 308` | `FormBorderStyle` = `FixedDialog` | `MaximizeBox` = `False`

### Passo 2 — Arrastar Todos os 7 Controles

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Label` | `lblNovoUsuario` | `Location = 24; 21`; `Size = 150; 26`; `AutoSize = False`; `Text = Usuário`; `TabIndex = 0` | *(nenhum)* |
| `TextBox` | `txtNovoUsuario` | `Location = 24; 47`; `Size = 416; 28`; `MaxLength = 50`; `TabIndex = 1` | *(nenhum)* |
| `Label` | `lblNovaSenha` | `Location = 24; 88`; `Size = 416; 26`; `AutoSize = False`; `Text = Senha (12 a 128 caracteres)`; `TabIndex = 2` | *(nenhum)* |
| `TextBox` | `txtNovaSenha` | `Location = 24; 114`; `Size = 416; 28`; `MaxLength = 128`; `UseSystemPasswordChar = True`; `TabIndex = 3` | *(nenhum)* |
| `Label` | `lblPerfil` | `Location = 24; 155`; `Size = 150; 26`; `AutoSize = False`; `Text = Perfil`; `TabIndex = 4` | *(nenhum)* |
| `ComboBox` | `cmbPerfil` | `Location = 24; 181`; `Size = 416; 29`; `DropDownStyle = DropDownList`; `TabIndex = 5` | *(nenhum)* |
| `Button` | `btnCadastrar` | `Location = 24; 235`; `Size = 180; 34`; `Text = Cadastrar`; `TabIndex = 6` (configure `FormUsuarios.AcceptButton = btnCadastrar`!) | `Click` → `btnCadastrar_Click` |

---

## 3. Código Completo e Definitivo dos 3 Arquivos Finais do `MarketFlowApp`

### Arquivo 1: `Views/FormUsuarios.cs`
```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;

namespace MarketFlowApp.Views;

public partial class FormUsuarios : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly AutenticacaoService _autenticacao = null!;

    public FormUsuarios() => InitializeComponent();

    public FormUsuarios(SessaoUsuario sessao, AutenticacaoService autenticacao) : this()
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        _sessao = sessao;
        _autenticacao = autenticacao;
        cmbPerfil.DataSource = Enum.GetValues<PerfilUsuario>();
        cmbPerfil.SelectedItem = PerfilUsuario.Caixa;
    }

    private async void btnCadastrar_Click(object? sender, EventArgs e) =>
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            if (cmbPerfil.SelectedItem is not PerfilUsuario perfil)
                throw new ArgumentException("Selecione um perfil.");

            string senha = txtNovaSenha.Text;
            txtNovaSenha.Clear();
            await _autenticacao.CriarAsync(_sessao, txtNovoUsuario.Text, senha, perfil);
            txtNovoUsuario.Clear();
            MessageBox.Show(this, "Usuário cadastrado.", "MarketFlow");
        });
}
```

### Arquivo 2: `Views/FormMenuAdmin.cs` (Menu Administrativo Definitivo)
No Designer de `FormMenuAdmin.cs`, altere `btnUsuarios.Enabled = True` (agora todos os 4 botões ficam ativos!) e confirme o código definitivo:

```csharp
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;

namespace MarketFlowApp.Views;

public partial class FormMenuAdmin : FormBase
{
    private readonly SessaoUsuario _sessao = null!;
    private readonly ProdutoService _produtos = null!;
    private readonly AutenticacaoService _autenticacao = null!;
    private readonly VendaService _vendas = null!;

    public FormMenuAdmin() => InitializeComponent();

    public FormMenuAdmin(SessaoUsuario sessao, ProdutoService produtos, AutenticacaoService autenticacao, VendaService vendas) : this()
    {
        AutorizacaoService.ExigirAdministrador(sessao);
        _sessao = sessao;
        _produtos = produtos;
        _autenticacao = autenticacao;
        _vendas = vendas;
        lblBoasVindas.Text = $"Olá, {sessao.Username}";
    }

    private void btnProdutos_Click(object? sender, EventArgs e)
    {
        using var janela = new FormProdutos(_sessao, _produtos);
        janela.ShowDialog(this);
    }

    private void btnUsuarios_Click(object? sender, EventArgs e)
    {
        using var janela = new FormUsuarios(_sessao, _autenticacao);
        janela.ShowDialog(this);
    }

    private void btnRelatorio_Click(object? sender, EventArgs e)
    {
        using var janela = new FormRelatorioVendas(_sessao, _vendas);
        janela.ShowDialog(this);
    }

    private void btnSair_Click(object? sender, EventArgs e) => Close();
}
```

### Arquivo 3: `Program.cs` (Composição Definitiva de Todo o `MarketFlowApp`)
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
            var produtos = new ProdutoRepository(banco);
            var autenticacao = new AutenticacaoService(usuarios);
            var produtoService = new ProdutoService(produtos);
            var vendaService = new VendaService(new VendaRepository(banco), produtos);

            if (args.Contains("--preparar-admin"))
            {
                using var preparacao = new FormLogin(banco, autenticacao, prepararAdmin: true);
                preparacao.ShowDialog();
                return;
            }

            while (true)
            {
                using var login = new FormLogin(banco, autenticacao);
                if (login.ShowDialog() != DialogResult.OK || login.SessaoAutenticada is not { } sessao)
                    return;

                if (args.Contains("--preparar-caixa"))
                {
                    AutorizacaoService.ExigirAdministrador(sessao);
                    using var cadastro = new FormUsuarios(sessao, autenticacao);
                    cadastro.ShowDialog();
                    return;
                }

                using Form janela = sessao.Perfil == PerfilUsuario.Administrador
                    ? new FormMenuAdmin(sessao, produtoService, autenticacao, vendaService)
                    : new FormCaixa(sessao, vendaService);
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

## 4. Roteiro de Testes Obrigatórios (`A24.01`–`A24.06`)

1. **Fronteiras de `username` e `senha` (`A24.02`–`A24.03`):**
   - Teste **cadastro** com 2 caracteres, com acento (`joão`) e com uma versão maiúscula de um usuário já cadastrado → recusados (duplicado devolve mensagem amigável do erro `1062` preservando `txtNovoUsuario` para correção!).
   - Teste senha de 11 caracteres (recusada) e senha de 12+ caracteres contendo espaços nas pontas (cadastrada e validada exatamente com os espaços preservados!).
2. **Fluxo completo por perfil (`A24.05`):** cadastre uma nova conta `Caixa`, clique em **Trocar usuário**, entre com a conta criada e confirme que abre `FormCaixa` (e que chamar `autenticacao.CriarAsync` com sessão de `Caixa` lança `UnauthorizedAccessException`).
3. **Limites honestos (`A24.06`):** registre por que clicar em *Trocar usuário* renova a sessão na tela e o que faltaria em um sistema comercial real (revogação imediata no servidor e fluxo seguro de redefinição de senha).

Registre todas as evidências da [Aula 24 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-24) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 23 — Relatório de vendas](23-Relatorio-de-Vendas.md) · [Próxima: Aula 25 — Testes e publicação](25-Testes-e-Publicacao.md) · [Índice](README.md)
