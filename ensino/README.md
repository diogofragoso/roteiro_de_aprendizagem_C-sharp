# Apoio ao professor e pontos de recuperação

A [trilha](../README.md) tem 25 aulas no Visual Studio 2022, com sessões de 3h30. Use o [Caderno de Atividades](../ATIVIDADES-POR-CONCEITO.md) e o [plano de aulas](../PLANO-DE-AULAS.md) para registrar evidência individual por atividade. Peça ao estudante que explique uma validação e reproduza a correção no depurador.

## Checkpoints

Na raiz da apostila, use PowerShell e o SDK .NET 8:

```powershell
powershell -ExecutionPolicy Bypass -File tools/Gerar-Checkpoints.ps1
powershell -ExecutionPolicy Bypass -File tools/Validar-Material.ps1
```

Abra o projeto `MarketFlowApp.csproj` da etapa em `artifacts/checkpoints`. O gerador preserva as pastas existentes. Use `-Destino artifacts/outro-nome` para gerar uma nova série.

| Checkpoint | Aulas e prática |
| --- | --- |
| 00 a 04 | Console, lógica, POO e injeção manual das Aulas 01–08 |
| 05 a 06 | Ambiente e Designer do login das Aulas 09–11 |
| 07 a 08 | Banco local e diagnóstico das Aulas 12–13 |
| 09 a 10 | Autenticação e sessão nas Aulas 14–15 |
| 11 a 14 | Domínio, consulta, escrita e reposição nas Aulas 16–19 |
| 15 a 17 | Carrinho, persistência e finalização nas Aulas 20–22 |
| 18 a 20 | Relatório, usuários e verificações nas Aulas 23–25 |

A partir do checkpoint 11, os projetos de recuperação trazem o núcleo de referência e liberam controles e scripts ao longo das aulas. Use o objetivo da aula como recorte para a reconstrução do estudante. Durante o desenvolvimento, preserve uma cópia de cada entrega antes de usar um checkpoint.

## Preparação da turma

- Antes da Aula 09, confirme o SDK .NET 8, a carga de desktop e o Designer.
- Antes da Aula 12, teste XAMPP e phpMyAdmin em cada computador e reserve uma instância local de laboratório por dupla.
- Para preparar um caixa antes da Aula 24, execute `dotnet run --project src/MarketFlowApp -- --preparar-caixa` a partir da referência. Entre como administrador, crie a conta com perfil Caixa e remova o argumento ao voltar ao fluxo comum.
- Na Aula 21, prepare um produto de estoque 1 e aplique o caso de rollback da [validação manual](../VALIDACAO-MANUAL.md) em um banco descartável.
- Na Aula 25, peça para os integrantes alternarem os perfis, registrar resultados executados e explicar uma transação.

O [código docente](../src/README.md) é a referência para os nomes de arquivos, controles e métodos. O validador confere os links, os tempos, os IDs, a compilação dos checkpoints e as verificações com Fakes. A execução no banco e a inspeção visual têm roteiro próprio.
