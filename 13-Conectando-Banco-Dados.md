# Aula 13 — Conexão Assíncrona (`async`/`await`), Configuração Local e Pool MySQL

**Duração:** 3h30. **Pré-requisito:** [Aula 12](12-Criando-Banco-Dados-MySQL.md) (XAMPP com `marketflow_db` e `marketflow_app` prontos) e `FormLogin` da [Aula 11](11-Criando-Interface-Login.md). **Entrega:** `MySqlConnector` instalado, arquivo local `appsettings.local.json` (com override por `MARKETFLOW_DB`), classes `ConfiguracaoBanco`, `BancoDados` e `ExecutorSeguroUi` implementadas e tela `FormLogin` executando diagnóstico `SELECT 1` assíncrono com mensagens claras em português sem congelar a janela (`A13.01`–`A13.05`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Conferir porta do MySQL no XAMPP, `marketflow_db` e `MarketFlow.sln` |
| Explicação | 30 | NuGet, JSON local vs `MARKETFLOW_DB`, Pool (`MySqlDataSource`), `async`/`await` e `finally` |
| Construção | 60 | Instalar `MySqlConnector`, criar `appsettings.local.json`, `ConfiguracaoBanco` e `BancoDados` |
| Intervalo | 15 | Pausa |
| Prática | 60 | Criar `ExecutorSeguroUi`, atualizar `FormLogin` no Designer e testar falhas reais |
| Entrega | 30 | Demonstrar `SELECT 1`, janela responsiva (`Task.Delay`), MySQL parado e precedência |

---

## 1. Conceitos Fundamentais (O Quê, Como e Por Quê)

### 1.1 NuGet e Configuração Segura Sem Senha no Código (`A13.01` e `A13.02`)
- **NuGet (`MySqlConnector`):** gerenciador oficial de pacotes do .NET. Instalar **`MySqlConnector`** adiciona a referência em `MarketFlowApp.csproj` e libera os tipos `MySqlDataSource`, `MySqlConnection`, `MySqlCommand` e `MySqlException`. *(Não instale o driver antigo `MySql.Data`.)*
- **Configuração em dois níveis:**
  1. **Prioridade 1 — Variável de ambiente `MARKETFLOW_DB`:** se existir no Windows, prevalece sempre (ideal para laboratório e testes automatizados). *Lembrete:* se alterar uma variável do Windows, **feche e reabra o Visual Studio 2022**.
  2. **Prioridade 2 — Arquivo `appsettings.local.json`:** arquivo JSON local na pasta do projeto (`MarketFlowApp`), **ignorado pelo `.gitignore`** (nunca vai para o Git!), com um modelo seguro `appsettings.example.json` versionado.

### 1.2 Pool de Conexões (`MySqlDataSource`) e Descarte (`using` / `await using`) (`A13.03`)
- Criamos **um único `MySqlDataSource`** no `Program.cs` dentro de `using var banco = BancoDados.Criar();`. Ele administra automaticamente um **Pool (piscina)** de conexões TCP reutilizáveis.
- Em cada consulta, usamos **`await using var cmd = banco.CreateCommand("SELECT 1");`**: ao terminar o bloco (mesmo se der erro!), a conexão retorna limpa ao Pool sem vazar memória nem sockets.

### 1.3 Programação Assíncrona no Windows Forms (`async`/`await` e `async void`) (`A13.04`)

O Windows Forms possui **uma única Thread de Interface (UI Thread)** desenhando controles e respondendo ao mouse:

```mermaid
sequenceDiagram
    participant U as Janela FormLogin (UI Thread)
    participant C as ExecutorSeguroUi + BancoDados
    participant DB as MySQL no XAMPP (Porta 3306)
    U->>C: Clique em Testar conexao (desabilita janela)
    C->>DB: Envia SELECT 1 com await ExecuteScalarAsync()
    Note over U: Com await, a UI Thread fica LIVRE e nao congela!
    DB-->>C: Responde 1
    C->>U: Retoma apos await, mostra status e reabilita no finally
```

- **Nunca use `.Result` ou `.Wait()` em WinForms:** trava a interface e pode causar *deadlock*.
- **Métodos normais** retornam `Task` ou `Task<T>`.
- **Exceção única — `async void`:** permitido **apenas** em manipuladores de evento do WinForms (`private async void btnTestarConexao_Click(...)`), nunca em serviços ou repositórios!

---

## 2. Preparação no Visual Studio 2022 (`A13.01` e `A13.02`)

### Passo 1 — Instalar `MySqlConnector` pelo NuGet
1. No **Gerenciador de Soluções** (`Ctrl+Alt+L`), clique com o botão direito em **`MarketFlowApp`** → **Gerenciar Pacotes do NuGet...** → aba **Procurar**.
2. Pesquise **`MySqlConnector`** (autor *Bradley Grainger*), selecione a versão **`2.6.2`** (compatível com `.NET 8`) e clique em **Instalar**.
3. Pressione **`Ctrl+Shift+B`** para confirmar a compilação.

### Passo 2 — Criar `appsettings.example.json` e `appsettings.local.json`
1. Clique direito em **`MarketFlowApp`** → **Adicionar → Novo Item...** → **Arquivo JSON** → nomeie **`appsettings.example.json`** com este modelo (sem senha real):

```json
{
  "ConnectionStrings": {
    "MarketFlow": "Server=127.0.0.1;Port=3306;Database=marketflow_db;User ID=marketflow_app;Password=TROQUE_ESTA_SENHA;SslMode=None;DateTimeKind=Utc;"
  }
}
```

2. Crie outro arquivo JSON na mesma pasta chamado **`appsettings.local.json`**, copie o conteúdo acima e **substitua `TROQUE_ESTA_SENHA`** pela senha que você definiu no script `000` (e ajuste `Port` caso o seu XAMPP não use `3306`).
3. Abra `MarketFlowApp.csproj` com duplo clique no projeto. Dentro de `<Project>`, depois de `</PropertyGroup>`, acrescente o grupo abaixo. Preserve o grupo que contém a referência ao MySqlConnector. A configuração local é copiada para a saída de compilação. A publicação recebe o modelo versionado.

```xml
<ItemGroup>
  <None Update="appsettings.local.json" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="Never" />
  <None Update="appsettings.example.json" CopyToPublishDirectory="PreserveNewest" />
</ItemGroup>
```

---

## 3. Código Completo e Compilável desta Etapa (5 Arquivos)

### Arquivo 1: `Infrastructure/ConfiguracaoBanco.cs` (`Shift+Alt+C` na pasta `Infrastructure`)

```csharp
using System.Text.Json;
using MySqlConnector;

namespace MarketFlowApp.Infrastructure;

public static class ConfiguracaoBanco
{
    public static string Ler() => Ler(AppContext.BaseDirectory, Environment.GetEnvironmentVariable("MARKETFLOW_DB"));

    public static string Ler(string pasta, string? variavel)
    {
        var conexao = variavel;
        if (string.IsNullOrWhiteSpace(conexao))
        {
            var caminho = Path.Combine(pasta, "appsettings.local.json");
            if (!File.Exists(caminho))
                throw new InvalidOperationException("Copie appsettings.example.json para appsettings.local.json e configure a senha, ou defina MARKETFLOW_DB.");
            try
            {
                using var json = JsonDocument.Parse(File.ReadAllText(caminho));
                conexao = json.RootElement.GetProperty("ConnectionStrings").GetProperty("MarketFlow").GetString();
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException("Confira o arquivo appsettings.local.json e a chave ConnectionStrings.MarketFlow.");
            }
        }

        if (string.IsNullOrWhiteSpace(conexao))
            throw new InvalidOperationException("Preencha a conexão do MarketFlow.");
        try
        {
            var opcoes = new MySqlConnectionStringBuilder(conexao)
            {
                DateTimeKind = MySqlDateTimeKind.Utc,
                UseAffectedRows = false
            };
            return opcoes.ConnectionString;
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            throw new InvalidOperationException("A configuração da conexão MySQL é inválida. Confira a sintaxe e a porta.");
        }
    }
}
```

> [!TIP]
> **Por que fixamos `DateTimeKind = Utc` e `UseAffectedRows = false` no código?**
> `DateTimeKind = Utc` garante datas consistentes para o relatório (Aula 23); `UseAffectedRows = false` faz o MySQL retornar `1` (linha encontrada) quando editamos um produto sem alterar texto (Aula 18), evitando falso aviso de erro!

### Arquivo 2: `Infrastructure/BancoDados.cs`

```csharp
using MySqlConnector;

namespace MarketFlowApp.Infrastructure;

public static class BancoDados
{
    public static MySqlDataSource Criar() => new MySqlDataSourceBuilder(ConfiguracaoBanco.Ler()).Build();

    public static async Task TestarConexaoAsync(MySqlDataSource banco)
    {
        await using var cmd = banco.CreateCommand("SELECT 1");
        await cmd.ExecuteScalarAsync();
    }

    public static string Diagnosticar(MySqlException erro) => erro.Number switch
    {
        1044 or 1045 => "Confira o usuário, a senha e as permissões do script 000-setup-banco-usuario.sql.",
        1049 => "Banco marketflow_db ausente. Execute 000-setup-banco-usuario.sql.",
        1146 => "Tabela ausente. Importe o script SQL correspondente à aula no phpMyAdmin.",
        1062 => "Já existe um cadastro com esse código ou nome de usuário.",
        0 or 1042 => "Inicie MySQL no painel do XAMPP e confira se a porta configurada corresponde à do painel (padrão 3306).",
        _ => $"O MySQL não concluiu a operação. Código {erro.Number}."
    };
}
```

### Arquivo 3: `Views/Helpers/ExecutorSeguroUi.cs` (Crie a subpasta `Helpers` dentro de `Views`)

Centraliza o padrão `Enabled = false` → `try` → `catch` → `finally` (`Enabled = true`) para todas as telas do MarketFlow:

```csharp
using System.Diagnostics;
using MarketFlowApp.Infrastructure;
using MySqlConnector;

namespace MarketFlowApp.Views.Helpers;

internal static class ExecutorSeguroUi
{
    public static async Task ExecutarAsync(Form janela, Func<Task> acao)
    {
        janela.Enabled = false;
        try
        {
            await acao();
        }
        catch (Exception ex)
        {
            MostrarErro(janela, ex);
        }
        finally
        {
            janela.Enabled = true;
        }
    }

    public static void MostrarErro(Form janela, Exception ex)
    {
        Trace.WriteLine($"Falha na interface: {ex.GetType().Name}");
        string mensagem = ex switch
        {
            MySqlException { Number: 1062 } => "Já existe um cadastro com esse código ou nome de usuário.",
            MySqlException erro => BancoDados.Diagnosticar(erro),
            ArgumentException or InvalidOperationException or UnauthorizedAccessException or TimeoutException => ex.Message,
            OverflowException => "A quantidade ou o valor ultrapassa o limite permitido.",
            _ => "Não foi possível concluir a operação."
        };
        MessageBox.Show(janela, mensagem, "MarketFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
```

### Passo 4 — Adicionar os 2 Novos Controles em `Views/FormLogin.cs` pelo Designer (`Shift+F7`)

Antes de alterar o código de `FormLogin.cs`, abra `Views/FormLogin.cs` no **Designer (`Shift+F7`)** e adicione os dois controles abaixo de `btnEntrar`:

| Controle | `(Name)` | Propriedades no `F4` | Evento (`⚡`) |
| --- | --- | --- | --- |
| `Button` | `btnTestarConexao` | `Location = 222; 157`; `Size = 218; 34`; `Text = Testar conexão`; `TabIndex = 5`; ao lado de `btnEntrar` | `Click` → `btnTestarConexao_Click` |
| `Label` | `lblStatusConexao` | `Location = 24; 208`; `Text = Aguardando teste de conexão.`; `AutoSize = False`; `Size = 416; 62`; `TabIndex = 6` | *(nenhum)* |
| `FormLogin` | *(o próprio Form)* | Clique na área cinza do formulário → aba `⚡` | `Shown` → `FormLogin_Shown` |

### Arquivo 4: `Views/FormLogin.cs` (Etapa da Aula 13 — Mantendo o Construtor Vazio para o Designer!)

> [!IMPORTANT]
> **Regra de ouro do Designer no VS 2022:** sempre mantenha o construtor sem parâmetros `public FormLogin() => InitializeComponent();`! O Designer usa o construtor vazio para desenhar a tela, enquanto o aplicativo em execução usa o construtor com dependências (`: this()`).

```csharp
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Views.Helpers;
using MySqlConnector;

namespace MarketFlowApp.Views;

public partial class FormLogin : FormBase
{
    private readonly MySqlDataSource _banco = null!;

    public FormLogin() => InitializeComponent();

    public FormLogin(MySqlDataSource banco) : this()
    {
        _banco = banco;
    }

    private async void FormLogin_Shown(object? sender, EventArgs e) => await TestarConexaoAsync();

    private async void btnTestarConexao_Click(object? sender, EventArgs e) => await TestarConexaoAsync();

    private Task TestarConexaoAsync() => ExecutorSeguroUi.ExecutarAsync(this, async () =>
    {
        lblStatusConexao.Text = "Testando conexão…";
        try
        {
            // Para o teste A13.04, descomente temporariamente a linha abaixo e arraste a janela durante 2s:
            // await Task.Delay(2000);
            await BancoDados.TestarConexaoAsync(_banco);
            lblStatusConexao.Text = "Conectado ao MySQL.";
        }
        catch (MySqlException ex)
        {
            lblStatusConexao.Text = BancoDados.Diagnosticar(ex);
        }
    });

    private void btnEntrar_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtUsuario.Text) || txtSenha.TextLength == 0)
        {
            MessageBox.Show(this, "Preencha o usuário e a senha.", "MarketFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        MessageBox.Show(this, "Campos validados. A autenticação real entra na Aula 14.", "MarketFlow");
    }
}
```

### Arquivo 5: `Program.cs` (Criando e Descartando o Pool com `using`)

```csharp
using MarketFlowApp.Infrastructure;
using MarketFlowApp.Views;

namespace MarketFlowApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            using var banco = BancoDados.Criar();
            Application.Run(new FormLogin(banco));
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "MarketFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
```

---

## 4. Roteiro de Testes Obrigatórios (`A13.01`–`A13.05`)

1. **Conexão OK (`F5`):** com o MySQL verde no XAMPP, ao abrir `FormLogin`, o evento `Shown` executa automaticamente e exibe **`Conectado ao MySQL.`**.
2. **Responsividade (`A13.04`):** descomente `await Task.Delay(2000);`, rode com `F5`, clique em **Testar conexão** e confirme que a janela não congela e volta a habilitar ao final. **Remova o `Task.Delay` depois do teste!**
3. **MySQL desligado (`A13.05`):** clique em **Stop** no MySQL do XAMPP, clique em **Testar conexão** e comprove a mensagem amigável orientando iniciar o XAMPP (sem vazar senha/stacktrace!). Ligue o MySQL novamente e confirme a recuperação.
4. **Falha de arquivo ausente e precedência de `MARKETFLOW_DB` (`A13.02`):** feche o aplicativo, renomeie temporariamente `appsettings.local.json` no projeto e use **Compilar → Limpar Solução** para remover a cópia anterior da saída. Execute sem `MARKETFLOW_DB` para ver o aviso. Restaure o JSON, defina `MARKETFLOW_DB` com outra porta e inicie pelo mesmo terminal para confirmar a precedência. Ao terminar, remova a variável de teste.

---

## 5. Erros Comuns no Visual Studio 2022 (❌ Errado vs ✅ Certo)

| Erro / Sintoma | Causa provável | Como resolver |
| --- | --- | --- |
| **"Copie appsettings.example.json..." mesmo com o arquivo criado** | `appsettings.local.json` ficou com *Copiar para Diretório de Saída = Não copiar*. | Selecione o arquivo → `F4` → **Copiar se for mais novo** e compile (`Ctrl+Shift+B`). |
| **`Access denied for user 'marketflow_app'`** | Senha diferente do script `000` ou host `'127.0.0.1'` não autorizado. | Confira a porta, o usuário e se a senha do JSON corresponde à senha da conta técnica. Como administrador do banco, corrija a senha das entradas `marketflow_app` para `localhost` e `127.0.0.1` com `ALTER USER` se precisar. `CREATE USER IF NOT EXISTS` preserva a senha de uma conta já criada. |
| **Designer não abre após criar `FormLogin(MySqlDataSource)`** | Apagou o construtor sem parâmetros `public FormLogin()`. | Mantenha **sempre** o construtor vazio chamando `InitializeComponent()`. |

Registre todas as evidências da [Aula 13 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-13) usando o [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md).

[Anterior: Aula 12 — Banco MySQL no XAMPP](12-Criando-Banco-Dados-MySQL.md) · [Próxima: Aula 14 — Autenticação segura](14-Autenticacao-Segura.md) · [Índice](README.md)
