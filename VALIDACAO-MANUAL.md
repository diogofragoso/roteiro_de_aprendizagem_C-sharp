# Validação manual em dupla

Use um banco local descartável. Importe os scripts 000 a 003, prepare um administrador e crie duas contas de caixa. Em cada ensaio, uma pessoa opera e a outra anota o estado inicial, a ação e o observado. Inverta os papéis.

| Caso | Ação | Resultado esperado |
| --- | --- | --- |
| Designer | Abra cada um dos seis formulários com Shift+F7 e confira os controles em F4 | Controles selecionáveis, valores e eventos visíveis |
| Primeiro acesso | Com a tabela usuario vazia, abra o aplicativo normalmente. Tente senhas diferentes, depois confirme uma senha válida e crie o administrador. Saia e abra novamente. | A divergência é recusada. O primeiro cadastro abre o menu administrativo. A segunda abertura mostra Entrar sem confirmação. |
| Login e diagnóstico | Pare MySQL e clique em Testar conexão. Reinicie, teste senha incorreta e depois a correta | Erro orienta conferir XAMPP e porta. Só a conta válida abre a janela do perfil |
| Troca de conta | Entre e saia de cada perfil | Login reaparece e o próximo perfil recebe sua própria sessão |
| Produtos | Inclua, duplique o código, edite e inative | Duplicata é recusada com mensagem clara. Edição preserva saldo. Inativação conserva histórico |
| Reposição | Reponha 10 e 3 unidades partindo de zero | Saldo 13 e dois movimentos com o administrador responsável |
| Caixa | Adicione o mesmo produto duas vezes, remova e descarte | Uma linha por produto e saldo inalterado até a venda |
| Dinheiro e PIX | Finalize uma venda em dinheiro com troco e outra com PIX exato | Recibos didáticos coerentes, movimento negativo e histórico preservado |
| Concorrência | Prepare o mesmo produto com saldo 1 nos dois caixas e confirme em sequência rápida | Uma confirmação, uma recusa e saldo zero |
| Reconexão | Pare MySQL antes de finalizar, tente fechar, religue e clique em Retomar tentativa | Edição e fechamento ficam bloqueados até haver resposta definitiva |
| Resposta perdida | Em cópia de laboratório, lance um erro uma vez após o retorno do serviço e antes de limpar a venda. Retome | Mesmo ID de venda, baixa única. Registre o caso como simulação |
| Relatório | Consulte dia local com vendas e um dia vazio. Confira com [18-fronteiras.sql](database/laboratorio/18-fronteiras.sql) | Contagem e soma corretas. A primeira hora do dia seguinte pertence a outro período |
| Publicação | Rode o executável da pasta publicada com configuração local na máquina | Login e venda funcionam fora da IDE. A pasta de entrega inclui o modelo e nenhum segredo |

## Rollback de venda após escrita

Use um banco novo com as tabelas criadas, sem usuários. Como administrador do banco, crie o gatilho de laboratório abaixo na aba SQL. Ele rejeita somente o movimento de saída do produto de teste. O INSERT do cabeçalho, o INSERT do item e o UPDATE de estoque já ocorreram na transação nesse ponto.

```sql
USE marketflow_db;
DELIMITER //
CREATE TRIGGER laboratorio_bloquear_movimento_venda
BEFORE INSERT ON movimento_estoque FOR EACH ROW
BEGIN
    IF NEW.motivo = 'Venda' AND EXISTS (
        SELECT 1 FROM produto WHERE id = NEW.produto_id AND codigo = 'MF-ROLLBACK'
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Falha de laboratório no movimento de venda';
    END IF;
END//
DELIMITER ;
```

Com `MARKETFLOW_DB` direcionada ao banco descartável, execute `dotnet run --project tests/MarketFlowApp.Verificacoes -- --integracao --rollback-venda`. A primeira verificação de venda deve observar zero cabeçalhos, itens e saídas, e saldo 1 no produto de teste. A suíte continua verificando vendas normais em outro produto. Se preferir observar pelo depurador, acompanhe o erro 1644 após `RegistrarMovimentoAsync` e consulte as tabelas depois do retorno. Ao terminar, remova o gatilho do banco descartável:

```sql
USE marketflow_db;
DROP TRIGGER laboratorio_bloquear_movimento_venda;
```

## Diagnóstico para apresentar na entrega

Registre a versão, o ambiente, as entradas e o resultado em [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md). Marque como pendente qualquer etapa sem execução. A suíte com Fakes, a suíte real e a inspeção do Designer produzem evidências diferentes.
