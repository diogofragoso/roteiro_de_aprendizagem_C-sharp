# Transição para o MarketFlow em .NET 8

Guarde uma cópia dos exercícios e dos dados existentes. Crie uma base local vazia seguindo a [Aula 12](12-Criando-Banco-Dados-MySQL.md). Os scripts 000 a 003 são scripts de criação. Uma migração de dados anteriores exige um plano de importação separado.

1. Organize a solução e o projeto de acordo com a [Aula 09](09-Configuracao-Ambiente.md). Abra com Visual Studio 2022 e .NET 8.
2. Preserve o layout do formulário de login e ajuste o par `FormLogin.cs` / `FormLogin.Designer.cs`. Confira `txtUsuario`, `txtSenha` e `btnEntrar`, além do namespace `MarketFlowApp.Views`.
3. Configure a conta técnica em `appsettings.local.json` ou `MARKETFLOW_DB`. Siga a [Aula 13](13-Conectando-Banco-Dados.md).
4. Reconstrua as contas de teste com a [Aula 14](14-Autenticacao-Segura.md) e acompanhe as demais aulas na ordem do [índice](README.md). Use [os checkpoints](ensino/README.md) quando precisar retomar uma fase.
5. Valide login, estoque, vendas e relatório usando [o roteiro manual](VALIDACAO-MANUAL.md).
