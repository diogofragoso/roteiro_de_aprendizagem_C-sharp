# Integração MySQL/MariaDB pelo XAMPP

A integração faz parte da trilha principal. Comece pela [Aula 12](12-Criando-Banco-Dados-MySQL.md) para instalar o esquema e siga a [Aula 13](13-Conectando-Banco-Dados.md) para configurar a conexão no aplicativo.

| Passo | Onde fazer | Resultado esperado |
| --- | --- | --- |
| Iniciar MySQL e Apache | Painel do XAMPP | Porta de MySQL disponível e phpMyAdmin acessível |
| Aplicar [000 e 001](database) | Aba SQL ou Importar do phpMyAdmin, com conta administrativa | Banco `marketflow_db`, conta técnica `marketflow_app` e tabela `usuario` |
| Copiar o [modelo JSON](src/MarketFlowApp/appsettings.example.json) | `src/MarketFlowApp/appsettings.local.json` | Senha local e porta corretas |
| Testar a conexão | Botão **Testar conexão** do login | Mensagem de conexão bem-sucedida |
| Criar o administrador | Abra o aplicativo normalmente, Aula 14 | Com a tabela vazia, a tela oferece a criação da primeira conta e inicia a sessão |
| Aplicar [002](database/002-produtos-estoque.sql) e [003](database/003-vendas.sql) | Aulas 16 e 21 | Estoque, movimentos, vendas e itens disponíveis |

`MARKETFLOW_DB` tem precedência sobre o arquivo local. Se o XAMPP usar outra porta, mude `Port` na configuração ativa. Se o teste de conexão passar, mas o login ou o caixa retornar erro 1146, confirme a presença da tabela da etapa. Consulte [Validação Manual](VALIDACAO-MANUAL.md) para ensaios de rollback e concorrência.
