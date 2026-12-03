param([string]$Dotnet = 'dotnet', [switch]$SomenteDocumentacao, [string]$Referencia = '')
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
Set-Location $repo
$falhas = New-Object 'System.Collections.Generic.List[string]'
$atividades = [IO.File]::ReadAllText((Join-Path $repo 'ATIVIDADES-POR-CONCEITO.md'))
$ids = @([regex]::Matches($atividades, '(?m)^\| (A\d{2}\.\d{2}) \|') | ForEach-Object { $_.Groups[1].Value })
if (($ids | Select-Object -Unique).Count -ne $ids.Count) { $falhas.Add('IDs duplicados') }
foreach ($n in 1..25) {
    $num = '{0:D2}' -f $n
    if (-not ($ids | Where-Object { $_.StartsWith("A$num.") })) { $falhas.Add("Aula $num sem atividades") }
    if (-not $atividades.Contains('id="aula-' + $num + '"')) { $falhas.Add("Ancora ausente $num") }
    $capitulo = @(Get-ChildItem -File -Filter "$num-*.md")
    if ($capitulo.Count -ne 1) { $falhas.Add("Quantidade de capitulos $num invalida"); continue }
    $texto = [IO.File]::ReadAllText($capitulo[0].FullName)
    $tempos = [regex]::Matches($texto, '(?m)^\| [^|\r\n]+ \| (\d+) \|')
    $soma = ($tempos | ForEach-Object { [int]$_.Groups[1].Value } | Measure-Object -Sum).Sum
    if ($soma -ne 210) { $falhas.Add("Aula $num soma $soma minutos") }
}
$documentos = @(Get-ChildItem -File -Filter '*.md') + @(Get-ChildItem ensino -Recurse -File -Filter '*.md') + @(Get-Item src/README.md)
foreach ($arquivo in $documentos) {
    $texto = [IO.File]::ReadAllText($arquivo.FullName)
    if ($texto -match '(?i)\b(net10\.0|Visual Studio 2026|VS 2026|Npgsql|PostgreSQL|SupermercadoApp|SUPERMERCADO_DB|Supermercado\.sln)\b') {
        $falhas.Add("Referencia a stack anterior: $($arquivo.Name)")
    }
    if ($texto.Contains([char]0xFFFD)) { $falhas.Add("UTF-8 invalido: $($arquivo.Name)") }
    if ([regex]::Matches($texto, '(?m)^```').Count % 2) { $falhas.Add("Bloco aberto: $($arquivo.Name)") }
    $colunas = 0
    foreach ($linha in $texto -split '\r?\n') {
        if ($linha.StartsWith('|')) {
            $quantidade = [regex]::Matches($linha, '(?<!\\)\|').Count
            if ($colunas -eq 0) { $colunas = $quantidade }
            elseif ($colunas -ne $quantidade) { $falhas.Add("Tabela inconsistente: $($arquivo.Name): $linha") }
        } else { $colunas = 0 }
    }
    foreach ($link in [regex]::Matches($texto, '\]\(([^)]+)\)')) {
        $destino = $link.Groups[1].Value
        if ($destino -match '^(https?://|#)') { continue }
        $partes = $destino -split '#', 2
        $local = Join-Path $arquivo.DirectoryName $partes[0]
        if (-not (Test-Path -LiteralPath $local)) { $falhas.Add("Link ausente: $($arquivo.Name): $destino"); continue }
        if ($partes.Count -eq 2 -and $partes[1] -match '^aula-\d{2}$') {
            if (-not [IO.File]::ReadAllText($local).Contains('id="' + $partes[1] + '"')) { $falhas.Add("Ancora ausente: $destino") }
        }
    }
}

# Os alunos copiam estes blocos antes de usar os scripts da referência.
$codigosPublicados = @(
    @{ Aula = '12-Criando-Banco-Dados-MySQL.md'; Tipo = 'sql'; Arquivo = 'database/000-setup-banco-usuario.sql' },
    @{ Aula = '12-Criando-Banco-Dados-MySQL.md'; Tipo = 'sql'; Arquivo = 'database/001-usuarios.sql' },
    @{ Aula = '13-Conectando-Banco-Dados.md'; Tipo = 'json'; Arquivo = 'src/MarketFlowApp/appsettings.example.json' },
    @{ Aula = '16-Modelo-de-Produtos.md'; Tipo = 'sql'; Arquivo = 'database/002-produtos-estoque.sql' },
    @{ Aula = '17-Consulta-de-Produtos.md'; Tipo = 'sql'; Arquivo = 'database/004-seed-laboratorio-opcional.sql' },
    @{ Aula = '21-Venda-com-Transacao.md'; Tipo = 'sql'; Arquivo = 'database/003-vendas.sql' }
)
function Normalizar-Bloco([string]$Texto) {
    return ($Texto -replace '\r\n?', [string][char]10).Trim()
}

$cerca = ([string][char]96) * 3
foreach ($codigo in $codigosPublicados) {
    $capitulo = [IO.File]::ReadAllText((Join-Path $repo $codigo.Aula))
    $modelo = Normalizar-Bloco ([IO.File]::ReadAllText((Join-Path $repo $codigo.Arquivo)))
    $padrao = '(?ms)^' + $cerca + $codigo.Tipo + '[ \t]*\r?\n(.*?)^' + $cerca + '[ \t]*(?=\r?$)'
    $blocos = [regex]::Matches($capitulo, $padrao) | ForEach-Object { Normalizar-Bloco $_.Groups[1].Value }
    if ($modelo -cnotin $blocos) { $falhas.Add("Bloco divergente em $($codigo.Aula): $($codigo.Arquivo)") }
}

if (!$Referencia) { $Referencia = Join-Path (Split-Path $repo -Parent) 'MarketFlow' }
if (Test-Path -LiteralPath (Join-Path $Referencia 'MarketFlow.sln')) {
    $origem = (Resolve-Path -LiteralPath $Referencia).Path
    $catalogo = @('MarketFlow.sln','global.json')
    foreach ($diretorio in @('src/MarketFlowApp','tests/MarketFlowApp.Verificacoes','database')) {
        $base = Join-Path $origem $diretorio
        $catalogo += @(Get-ChildItem -LiteralPath $base -File -Recurse |
            Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' -and $_.Name -ne 'appsettings.local.json' } |
            ForEach-Object { $_.FullName.Substring($origem.Length + 1) })
    }
    foreach ($relativo in $catalogo) {
        $local = Join-Path $repo $relativo
        $principal = Join-Path $origem $relativo
        if (!(Test-Path -LiteralPath $local) -or
            (Get-FileHash -LiteralPath $principal).Hash -ne (Get-FileHash -LiteralPath $local).Hash) {
            $falhas.Add("Referencia divergente: $relativo")
        }
    }
    Write-Output "Comparacao com MarketFlow: $($catalogo.Count) arquivos conferidos."
}
if ($falhas.Count) { throw ($falhas -join "`n") }
Write-Output "Documentacao: $($ids.Count) atividades unicas, 25 aulas, tempos, links e blocos conferidos."
if ($SomenteDocumentacao) { return }
$executavel = (Get-Command $Dotnet -ErrorAction Stop).Source
function Dotnet([string[]]$Argumentos) {
    & $executavel @Argumentos
    if ($LASTEXITCODE -ne 0) { throw "dotnet falhou ($LASTEXITCODE): $($Argumentos -join ' ')" }
}
$destino = 'artifacts/checkpoints-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
& (Join-Path $PSScriptRoot 'Gerar-Checkpoints.ps1') -Destino $destino
foreach ($n in 0..20) {
    $num = '{0:D2}' -f $n
    $projeto = "$destino/$num/MarketFlowApp.csproj"
    Dotnet @('build', $projeto, '-c', 'Release', '--nologo', '-m:1', '-v', 'quiet', '-warnaserror')
    if ($n -le 4) { Dotnet @('run','--project',$projeto,'-c','Release','--no-build','--','--verificar') }
}
Dotnet @('build','MarketFlow.sln','-c','Release','--nologo','-m:1','-warnaserror')
Dotnet @('run','--project','tests/MarketFlowApp.Verificacoes','-c','Release','--no-build')
Dotnet @('run','--project',"$destino/20/tests/MarketFlowApp.Verificacoes/MarketFlowApp.Verificacoes.csproj",'-c','Release')
$relatorio = "Data: $([DateTime]::UtcNow.ToString('u'))`nSDK: $(& $executavel --version)`nDocumentacao: $($ids.Count) atividades, 25 aulas.`n21 checkpoints compilados; consoles 00-04 executados.`nSolucao final e verificacoes com fakes executadas, incluindo checkpoint 20.`nIntegracao MariaDB, cliques e rede: nao executados por este script.`n"
[IO.File]::WriteAllText((Join-Path $repo "$destino/VALIDACAO.txt"), $relatorio, (New-Object Text.UTF8Encoding($false)))
Write-Output "Validacao concluida; relatorio em $destino/VALIDACAO.txt"
