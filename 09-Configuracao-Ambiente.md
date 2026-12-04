# Aula 09 — Ambiente, Solução e Primeiro Windows Forms no Visual Studio 2022

**Duração:** 3h30. **Pré-requisito:** [Aula 08](08-Arquitetura-e-Padroes.md). **Entrega:** solução `MarketFlow` e projeto Windows Forms `MarketFlowApp` organizados em 5 pastas, com `FormLogin` abrindo, fechando e compilando sem erros no Visual Studio 2022 (`A09.01`–`A09.05`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Comparar aplicativo de console e aplicativo visual Windows Forms (WFA) |
| Explicação | 30 | IDE, SDK, Runtime, `.sln`, `.csproj`, `partial class`, `InitializeComponent` e `Program.cs` |
| Construção | 60 | Conferir Visual Studio 2022, criar `MarketFlow` / `MarketFlowApp` e ler os 5 arquivos gerados |
| Intervalo | 15 | Pausa |
| Prática | 60 | Criar as 5 pastas, renomear/mover `FormLogin`, alinhar namespaces e depurar o construtor |
| Entrega | 30 | Compilar (`Ctrl+Shift+B`), executar (`F5`), gerar cópia limpa e registrar ambiente |

---

## 1. Entendendo as Peças do Ambiente (IDE vs SDK vs Runtime) (`A09.01`)

Antes de criar o projeto visual, entenda exatamente o que cada componente instalado no Windows faz:

| Componente | O que faz? | Por que precisa estar instalado? |
| --- | --- | --- |
| **Visual Studio 2022 (IDE)** | Editor, Designer visual de telas, Gerenciador de Soluções e Depurador. | É onde você projeta formulários, escreve C# e investiga erros. |
| **.NET SDK** | Compilador e ferramentas CLI (`dotnet build`, `dotnet run`). | Instalar apenas o Runtime permite *executar* programas prontos, mas **não** permite criar nem compilar projetos novos. |
| **.NET Runtime** | Motor que executa o aplicativo compilado no Windows. | Já vem incluído dentro do SDK na máquina de desenvolvimento. |
| **Workload Desktop .NET** | Pacote de ferramentas no Visual Studio Installer para Windows Forms e WPF. | Sem essa carga marcada, o modelo *Aplicativo do Windows Forms* nem aparece na tela de Novo Projeto! |

### Conferindo o Ambiente no Laboratório
1. Abra o **Visual Studio Installer** → localize **Visual Studio Community 2022** → **Modificar** → confirme que **Desenvolvimento para desktop com .NET** está marcada.
2. Abra o **Visual Studio 2022**, clique em **Ajuda → Sobre o Microsoft Visual Studio** e anote a versão instalada.
3. No menu superior do VS 2022, abra **Exibir → Terminal** (`Ctrl+'`) e execute:
   ```powershell
   dotnet --list-sdks
   ```
   Confirme que existe o SDK **.NET 8** instalado (ex.: `8.0.100` ou superior compatível com o Visual Studio 2022) e registre a saída no caderno.

> [!NOTE]
> A partir da Aula 12, usaremos [MySQL/MariaDB pelo XAMPP](INTEGRACAO-MYSQL-XAMPP.md). Nesta etapa, confirme Visual Studio 2022 17.8 ou superior, a carga Desenvolvimento para desktop com .NET e o SDK .NET 8.

---

## 2. Criando a Solução `MarketFlow` e o Projeto `MarketFlowApp` (`A09.02`)

Use uma pasta de trabalho nova para a sua construção. Mantenha a apostila e o projeto pronto em pastas separadas. Ao final deste passo, a raiz do estudante deve conter `MarketFlow.sln` e `src/MarketFlowApp/MarketFlowApp.csproj`. Essa estrutura é usada nos comandos das próximas aulas.

1. No **Visual Studio 2022**, clique em **Criar um novo projeto** e escolha **Solução em branco**. Nomeie a solução `MarketFlow` e escolha a pasta pai da sua área de trabalho. Confirme onde ficou `MarketFlow.sln`.
2. Crie a pasta `src` ao lado de `MarketFlow.sln`. No Gerenciador de Soluções, clique com o botão direito na solução → **Adicionar → Novo Projeto**.
3. Escolha **Aplicativo do Windows Forms**, com filtro **C#**. Em **Local**, escolha a pasta `src` e dê ao projeto o nome `MarketFlowApp`. Selecione **.NET 8.0** e clique em **Criar**.
4. Confirme o caminho `src/MarketFlowApp/MarketFlowApp.csproj`. Crie um arquivo `global.json` ao lado de `MarketFlow.sln` (seguindo o modelo [global.json](global.json)) para fixar o SDK na faixa `.NET 8.0`, e adicione também um `.gitignore` na raiz da solução antes da Aula 13:

```json
{
  "sdk": {
    "version": "8.0.100",
    "rollForward": "latestFeature",
    "allowPrerelease": false
  }
}
```

```gitignore
bin/
obj/
.vs/
artifacts/
publish/
appsettings.local.json
*.user
*.suo
```

![Exemplo de criação de projeto no Visual Studio 2022](assets/vs2022_new_project_1791481163568.jpg)

5. Pressione **`Ctrl+Shift+B`** (Compilar) e **`F5`** (Executar): uma janela vazia chamada `Form1` abrirá no Windows. Feche-a pelo `X`.

---

## 3. Dissecando os 5 Arquivos Essenciais do Projeto Windows Forms

![Exemplo do Designer Windows Forms no Visual Studio 2022](assets/vs2022_winforms_designer_1791481183125.jpg)

### As 3 janelas essenciais do VS 2022 para WFA
- **Gerenciador de Soluções (`Ctrl+Alt+L`):** pastas, arquivos `.cs` e **Dependências**.
- **Caixa de Ferramentas (`Ctrl+Alt+X`):** controles visuais (`Label`, `TextBox`, `Button`, `DataGridView`, etc.) que você arrasta para o Designer.
- **Janela de Propriedades (`F4`):** aparência, `(Name)`, `Text` e aba de Eventos (ícone de raio ⚡) do controle selecionado.

### Veja por dentro cada um dos 5 arquivos (após organizar nas 5 pastas!)

#### Arquivo 1: `MarketFlowApp.csproj` (clique duplo no nome do projeto para abrir)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <!-- WinExe: abre apenas a janela gráfica, sem abrir tela preta de console atrás -->
    <OutputType>WinExe</OutputType>
    <!-- -windows: habilita APIs nativas do Windows para formulários -->
    <TargetFramework>net8.0-windows</TargetFramework>
    <!-- Ativa a biblioteca System.Windows.Forms -->
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
```

#### Arquivo 2: `Program.cs` (Ponto de Entrada da Aplicação)

```csharp
using MarketFlowApp.Views; // Enxerga FormLogin que mora na pasta Views!

namespace MarketFlowApp;

internal static class Program
{
    // [STAThread] é obrigatório pelo Windows para gerenciar janelas, mouse e área de transferência:
    [STAThread]
    static void Main()
    {
        // Ajusta fontes modernas e escala de tela (DPI) do Windows:
        ApplicationConfiguration.Initialize();

        // Abre a janela inicial e mantém o aplicativo vivo ouvindo eventos até ela fechar:
        Application.Run(new FormLogin());
    }
}
```

#### Arquivo 3: `Views/FormBase.cs` (Herança Visual Compartilhada por Todas as Telas)

Para aplicar na prática a **Herança de POO** (Aula 07) dentro do Windows Forms, criamos `FormBase` herdando de `Form`. Todas as 6 telas do MarketFlow herdarão de `FormBase` para nascerem automaticamente com a mesma fonte (`Segoe UI, 10`), centralizadas na tela (`CenterScreen`) e com fundo claro padronizado:

```csharp
namespace MarketFlowApp.Views;

public class FormBase : Form
{
    public FormBase()
    {
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = SystemColors.Window;
        Text = "MarketFlow";
    }
}
```

#### Arquivos 4 e 5: Como `partial class` Une `Views/FormLogin.cs` e `Views/FormLogin.Designer.cs`!

Por que um único formulário tem **dois arquivos**? Porque a palavra-chave **`partial`** permite dividir **uma mesma classe** em dois arquivos que o compilador junta automaticamente na hora de compilar:

```csharp
// Arquivo 4: Views/FormLogin.cs (código escrito POR VOCÊ!)
namespace MarketFlowApp.Views;

public partial class FormLogin : FormBase // Herda de FormBase (que herda de Form)!
{
    public FormLogin()
    {
        // Chama o método gerado automaticamente no arquivo .Designer.cs:
        InitializeComponent();
    }
}
```

```csharp
// Arquivo 5: Views/FormLogin.Designer.cs (gerenciado automaticamente pelo Designer visual!)
namespace MarketFlowApp.Views; // <-- TEM QUE SER IDÊNTICO ao namespace de FormLogin.cs!

partial class FormLogin
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null)) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(420, 300);
        Text = "FormLogin";
    }
}
```

> [!WARNING]
> **Armadilha clássica no Visual Studio 2022 (`CS0103`):** se você arrastar `FormLogin.cs` para a pasta `Views` e mudar o `namespace` para `MarketFlowApp.Views` apenas em `FormLogin.cs` (esquecendo `FormLogin.Designer.cs`), o compilador achará que são **duas classes diferentes** e `InitializeComponent()` ficará sublinhado de vermelho!

---

## 4. Roteiro de Construção Guiada no VS 2022 (`A09.03`–`A09.05`)

1. **Criar as 5 pastas arquiteturais (e subpastas organizacionais):** clique direito em `MarketFlowApp` → **Adicionar → Nova Pasta** criando:
   `Models` (e dentro dela `Dtos` e `Pagamentos`), `Services`, `Repositories`, `Infrastructure` e `Views` (e dentro dela `Helpers`).
2. **Criar `Views/FormBase.cs`:** clique direito em `Views` → **Adicionar → Classe...** (`Shift+Alt+C`), nomeie `FormBase.cs` e digite o código da classe base acima.
3. **Renomear e mover `Form1.cs`:**
   - Clique direito em `Form1.cs` → **Renomear (`F2`)** → digite **`FormLogin.cs`** → confirme **Sim** para renomear todas as referências.
   - Arraste `FormLogin.cs` para dentro da pasta **`Views`** (`FormLogin.Designer.cs` vai junto automaticamente).
   - Em `Views/FormLogin.cs`, troque `: Form` por `: FormBase`.
4. **Conferir os dois namespaces + `Program.cs`:**
   - Abra `Views/FormLogin.cs` (`F7`) e confirme `namespace MarketFlowApp.Views;`.
   - Expanda a setinha de `FormLogin.cs` no Gerenciador de Soluções, abra **`FormLogin.Designer.cs`** e confirme o **mesmo** `namespace MarketFlowApp.Views;`.
   - Confirme que a classe, o construtor e a outra parte gerada se chamam `FormLogin`. Se a classe ainda se chamar `Form1`, use **Renomear símbolo** (`Ctrl+R`, `Ctrl+R`) no nome da classe. Abra `Program.cs`, adicione `using MarketFlowApp.Views;` no topo e confirme `Application.Run(new FormLogin());`.
5. **Compilar antes de abrir o Designer e depurar o construtor (`A09.04`):**
   - Pressione **`Ctrl+Shift+B`** (zero erros — **obrigatório** sempre que criar ou alterar `FormBase` para que o Designer do Visual Studio 2022 carregue a classe base!).
   - Abra `Views/FormLogin.cs` no Designer (`Shift+F7`) e observe que a fonte `Segoe UI 10` e `CenterScreen` já aparecem herdadas!
   - Em `Views/FormLogin.cs` (`F7`), coloque um **Breakpoint (`F9`)** na linha `InitializeComponent();`, execute com **`F5`**, avance com **`F10`** e depois **`F5`** para abrir a janela; feche-a pelo `X` comprovando encerramento limpo.
6. **Cópia limpa de entrega (`A09.05`):**
   - Com o Visual Studio 2022 fechado, ao fazer backup ou entregar código-fonte, **nunca** envie as pastas `bin`, `obj` e `.vs` (arquivos temporários de compilação).

---

## 5. Erros Comuns no Visual Studio 2022 (❌ Errado vs ✅ Certo)

| Erro / Sintoma | Causa provável | Como resolver |
| --- | --- | --- |
| **`CS0103`: `InitializeComponent` não existe** | `FormLogin.cs` e `FormLogin.Designer.cs` ficaram com `namespace` diferentes! | Deixe exatamente `namespace MarketFlowApp.Views` em **ambos** os arquivos. |
| **`CS0246`: `FormLogin` não encontrado** | Faltou `using MarketFlowApp.Views;` em `Program.cs`. | Adicione `using MarketFlowApp.Views;` no topo de `Program.cs`. |
| **O arquivo abre em código em vez do desenho** | Abriu com `F7` ou clicou direto no `.Designer.cs`. | Clique direito em `FormLogin.cs` → **Exibir Designer (`Shift+F7`)**. |

[Anterior: Aula 08](08-Arquitetura-e-Padroes.md) · [Próxima: Aula 10 — Componentes do Windows Forms na prática](10-Componentes-Windows-Forms.md) · [Índice](README.md)

## Atividades por conceito

Realize as atividades da [aula 09 no caderno complementar](ATIVIDADES-POR-CONCEITO.md#aula-09). Cada conceito tem enunciado e critério de aceite. Reúna as evidências em uma entrega por aula, usando os IDs no [caderno de evidências](CADERNO-DE-EVIDENCIAS.md). Essas tarefas integram a prática e a verificação já previstas no encontro.
