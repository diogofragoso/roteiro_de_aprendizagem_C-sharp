param([string]$Destino = 'artifacts/checkpoints')
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$saida = [IO.Path]::GetFullPath((Join-Path $repo $Destino))
$permitido = [IO.Path]::GetFullPath((Join-Path $repo 'artifacts')) + [IO.Path]::DirectorySeparatorChar
if (-not $saida.StartsWith($permitido, [StringComparison]::OrdinalIgnoreCase)) { throw 'Destino deve ficar dentro de artifacts.' }
if (Test-Path -LiteralPath $saida) { throw 'Destino ja existe. Escolha outra pasta para preservar trabalhos anteriores.' }
$utf8 = New-Object Text.UTF8Encoding($false)
function Escrever([string]$relativo, [string]$texto) {
    $arquivo = Join-Path $script:etapa $relativo
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($arquivo)) | Out-Null
    [IO.File]::WriteAllText($arquivo, $texto.Replace("`r`n", "`n").TrimEnd() + "`n", $utf8)
}
$console = @{}
$console[0] = 'Console.WriteLine("Laboratorio pronto. Entrada: valores; processamento: regras; saida: mensagens.");'
$console[1] = @'
using System.Globalization;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
string nome = "Arroz", codigo = "000123"; char setor = 'A';
int quantidade = 3; long contador = 7891020304050L; double peso = 5.45;
decimal preco = 5.50m; bool ativo = true;
const decimal TAXA_SIMULADA = 0.10m;
Console.WriteLine($"{nome} {codigo} {setor} {contador} {peso} {ativo}");
decimal subtotal = quantidade * preco;
Console.WriteLine($"Subtotal {subtotal:C}; taxa {subtotal*TAXA_SIMULADA:C}; total {subtotal*(1+TAXA_SIMULADA):C}");
int convertido = int.Parse("3");
Console.WriteLine((convertido * decimal.Parse("5.50", CultureInfo.InvariantCulture)).ToString("C"));
foreach (decimal compra in new[] { 199.99m, 200m, 499.99m, 500m })
{
    decimal desconto;
    if (compra >= 500) desconto = 50;
    else if (compra >= 200) desconto = 15;
    else desconto = 0;
    Console.WriteLine($"Compra {compra:C}, desconto {desconto:C}");
}
quantidade = 0;
if (quantidade <= 0) Console.WriteLine("Compra recusada");
foreach (int metodo in new[] { 1, 2, 3, 9 })
    switch (metodo)
    {
        case 1: Console.WriteLine("Dinheiro simulado"); break;
        case 2: Console.WriteLine("Cartao simulado"); break;
        case 3: Console.WriteLine("Pix simulado"); break;
        default: Console.WriteLine("Opcao invalida"); break;
    }
for (int via = 1; via <= 3; via++) Console.WriteLine($"Via {via}");
bool estavel = false; int tentativas = 0;
while (!estavel && tentativas < 5) { tentativas++; Console.WriteLine($"Tentativa {tentativas}"); }
foreach (string produto in new[] { "Arroz", "Feijao", "Macarrao", "Molho" }) Console.WriteLine(produto);
if (subtotal != 16.50m || tentativas != 5 || codigo != "000123") throw new Exception("Falha no checkpoint 01");
'@
$console[2] = @'
using System.Globalization;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
if (args.Contains("--verificar"))
{
    var leitor = new StringReader("Arroz\nabc\n0\n-1\n3\nabc\n0\n5,50\n");
    Console.SetIn(leitor);
}
Console.Write("Produto: "); string nome = Console.ReadLine() ?? "";
int quantidade;
string? entrada;
do
{
    Console.Write("Quantidade positiva: "); entrada = Console.ReadLine();
    if (entrada is null) { Console.WriteLine("Entrada encerrada."); return; }
} while (!int.TryParse(entrada, out quantidade) || quantidade <= 0);
decimal preco;
do
{
    Console.Write("Preco positivo: "); entrada = Console.ReadLine();
    if (entrada is null) { Console.WriteLine("Entrada encerrada."); return; }
} while (!decimal.TryParse(entrada, out preco) || preco <= 0);
decimal total = quantidade * preco; // Coloque breakpoint nesta linha.
Console.WriteLine($"{nome}: {quantidade} x {preco:C} = {total:C}");
if (args.Contains("--verificar") && total != 16.50m) throw new Exception("Falha na leitura validada");
int estoque = 3;
while (estoque > 0) { estoque--; Console.WriteLine($"Estoque: {estoque}"); }
Console.WriteLine("Estoque vazio");
'@
$console[3] = @'
var arroz = new Produto { Nome = "Arroz", Preco = 25.90m };
var feijao = new Produto { Nome = "Feijao", Preco = 8.50m };
var itens = new List<ItemDeCompra> { new() { Produto = arroz, Quantidade = 2 }, new() { Produto = feijao, Quantidade = 1 } };
decimal total = 0; foreach (var item in itens) total += item.Subtotal;
if (total != 60.30m) throw new Exception("Subtotal incorreto");
feijao.Preco = 9;
if (arroz.Preco != 25.90m) throw new Exception("Objetos deveriam ser independentes");
var usuario = new Usuario(); usuario.Renomear("operador");
try { usuario.Renomear(""); throw new Exception("Nome vazio aceito"); }
catch (ArgumentException) { Console.WriteLine(usuario.Username); }
new Cliente { Nome = "Cliente ficticio", Pontos = 2 }.Exibir();
new Funcionario { Nome = "Funcionario ficticio", Salario = 1000 }.Exibir();
foreach (IPagamento pagamento in new IPagamento[] { new Dinheiro(), new Cartao() }) pagamento.Processar(total);
Console.WriteLine($"Total: {total}");
'@
$console[4] = @'
IConsultaProdutos repositorio = new ProdutosEmMemoria();
var servico = new ConsultaProdutosService(repositorio);
Console.WriteLine(servico.Executar()[0].Nome);
var alternativo = new ConsultaProdutosService(new ProdutosPromocionais());
if (alternativo.Executar()[0].Nome != "Cafe") throw new Exception("Dependencia nao foi substituida");
try { servico.ValidarPreco(-1); throw new Exception("Preco invalido aceito"); }
catch (ArgumentException erro) { Console.WriteLine(erro.Message); }
'@

$app = Join-Path $repo 'src/MarketFlowApp'
function Fonte([string]$relativo) {
    [IO.File]::ReadAllText((Join-Path $app $relativo)).Replace([string][char]13, '')
}
function Copiar([string]$relativo) {
    Escrever $relativo (Fonte $relativo)
}
function Copiar-Pasta([string]$origem, [string]$destino) {
    foreach ($arquivo in Get-ChildItem -LiteralPath $origem -File -Recurse) {
        $relativo = $arquivo.FullName.Substring($origem.Length + 1)
        if ($relativo -notmatch '(^|[\\/])(bin|obj)([\\/]|$)' -and $arquivo.Name -ne 'appsettings.local.json') {
            Escrever (Join-Path $destino $relativo) ([IO.File]::ReadAllText($arquivo.FullName))
        }
    }
}
function Escrever-Sql([string]$arquivo) {
    Escrever "database/$arquivo" ([IO.File]::ReadAllText((Join-Path $repo "database/$arquivo")))
}
function Limitar-Tela([string]$nome, [string[]]$ocultos, [switch]$somenteSair) {
    $arq = "Views/$nome.Designer.cs"
    $designer = Fonte $arq
    if ($nome -eq 'FormLogin') {
        $ocultos += 'pnlConfirmacao'
        $designer = $designer.Replace('ClientSize = new Size(464, 356)', 'ClientSize = new Size(464, 288)')
        $designer = $designer.Replace('new Point(24, 225)', 'new Point(24, 157)')
        $designer = $designer.Replace('new Point(222, 225)', 'new Point(222, 157)')
        $designer = $designer.Replace('new Point(24, 276)', 'new Point(24, 208)')
        $designer = $designer.Replace('btnEntrar.TabIndex = 5;', 'btnEntrar.TabIndex = 4;')
        $designer = $designer.Replace('btnTestarConexao.TabIndex = 6;', 'btnTestarConexao.TabIndex = 5;')
        $designer = $designer.Replace('lblStatusConexao.TabIndex = 7;', 'lblStatusConexao.TabIndex = 6;')
    }
    foreach ($controle in $ocultos) {
        $linha = '        {0}.Name = "{0}";' -f $controle
        if (-not $designer.Contains($linha)) { throw "Controle ausente: $controle" }
        $designer = $designer.Replace($linha, $linha + [char]10 + "        $controle.Visible = false;")
    }
    if ($somenteSair) {
        $designer = [regex]::Replace($designer, '(?m)^.*\+= (?!btnSair_Click)\w+;\n', '')
        $designer = [regex]::Replace($designer, '(?m)^ *AcceptButton = .*;\n', '')
    }
    Escrever $arq $designer
}

for ($n = 0; $n -le 20; $n++) {
    $num = '{0:D2}' -f $n
    $script:etapa = Join-Path $saida $num
    Escrever 'global.json' ([IO.File]::ReadAllText((Join-Path $repo 'global.json')))
    if ($n -lt 5) {
        Escrever 'MarketFlowApp.csproj' @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
'@
    }
    if ($n -lt 5) {
        Escrever 'Program.cs' $console[$n]
        if ($n -ge 3) {
            Escrever 'Produto.cs' 'public class Produto { public string Nome { get; set; } = ""; public decimal Preco { get; set; } }'
            Escrever 'ItemDeCompra.cs' 'public class ItemDeCompra { public Produto Produto { get; set; } = new(); public int Quantidade { get; set; } public decimal Subtotal => Produto.Preco * Quantidade; }'
            Escrever 'Usuario.cs' @'
public class Usuario
{
    public string Username { get; private set; } = "";
    public void Renomear(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome obrigatorio");
        Username = nome.Trim();
    }
}
'@
            Escrever 'Pessoas.cs' @'
public class Pessoa { public string Nome { get; set; } = ""; public void Exibir() => Console.WriteLine(Nome); }
public class Cliente : Pessoa { public int Pontos { get; set; } }
public class Funcionario : Pessoa { public decimal Salario { get; set; } }
'@
            Escrever 'Pagamentos.cs' @'
public interface IPagamento { void Processar(decimal valor); }
public class Dinheiro : IPagamento { public void Processar(decimal valor) => Console.WriteLine($"Dinheiro simulado {valor}"); }
public class Cartao : IPagamento { public void Processar(decimal valor) => Console.WriteLine($"Cartao simulado {valor}"); }
'@
        }
        if ($n -eq 4) {
            Escrever 'IConsultaProdutos.cs' 'public interface IConsultaProdutos { IReadOnlyList<Produto> Listar(); }'
            Escrever 'ProdutosEmMemoria.cs' 'public class ProdutosEmMemoria : IConsultaProdutos { public IReadOnlyList<Produto> Listar() => new List<Produto> { new() { Nome = "Arroz", Preco = 25.90m } }; }'
            Escrever 'ProdutosPromocionais.cs' 'public class ProdutosPromocionais : IConsultaProdutos { public IReadOnlyList<Produto> Listar() => new List<Produto> { new() { Nome = "Cafe", Preco = 12.90m } }; }'
            Escrever 'ConsultaProdutosService.cs' @'
public class ConsultaProdutosService(IConsultaProdutos produtos)
{
    public IReadOnlyList<Produto> Executar() => produtos.Listar();
    public void ValidarPreco(decimal preco) { if (preco <= 0) throw new ArgumentException("Preco positivo obrigatorio"); }
}
'@
        }
    }

    if ($n -lt 5) { continue }
    $projeto = Fonte 'MarketFlowApp.csproj'
    if ($n -lt 8) {
        $projeto = [regex]::Replace($projeto, '(?m)^    <PackageReference[^\n]+\n', '')
    } elseif ($n -eq 8) {
        $projeto = [regex]::Replace($projeto, '(?m)^    <PackageReference Include="Microsoft.Extensions.Identity.Core"[^\n]+\n', '')
    }
    if ($n -eq 20) {
        $projeto = $projeto.Replace('</Project>', '  <ItemGroup><Compile Remove="tests/**/*.cs" /></ItemGroup>' + [char]10 + '</Project>')
    }
    Escrever 'MarketFlowApp.csproj' $projeto
    foreach ($pasta in @('Models','Services','Repositories','Infrastructure','Views')) {
        [void][IO.Directory]::CreateDirectory((Join-Path $script:etapa $pasta))
    }
    Copiar 'Views/FormBase.cs'
    if ($n -ge 7) {
        Escrever-Sql '000-setup-banco-usuario.sql'
        Escrever-Sql '001-usuarios.sql'
    }
    if ($n -lt 9) {
        if ($n -eq 8) {
            foreach ($arquivo in @('Infrastructure/ConfiguracaoBanco.cs','Infrastructure/BancoDados.cs',
                    'Views/Helpers/ExecutorSeguroUi.cs','appsettings.example.json')) {
                Copiar $arquivo
            }
            Limitar-Tela 'FormLogin' @()
            $capitulo = [IO.File]::ReadAllText((Join-Path $repo '13-Conectando-Banco-Dados.md'))
            $cerca = ([string][char]96) * 3
            $padrao = '(?ms)^### Arquivo 4: [^\r\n]*\r?\n.*?^' + $cerca + 'csharp\r?\n(.*?)^' + $cerca
            $trecho = [regex]::Match($capitulo, $padrao)
            if (!$trecho.Success) { throw 'Código de FormLogin da Aula 13 não encontrado.' }
            Escrever 'Views/FormLogin.cs' $trecho.Groups[1].Value
        } else {
            Limitar-Tela 'FormLogin' @('btnTestarConexao','lblStatusConexao')
            if ($n -eq 5) {
                Limitar-Tela 'FormLogin' @('lblUsuario','txtUsuario','lblSenha','txtSenha','btnEntrar',
                    'btnTestarConexao','lblStatusConexao')
            }
            Escrever 'Views/FormLogin.cs' @'
namespace MarketFlowApp.Views;

public partial class FormLogin : FormBase
{
    public FormLogin() => InitializeComponent();
    private void FormLogin_Shown(object? sender, EventArgs e) { }
    private void btnTestarConexao_Click(object? sender, EventArgs e) { }

    private void btnEntrar_Click(object? sender, EventArgs e)
    {
        string mensagem = string.IsNullOrWhiteSpace(txtUsuario.Text) || txtSenha.TextLength == 0
            ? "Preencha usuário e senha."
            : "Campos preenchidos. O login usa o banco a partir da Aula 14.";
        txtSenha.Clear();
        MessageBox.Show(this, mensagem, "MarketFlow");
    }
}
'@
        }
        $inicio = if ($n -eq 8) {
            'using var banco = MarketFlowApp.Infrastructure.BancoDados.Criar(); Application.Run(new FormLogin(banco));'
        } else {
            'Application.Run(new FormLogin());'
        }
        Escrever 'Program.cs' @"
using MarketFlowApp.Views;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            $inicio
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "MarketFlow");
        }
    }
}
"@
        continue
    }

    if ($n -le 10) {
        foreach ($arquivo in @('Infrastructure/ConfiguracaoBanco.cs','Infrastructure/BancoDados.cs',
                'Infrastructure/BloqueioNomeado.cs','Models/EntidadeBase.cs','Models/PerfilUsuario.cs',
                'Models/Usuario.cs','Models/Dtos/SessaoUsuario.cs','Services/AutorizacaoService.cs',
                'Services/AutenticacaoService.cs','Repositories/IUsuarioRepository.cs','Repositories/UsuarioRepository.cs',
                'appsettings.example.json','Views/Helpers/ExecutorSeguroUi.cs','Views/FormLogin.cs','Views/FormLogin.Designer.cs')) {
            Copiar $arquivo
        }
        if ($n -eq 10) {
            Limitar-Tela 'FormMenuAdmin' @('btnProdutos','btnUsuarios','btnRelatorio') -somenteSair
            Limitar-Tela 'FormCaixa' @('pnlEdicao','lblStatusOperacao','btnFinalizarVenda') -somenteSair
            foreach ($nome in @('FormMenuAdmin','FormCaixa')) {
                $perfil = if ($nome -eq 'FormMenuAdmin') { 'Administrador' } else { 'Caixa' }
                Escrever "Views/$nome.cs" @"
using MarketFlowApp.Models.Dtos;
using MarketFlowApp.Services;

namespace MarketFlowApp.Views;

public partial class $nome : FormBase
{
    public $nome() => InitializeComponent();

    public $nome(SessaoUsuario sessao) : this()
    {
        AutorizacaoService.Exigir${perfil}(sessao);
        Text = sessao.Username;
    }

    private void btnSair_Click(object? sender, EventArgs e) => Close();
}
"@
            }
            $rota = @'
                using Form janela = sessao.Perfil == PerfilUsuario.Administrador
                    ? new FormMenuAdmin(sessao)
                    : new FormCaixa(sessao);
                janela.ShowDialog();
'@
        } else {
            $rota = '                MessageBox.Show($"Sessão autenticada: {sessao.Username}.", "MarketFlow");'
        }
        $programa = Fonte 'Program.cs'
        $programa = [regex]::Replace($programa, '(?m)^.*(?:var produtos =|var produtoService =|var vendaService =).*\n', '')
        $programa = [regex]::Replace($programa, '(?ms)^ *if \(args.Contains\("--preparar-caixa"\)\).*?^ *}\n', '')
        $programa = [regex]::Replace($programa, '(?ms)^                using Form janela.*?janela\.ShowDialog\(\);', $rota.Replace('$', '$$'))
        Escrever 'Program.cs' $programa
        continue
    }

    foreach ($pasta in @('Models','Services','Repositories','Infrastructure','Views')) {
        Copiar-Pasta (Join-Path $app $pasta) $pasta
    }
    Copiar 'Program.cs'
    Copiar 'appsettings.example.json'
    Escrever-Sql '002-produtos-estoque.sql'
    if ($n -ge 12) { Escrever-Sql '004-seed-laboratorio-opcional.sql' }
    if ($n -ge 16) { Escrever-Sql '003-vendas.sql' }

    $ocultos = @()
    if ($n -lt 12) { $ocultos += 'btnProdutos' }
    if ($n -lt 18) { $ocultos += 'btnRelatorio' }
    if ($n -lt 19) { $ocultos += 'btnUsuarios' }
    if ($ocultos.Count) { Limitar-Tela 'FormMenuAdmin' $ocultos }

    $ocultos = @()
    if ($n -lt 13) {
        $ocultos += @('lblEdicao','lblCodigo','txtCodigo','lblNome','txtNome','lblPreco','numPreco',
            'btnNovo','btnEditar','btnSalvar','btnInativar')
    }
    if ($n -lt 14) { $ocultos += @('lblReposicao','numQtdReposicao','btnRepor') }
    if ($ocultos.Count) { Limitar-Tela 'FormProdutos' $ocultos }
    if ($n -lt 15) {
        Limitar-Tela 'FormCaixa' @('pnlEdicao','lblStatusOperacao','btnFinalizarVenda')
    } elseif ($n -lt 17) {
        Limitar-Tela 'FormCaixa' @('lblFormaPagamento','cmbFormaPagamento','lblValorRecebido',
            'numValorRecebido','lblTrocoPrevisto','btnFinalizarVenda')
    }

    if ($n -eq 20) {
        Copiar-Pasta (Join-Path $repo 'tests/MarketFlowApp.Verificacoes') 'tests/MarketFlowApp.Verificacoes'
        $relativo = 'tests/MarketFlowApp.Verificacoes/MarketFlowApp.Verificacoes.csproj'
        $teste = [IO.File]::ReadAllText((Join-Path $script:etapa $relativo))
        Escrever $relativo ($teste.Replace('../../src/MarketFlowApp/MarketFlowApp.csproj', '../../MarketFlowApp.csproj'))
    }
}

Write-Output "21 checkpoints gerados em $saida."
