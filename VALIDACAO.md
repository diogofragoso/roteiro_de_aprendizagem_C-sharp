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
