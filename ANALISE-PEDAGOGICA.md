# Análise pedagógica da trilha MarketFlow

A sequência de 25 aulas e 87h30 mantém prática guiada, exercício autônomo e evidências por conceito. As Aulas 01–07 partem de console e chegam a encapsulamento, composição, herança e polimorfismo. As Aulas 08–11 reaplicam esses conceitos na arquitetura e no Designer. As Aulas 12–25 constroem a aplicação com MySQL/MariaDB local.

| Ponto de atenção | Intervenção | Evidência |
| --- | --- | --- |
| O estudante confunde instância e referência | Pedir desenho de memória e depurar dois objetos | A04 e A06 |
| Validações espalhadas entre eventos | Alterar um dado no depurador e observar a recusa de `Produto.AtualizarCadastro` | A05 e A16 |
| Arquitetura parece abstrata | Trocar o repositório real por Fake pelo mesmo contrato | A08, A16 e A25 |
| Designer e code-behind perdem o vínculo | Conferir namespace, `partial`, `InitializeComponent` e o evento no F4 | A09–A11 |
| Senha técnica confundida com senha de usuário | Conferir conexão, preparação, login e sessão em quatro etapas | A12–A15 |
| Duas conexões leem o mesmo estoque | Desenhar os bloqueios e ensaiar a última unidade em dupla | A19 e A21 |
| Resultado incerto é tratado como cancelamento | Retomar a mesma operação, conferir contagens e preservar o carrinho | A22 |
| Horário local impede o dia final inteiro | Testar começo, último microssegundo e início do próximo dia | A23 |
| Compilar é confundido com integrar | Registrar resultados separados para Fakes, banco e fluxo visual | A25 |

Dê devolutiva individual por atividade e proponha um caso de recuperação quando a evidência estiver parcial. Em cada marco do [plano de aulas](PLANO-DE-AULAS.md), peça que cada integrante explique uma decisão e reproduza um caso de erro. Os [pontos de recuperação](ensino/README.md) ajudam a retomar um projeto local quando o estudante acumulou bloqueios.
