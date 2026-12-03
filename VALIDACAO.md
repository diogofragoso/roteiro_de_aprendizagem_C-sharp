# Validação do MarketFlow e da trilha

Data da revisão: 3 de dezembro de 2026. Ambiente de execução: Windows x64, SDK .NET 8.0.100, MariaDB 10.11.16 fornecido pelo XAMPP. A validação de banco usou uma instância isolada.

| Verificação | Resultado |
| --- | --- |
| Compilação da solução em Debug e Release | Zero avisos e zero erros |
| Console com Fakes e construção dos seis formulários | 11 verificações aprovadas |
| Scripts 000 a 004 | Aplicados no MariaDB |
| Integração de cadastro, reposição e sessão | Aprovada, incluindo concorrência na preparação do administrador e rollback de reposição |
| Integração de venda | Aprovada, incluindo mesmo Guid em duas chamadas, disputa por última unidade, snapshot e rollback depois de executar gravações |
| Consulta de relatório | Validada com fim exclusivo, DateTime UTC e faturamento |
| Trilha e referência | 25 aulas de 210 minutos, 136 IDs únicos, links locais e 61 arquivos idênticos entre os repositórios |
| Recuperação | 21 checkpoints compilados, consoles 00–04 executados e verificações finais aprovadas |
| Publicação win-x64 | Pasta autocontida gerada, com executável, runtime e modelo JSON |

Use [Validação Manual](VALIDACAO-MANUAL.md) para documentar abertura visual no Designer, uso das telas em dupla, reconexão real e teste em outra máquina com a pasta publicada. A construção dos seis formulários foi exercitada em execução automatizada.

## Reexecução a partir da apostila

A validação anterior comparava a referência com o projeto principal e compilava os checkpoints. Para verificar o caminho do estudante, a solução foi reconstruída em uma pasta temporária com os blocos Markdown e as alterações incrementais de cada aula. As partes `.Designer.cs` usadas nesse ensaio vieram dos formulários de referência, com os eventos da etapa. As tabelas do guia passaram a indicar a posição, as dimensões e os eventos dos controles.

| Ensaio | Resultado |
| --- | --- |
| Aulas 01–08 e 10 | Compilaram 25 exemplos de fundamentos e o mini-CRUD independente da Aula 10. O mini-CRUD já não depende do Designer para a versão escrita em código. |
| Aplicativo construído com a apostila | Compilaram 15 etapas, da solução vazia da Aula 09 à entrega da Aula 25. A Aula 09 incluiu a parte do Designer mostrada no guia. |
| Exercícios específicos | O Fake de produto da Aula 16 recusou entradas inválidas. O console da Aula 20 confirmou duas linhas e total 60,30. A suíte da Aula 25 passou 11 verificações offline. |
| SQL das aulas | Os cinco blocos de criação e carga foram aplicados na instância isolada do MariaDB 10.11.16. Os quatro casos de restrição retornaram os erros previstos. O ensaio de datas selecionou os IDs 2 e 3 e a transação temporária preservou apenas a linha confirmada. |
| Integração com o código reconstruído | Passaram a preparação concorrente do administrador, a reposição, a idempotência da venda, a disputa pela última unidade, o rollback após gravação e o relatório UTC. |
| Publicação da reconstrução | Foi gerada a pasta autocontida `win-x64`, com o executável, o runtime e o modelo JSON. Um arquivo local fictício foi usado para confirmar sua exclusão da saída. |
| Comparação dos repositórios | 62 arquivos de referência conferidos. O validador agora confere também os blocos SQL e JSON publicados nos capítulos. |

A validação do Designer interativo e o percurso visual fora da IDE ficam no [roteiro manual](VALIDACAO-MANUAL.md). A automação de ambiente não confirmou a janela do Designer nem o estado visual do executável publicado.
