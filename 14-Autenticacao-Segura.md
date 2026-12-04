# Aula 14 — Autenticação Segura com Hash + Salt, POO (`EntidadeBase` vs `record`) e SQL Parametrizado

**Duração:** 3h30. **Pré-requisito:** [Aula 13](13-Conectando-Banco-Dados.md), tabela `usuario` vazia e `SELECT 1` funcionando. **Entrega:** hierarquia `EntidadeBase` → `Usuario`, DTO imutável `SessaoUsuario`, `BloqueioNomeado`, repositório SQL parametrizado, `AutenticacaoService` com `PasswordHasher<string>`, primeiro administrador criado pelo fluxo automático de primeiro acesso e login funcional em `FormLogin` sem jamais expor senhas ou hashes (`A14.01`–`A14.08`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Revisar conexão assíncrona da Aula 13 e separar responsabilidades de autenticação |
| Explicação | 30 | `abstract class` (`EntidadeBase`), Entidade (`class`) vs DTO (`record`), SQL parametrizado e Hash+Salt |
| Construção | 60 | Paradas 1 e 2: modelos (`Models`), `BloqueioNomeado` e `UsuarioRepository` |
| Intervalo | 15 | Pausa |
| Prática | 60 | Paradas 3 e 4: `Identity.Core`, `AutenticacaoService`, `AutorizacaoService`, `FormLogin` e `Program` |
| Entrega | 30 | Criar a primeira conta pela tela de login, testar as validações e conferir no phpMyAdmin |

---

## 1. Melhores Práticas de POO e Segurança Aplicadas Hoje

### 1.1 Quando Usar `class` Encapsulada vs `record` (DTO)? (`A14.01` e `A14.03`)
- **Entidade de Domínio (`class` herdando de `EntidadeBase`):** representa algo com **identidade no banco (`Id`)** e **regras que protegem seu estado** (`Usuario`, `Produto`, `Venda`). Usa `sealed` quando não deve ter novas subclasses, propriedades com `private set` e métodos que validam invariantes.
- **DTO (`public sealed record`):** envelope imutável de 1 linha usado **exclusivamente para transportar dados seguros entre camadas**. `SessaoUsuario` leva apenas `(Id, Username, Perfil)` para as telas — **a `SenhaHash` nunca sai da camada de serviço!**

### 1.2 SQL Parametrizado vs SQL Injection (`A14.04`)
- **❌ Vulnerável:** `$"SELECT * FROM usuario WHERE username = '{nome}'"` → um apóstrofo `'` altera a instrução SQL!
- **✅ Seguro:** `WHERE username = @username` + `cmd.Parameters.AddWithValue("username", username)`. O valor é enviado separadamente como dado literal.

### 1.3 Hash + Salt com `PasswordHasher<string>` (Microexperimento — `A14.05`)
**Não existe "descriptografar" um hash!** O `PasswordHasher<string>` mistura cada senha com um **salt** aleatório (PBKDF2), gerando textos diferentes para a mesma senha:

```csharp
using Microsoft.AspNetCore.Identity;

var hasher = new PasswordHasher<string>();
string hash1 = hasher.HashPassword("admin", "SenhaDidatica123");
string hash2 = hasher.HashPassword("admin", "SenhaDidatica123");

Console.WriteLine($"Hashes diferentes? {hash1 != hash2}"); // True (por causa do salt!)
Console.WriteLine(hasher.VerifyHashedPassword("admin", hash1, "SenhaDidatica123")); // Success
Console.WriteLine(hasher.VerifyHashedPassword("admin", hash2, "SenhaDidatica123")); // Success
Console.WriteLine(hasher.VerifyHashedPassword("admin", hash1, "SenhaErrada99999")); // Failed
```

---

## 2. Construção Completa em 4 Paradas Compiláveis (`Ctrl+Shift+B` em cada parada!)

### Parada 1 — Modelos de Domínio e DTO (`Models/` e `Models/Dtos/`) (`A14.01`)

Confirme que a subpasta **`Dtos`** existe dentro de **`Models`**, e crie os **4 arquivos** abaixo:

#### Arquivo 1: `Models/EntidadeBase.cs` (Classe Abstrata Base para Herança de Entidades)
```csharp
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
```

#### Arquivo 2: `Models/PerfilUsuario.cs`
```csharp
namespace MarketFlowApp.Models;

public enum PerfilUsuario
{
    Administrador,
    Caixa
}
```

#### Arquivo 3: `Models/Usuario.cs` (Entidade Encapsulada)
```csharp
namespace MarketFlowApp.Models;

public sealed class Usuario : EntidadeBase
{
    public Usuario(int id, string username, string senhaHash, PerfilUsuario perfil) : base(id)
    {
        username = NormalizarUsername(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(senhaHash);
        if (!Enum.IsDefined(perfil))
            throw new ArgumentException("Perfil inválido.", nameof(perfil));

        Username = username;
        SenhaHash = senhaHash;
        Perfil = perfil;
    }

    public string Username { get; private set; }
    public string SenhaHash { get; private set; }
    public PerfilUsuario Perfil { get; private set; }

    public static string NormalizarUsername(string username)
    {
        username = username.Trim().ToLowerInvariant();
        if (username.Length is < 3 or > 50 || username.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '.'))
            throw new ArgumentException("Usuário: use de 3 a 50 letras sem acentos, números ou ponto.");
        return username;
    }

    public void AtualizarHash(string senhaHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(senhaHash);
        SenhaHash = senhaHash;
    }
}
```

#### Arquivo 4: `Models/Dtos/SessaoUsuario.cs` (DTO Seguro Sem Senha nem Hash!)
```csharp
namespace MarketFlowApp.Models.Dtos;

public sealed record SessaoUsuario(int Id, string Username, PerfilUsuario Perfil);
```

Pressione **`Ctrl+Shift+B`** antes de avançar para a Parada 2!

---

### Parada 2 — Bloqueio Nomeado e Repositório MySQL (`Infrastructure/` e `Repositories/`) (`A14.02` e `A14.04`)

#### Arquivo 5: `Infrastructure/BloqueioNomeado.cs`
Usa `GET_LOCK` e `RELEASE_LOCK` do MySQL/MariaDB para impedir que duas inicializações simultâneas criem dois primeiros administradores ao mesmo tempo (e será reutilizado nas vendas concorrentes da Aula 21!):

```csharp
using System.Diagnostics;
using MySqlConnector;

namespace MarketFlowApp.Infrastructure;

internal static class BloqueioNomeado
{
    public static async Task AdquirirAsync(MySqlConnection conexao, string chave)
    {
        try
        {
            await using var cmd = new MySqlCommand("SELECT GET_LOCK(@chave, 10)", conexao);
            cmd.Parameters.AddWithValue("chave", chave);
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 1)
                throw new TimeoutException("A operação está em andamento em outra conexão. Tente novamente.");
        }
        catch
        {
            // A conexão pode ter perdido a resposta depois de adquirir o bloqueio.
            MySqlConnection.ClearPool(conexao);
            throw;
        }
    }

    public static async Task LiberarAsync(MySqlConnection conexao, string chave)
    {
        try
        {
            await using var cmd = new MySqlCommand("SELECT RELEASE_LOCK(@chave)", conexao);
            cmd.Parameters.AddWithValue("chave", chave);
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 1)
                MySqlConnection.ClearPool(conexao);
        }
        catch (Exception ex)
        {
            // Descarte a conexão física sem encobrir o resultado da transação.
            Trace.WriteLine($"Falha ao liberar o bloqueio: {ex.GetType().Name}");
            MySqlConnection.ClearPool(conexao);
        }
    }
}
```

#### Arquivo 6: `Repositories/IUsuarioRepository.cs`
```csharp
using MarketFlowApp.Models;

namespace MarketFlowApp.Repositories;

public interface IUsuarioRepository
{
    Task<bool> ExistemUsuariosAsync();
    Task<Usuario?> BuscarAsync(string username);
    Task CriarAsync(Usuario usuario);
    Task<int?> TentarCriarPrimeiroAdministradorAsync(Usuario usuario);
    Task AtualizarHashAsync(Usuario usuario);
}
```

#### Arquivo 7: `Repositories/UsuarioRepository.cs`
```csharp
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models;
using MySqlConnector;

namespace MarketFlowApp.Repositories;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly MySqlDataSource _banco;

    public UsuarioRepository(MySqlDataSource banco) => _banco = banco;

    public async Task<bool> ExistemUsuariosAsync()
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        return await ExistemUsuariosAsync(conexao);
    }

    public async Task<Usuario?> BuscarAsync(string username)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            SELECT id, username, senha_hash, perfil FROM usuario WHERE username = @username
            """;
        cmd.Parameters.AddWithValue("username", username);
        await using var leitor = await cmd.ExecuteReaderAsync();
        if (!await leitor.ReadAsync())
            return null;
        return new Usuario(leitor.GetInt32(0), leitor.GetString(1), leitor.GetString(2),
            Enum.Parse<PerfilUsuario>(leitor.GetString(3)));
    }

    public async Task CriarAsync(Usuario usuario)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await InserirAsync(conexao, usuario);
    }

    public async Task<int?> TentarCriarPrimeiroAdministradorAsync(Usuario usuario)
    {
        if (usuario.Perfil != PerfilUsuario.Administrador)
            throw new ArgumentException("A primeira conta deve ser de administrador.");

        const string chave = "marketflow_db:primeiro-admin";
        await using var conexao = await _banco.OpenConnectionAsync();
        await BloqueioNomeado.AdquirirAsync(conexao, chave);
        try
        {
            if (await ExistemUsuariosAsync(conexao))
                return null;
            return await InserirAsync(conexao, usuario);
        }
        finally
        {
            await BloqueioNomeado.LiberarAsync(conexao, chave);
        }
    }

    public async Task AtualizarHashAsync(Usuario usuario)
    {
        await using var conexao = await _banco.OpenConnectionAsync();
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = "UPDATE usuario SET senha_hash = @hash WHERE id = @id";
        cmd.Parameters.AddWithValue("hash", usuario.SenhaHash);
        cmd.Parameters.AddWithValue("id", usuario.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<bool> ExistemUsuariosAsync(MySqlConnection conexao)
    {
        await using var cmd = new MySqlCommand("SELECT EXISTS(SELECT 1 FROM usuario)", conexao);
        return Convert.ToBoolean(await cmd.ExecuteScalarAsync());
    }

    private static async Task<int> InserirAsync(MySqlConnection conexao, Usuario usuario)
    {
        await using var cmd = new MySqlCommand("""
            INSERT INTO usuario(username, senha_hash, perfil) VALUES (@username, @hash, @perfil)
            """, conexao);
        cmd.Parameters.AddWithValue("username", usuario.Username);
        cmd.Parameters.AddWithValue("hash", usuario.SenhaHash);
        cmd.Parameters.AddWithValue("perfil", usuario.Perfil.ToString());
        await cmd.ExecuteNonQueryAsync();
        return checked((int)cmd.LastInsertedId);
    }
}
```

Pressione **`Ctrl+Shift+B`** antes de avançar para a Parada 3!

---

### Parada 3 — Instalar `Microsoft.Extensions.Identity.Core` e Criar Serviços (`Services/`) (`A14.05`–`A14.06`)

1. No Visual Studio 2022: botão direito em **`MarketFlowApp`** → **Gerenciar Pacotes do NuGet...** → procure e instale **`Microsoft.Extensions.Identity.Core`** versão **`8.0.34`**, a mesma instalada na referência.
2. Crie **`Services/AutorizacaoService.cs`**:

```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;

namespace MarketFlowApp.Services;

public static class AutorizacaoService
{
    public static void ExigirAdministrador(SessaoUsuario sessao)
    {
        if (sessao.Perfil != PerfilUsuario.Administrador)
            throw new UnauthorizedAccessException("Esta operação exige um administrador.");
    }

    public static void ExigirCaixa(SessaoUsuario sessao)
    {
        if (sessao.Perfil != PerfilUsuario.Caixa)
            throw new UnauthorizedAccessException("Esta operação exige um operador de caixa.");
    }
}
```

3. Crie **`Services/AutenticacaoService.cs`** (note a **injeção explícita pelo construtor** e o fato de a senha **nunca** sofrer `Trim()`, preservando espaços intencionais!):

```csharp
using MarketFlowApp.Models;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Repositories;
using Microsoft.AspNetCore.Identity;

namespace MarketFlowApp.Services;

public sealed class AutenticacaoService
{
    private const int TamanhoMinimoSenha = 6;
    private const int TamanhoMaximoSenha = 128;

    private readonly IUsuarioRepository _usuarios;
    private readonly PasswordHasher<string> _hasher = new();

    public AutenticacaoService(IUsuarioRepository usuarios) => _usuarios = usuarios;

    public async Task<bool> PrimeiroAcessoAsync() => !await _usuarios.ExistemUsuariosAsync();

    public async Task<SessaoUsuario?> EntrarAsync(string username, string senha)
    {
        if (senha.Length is < TamanhoMinimoSenha or > TamanhoMaximoSenha)
            return null;

        try
        {
            username = Usuario.NormalizarUsername(username);
        }
        catch (ArgumentException)
        {
            return null;
        }

        var usuario = await _usuarios.BuscarAsync(username);
        if (usuario is null)
            return null;
        var resultado = _hasher.VerifyHashedPassword(usuario.Username, usuario.SenhaHash, senha);
        if (resultado == PasswordVerificationResult.Failed)
            return null;

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.AtualizarHash(_hasher.HashPassword(usuario.Username, senha));
            await _usuarios.AtualizarHashAsync(usuario);
        }
        return new SessaoUsuario(usuario.Id, usuario.Username, usuario.Perfil);
    }

    public Task CriarAsync(SessaoUsuario administrador, string username, string senha, PerfilUsuario perfil)
    {
        AutorizacaoService.ExigirAdministrador(administrador);
        return _usuarios.CriarAsync(CriarUsuario(username, senha, perfil));
    }

    public async Task<SessaoUsuario?> PrepararAdministradorAsync(string username, string senha)
    {
        var usuario = CriarUsuario(username, senha, PerfilUsuario.Administrador);
        int? id = await _usuarios.TentarCriarPrimeiroAdministradorAsync(usuario);
        return id is int idCriado ? new SessaoUsuario(idCriado, usuario.Username, usuario.Perfil) : null;
    }

    private Usuario CriarUsuario(string username, string senha, PerfilUsuario perfil)
    {
        username = Usuario.NormalizarUsername(username);
        if (senha.Length is < TamanhoMinimoSenha or > TamanhoMaximoSenha)
            throw new ArgumentException($"Use uma senha de {TamanhoMinimoSenha} a {TamanhoMaximoSenha} caracteres.");
        return new Usuario(0, username, _hasher.HashPassword(username, senha), perfil);
    }
}
```

---

### Parada 4 — Ligar `Views/FormLogin.cs` e `Program.cs` (`A14.07` e `A14.08`)

#### Preparar o primeiro acesso no Designer

Abra o FormLogin com Shift+F7. Altere o ClientSize para 464 × 356. Deixe usuário e senha nas posições da Aula 11. Posicione os botões e o rótulo de status nos valores abaixo. Após essa etapa, o código encolhe o formulário quando a confirmação fica oculta.

| Controle | Contêiner | Location | Size | Propriedades |
| --- | --- | --- | --- | --- |
| `pnlConfirmacao` (Panel) | FormLogin | 24; 150 | 416; 58 | TabIndex 4 |
| `lblConfirmarSenha` (Label) | pnlConfirmacao | 0; 0 | 240; 26 | Text = Confirme a senha, AutoSize = False, TabIndex 0 |
| `txtConfirmarSenha` (TextBox) | pnlConfirmacao | 0; 26 | 416; 28 | UseSystemPasswordChar = True, MaxLength 128, TabIndex 1 |
| `btnEntrar` | FormLogin | 24; 225 | 180; 34 | Anchor = Bottom, Left, TabIndex 5 |
| `btnTestarConexao` | FormLogin | 222; 225 | 218; 34 | Anchor = Bottom, Left, TabIndex 6 |
| `lblStatusConexao` | FormLogin | 24; 276 | 416; 62 | Anchor = Bottom, Left, TabIndex 7 |

Vincule (ou mantenha vinculados na aba `⚡`) os três eventos já criados nas Aulas 11 e 13 (`btnEntrar.Click → btnEntrar_Click`, `btnTestarConexao.Click → btnTestarConexao_Click` e `FormLogin.Shown → FormLogin_Shown`). Confirme que `lblConfirmarSenha` e `txtConfirmarSenha` foram soltos **dentro** de `pnlConfirmacao` e que `Anchor = Bottom, Left` foi aplicado aos três controles inferiores: é essa ancoragem que move os botões e o rótulo automaticamente para cima quando `AtualizarModo` encolhe a altura da janela no login comum. O teste de conexão agora usa `PrimeiroAcessoAsync` para consultar a tabela de usuários; um banco vazio oferece a criação da primeira conta e o bloqueio nomeado garante um único administrador inicial mesmo em concorrência.

#### Atualizar `Views/FormLogin.cs`
```csharp
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;
using MarketFlowApp.Views.Helpers;
using MySqlConnector;

namespace MarketFlowApp.Views;

public partial class FormLogin : FormBase
{
    private readonly AutenticacaoService _autenticacao = null!;
    private readonly bool _apenasPreparacao;
    private bool _primeiroAcesso = true;

    public SessaoUsuario? SessaoAutenticada { get; private set; }

    public FormLogin() => InitializeComponent();

    public FormLogin(AutenticacaoService autenticacao, bool apenasPreparacao = false) : this()
    {
        _autenticacao = autenticacao;
        _apenasPreparacao = apenasPreparacao;
        AtualizarModo(false, false, "Aguardando teste de conexão.");
    }

    private async void FormLogin_Shown(object? sender, EventArgs e) => await VerificarAcessoAsync();

    private async void btnTestarConexao_Click(object? sender, EventArgs e) => await VerificarAcessoAsync();

    private void AtualizarModo(bool primeiroAcesso, bool podeEntrar, string mensagem)
    {
        if (_primeiroAcesso != primeiroAcesso)
        {
            int espacoConfirmacao = pnlConfirmacao.Height + (pnlConfirmacao.Top - txtSenha.Bottom);
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + (primeiroAcesso ? espacoConfirmacao : -espacoConfirmacao));
        }
        _primeiroAcesso = primeiroAcesso;
        pnlConfirmacao.Visible = primeiroAcesso;
        lblSenha.Text = primeiroAcesso ? "Senha (6 a 128 caracteres)" : "Senha";
        Text = primeiroAcesso ? "MarketFlow | Primeiro acesso" : "MarketFlow | Entrar";
        btnEntrar.Text = primeiroAcesso ? "Criar administrador" : "Entrar";
        btnEntrar.Enabled = podeEntrar;
        lblStatusConexao.Text = mensagem;
    }

    private Task VerificarAcessoAsync() => ExecutorSeguroUi.ExecutarAsync(this, async () =>
    {
        lblStatusConexao.Text = "Testando conexão…";
        btnEntrar.Enabled = false;
        try
        {
            bool primeiroAcesso = await _autenticacao.PrimeiroAcessoAsync();
            if (primeiroAcesso)
                AtualizarModo(true, true, "Crie a primeira conta para administrar o MarketFlow.");
            else
                MostrarLogin("Conectado ao MySQL. Entre com sua conta.");
        }
        catch (MySqlException ex)
        {
            MostrarFalhaDeConexao(ex);
        }
    });

    private void MostrarLogin(string mensagem) => AtualizarModo(false, !_apenasPreparacao,
        _apenasPreparacao ? "Já existe uma conta. Abra o MarketFlow normalmente para entrar." : mensagem);

    private void MostrarFalhaDeConexao(MySqlException ex)
    {
        string mensagem = ex.Number == 1146
            ? "Importe o script 001-usuarios.sql e clique em Testar conexão."
            : BancoDados.Diagnosticar(ex);
        AtualizarModo(false, false, mensagem);
    }

    private async void btnEntrar_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtUsuario.Text) || txtSenha.TextLength == 0)
        {
            lblStatusConexao.Text = "Preencha o usuário e a senha.";
            return;
        }

        string senha = txtSenha.Text;
        if (_primeiroAcesso && senha != txtConfirmarSenha.Text)
        {
            lblStatusConexao.Text = "Digite a mesma senha nos dois campos.";
            txtConfirmarSenha.SelectAll();
            txtConfirmarSenha.Focus();
            return;
        }

        SessaoUsuario? sessao = null;
        await ExecutorSeguroUi.ExecutarAsync(this, async () =>
        {
            txtSenha.Clear();
            txtConfirmarSenha.Clear();
            try
            {
                if (_primeiroAcesso)
                {
                    sessao = await _autenticacao.PrepararAdministradorAsync(txtUsuario.Text, senha);
                    if (sessao is null)
                        MostrarLogin("O primeiro administrador já foi criado. Entre com sua conta.");
                }
                else
                {
                    sessao = await _autenticacao.EntrarAsync(txtUsuario.Text, senha);
                    if (sessao is null)
                        lblStatusConexao.Text = "Usuário ou senha inválidos.";
                }
            }
            catch (ArgumentException ex)
            {
                lblStatusConexao.Text = ex.Message;
            }
            catch (MySqlException ex)
            {
                MostrarFalhaDeConexao(ex);
            }
        });

        if (sessao is null)
        {
            txtSenha.Focus();
            return;
        }

        SessaoAutenticada = sessao;
        DialogResult = DialogResult.OK;
        Close();
    }
}
```

#### Atualizar `Program.cs` (Etapa da Aula 14)
```csharp
using System.Globalization;
using MarketFlowApp.Infrastructure;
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
            var autenticacao = new AutenticacaoService(new UsuarioRepository(banco));

            if (args.Contains("--preparar-admin"))
            {
                using var preparacao = new FormLogin(autenticacao, apenasPreparacao: true);
                preparacao.ShowDialog();
                return;
            }

            using var login = new FormLogin(autenticacao);
            if (login.ShowDialog() == DialogResult.OK && login.SessaoAutenticada is { } sessao)
            {
                MessageBox.Show($"Sessão autenticada: {sessao.Username} ({sessao.Perfil}).", "MarketFlow");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex is InvalidOperationException ? ex.Message : "Confira a configuração do MarketFlow.",
                "MarketFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
```

---

## 3. Como Criar o Primeiro Administrador no Visual Studio 2022 (`A14.07`–`A14.08`)

1. Com a tabela de usuários vazia, pressione **F5**. A janela detecta o banco e exibe **MarketFlow | Primeiro acesso**. Pelo terminal, use `dotnet run --project src/MarketFlowApp`.
2. Experimente duas senhas diferentes. Depois digite a mesma senha curta nos dois campos. A janela deve explicar o erro e permanecer aberta.
3. Cadastre um usuário como `admin.lab` com uma senha de 6 a 128 caracteres, confirmada no segundo campo. O formulário entrega `SessaoUsuario` sem outra digitação. Nesta aula, o programa encerra após concluir o formulário. Na Aula 15 você passa essa sessão ao menu do perfil.

### Testes no login normal

1. Abra o programa novamente e entre como `ADMIN.LAB` com a senha correta. O nome é normalizado.
2. Teste senha errada e usuário inexistente. Ambos exibem «Usuário ou senha inválidos.» no rodapé e limpam `txtSenha`.
3. Confirme que a janela abre com o botão **Entrar** e sem o campo de confirmação, pois a tabela já contém uma conta.
4. No phpMyAdmin, confirme que a senha não está em texto puro:
   ```sql
   USE marketflow_db;
   SELECT id, username, perfil, CHAR_LENGTH(senha_hash) AS tamanho_hash FROM usuario;
   ```

---

## 4. Erros Comuns (❌ Errado vs ✅ Certo)

| Erro / Sintoma | Causa provável | Como resolver |
| --- | --- | --- |
| **`CS0246`: `PasswordHasher` não encontrado** | Faltou instalar `Microsoft.Extensions.Identity.Core` ou `using Microsoft.AspNetCore.Identity;`. | Instale o pacote `8.0.x` via NuGet e confira o `using`. |
| **Senha com espaços nas pontas rejeitada no login** | Aplicou `.Trim()` na senha em vez de aplicar apenas no `username`. | Jamais dê `Trim()` em senhas; preserve-a exatamente como digitada. |
| **O aplicativo exibe Entrar em vez de Primeiro acesso** | A tabela `usuario` já tem conta cadastrada. | Use o login existente. Para repetir o exercício, use uma base de laboratório nova. |

Registre todas as evidências da [Aula 14 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-14) no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 13 — Conexão assíncrona](13-Conectando-Banco-Dados.md) · [Próxima: Aula 15 — Sessão e perfis](15-Sessao-e-Perfis.md) · [Índice](README.md)
