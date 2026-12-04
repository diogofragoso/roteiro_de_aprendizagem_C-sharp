# Aula 12 — Banco de Dados MySQL/MariaDB no XAMPP, Integridade e Tabela de Usuários

**Duração:** 3h30. **Pré-requisito:** [Aula 11](11-Criando-Interface-Login.md) e XAMPP instalado no Windows. **Entrega:** banco `marketflow_db` e conta técnica `marketflow_app` criados, tabela `usuario` aplicada com todas as restrições (`PRIMARY KEY`, `AUTO_INCREMENT`, `UNIQUE`, `NOT NULL`, `CHECK`) e transações (`START TRANSACTION`/`ROLLBACK`/`COMMIT`) comprovadas em tabela temporária, mantendo a tabela real vazia e sem senhas em texto puro (`A12.01`–`A12.05`).

| Bloco | Minutos | Atividade |
| --- | ---: | --- |
| Retomada | 15 | Diferenciar memória RAM volátil da persistência em disco no banco relacional |
| Explicação | 30 | Tabelas, `InnoDB`, `utf8mb4_bin`, restrições de integridade e transações |
| Construção | 60 | Iniciar XAMPP/phpMyAdmin e executar os scripts `000` e `001` |
| Intervalo | 15 | Pausa |
| Prática | 60 | Executar o laboratório de violação de restrições e `ROLLBACK`/`COMMIT` |
| Entrega | 30 | Entregar dicionário de dados, diferenciar conta do MySQL e perfil do MarketFlow |

---

## 1. Por Que Banco Relacional + Restrições? (Defesa em Profundidade)

Até a Aula 11, todos os dados viviam apenas na **memória RAM**: ao fechar o aplicativo, tudo desaparecia. Com o **MySQL/MariaDB rodando localmente pelo XAMPP**, gravamos registros em disco em tabelas estruturadas e garantimos integridade mesmo quando vários usuários operam o sistema ao mesmo tempo.

- **Validação no C#:** dá feedback imediato e amigável na tela do Windows Forms.
- **Restrições no Banco (`PRIMARY KEY`, `NOT NULL`, `UNIQUE`, `CHECK`):** são a barreira definitiva de integridade — mesmo se duas janelas tentarem gravar o mesmo login no mesmo milissegundo, o motor **InnoDB** recusa fisicamente a duplicidade!

> [!NOTE]
> **Por que o XAMPP mostra "MySQL" se o servidor interno é MariaDB?**
> O XAMPP para Windows distribui **MariaDB** (derivado 100% compatível com o protocolo MySQL). A biblioteca `MySqlConnector` que instalaremos na Aula 13 conversa nativamente com ambos.

---

## 2. Preparando o XAMPP e o phpMyAdmin (`A12.01`)

1. Abra o **XAMPP Control Panel** no Menu Iniciar do Windows.
2. Clique em **Start** no módulo **MySQL** (guarda os dados do MarketFlow) e em **Start** no módulo **Apache** (serve a página web do **phpMyAdmin**).
   - **Atenção:** o seu aplicativo C# conversa diretamente com a porta TCP do **MySQL** (padrão **`3306`**). Ele **não** precisa do Apache nem de PHP para rodar — usamos o Apache apenas para administrar o banco visualmente no navegador.
3. Observe a coluna **Port(s)** do **MySQL** no painel do XAMPP e anote o número (normalmente `3306`; se sua máquina usar outra porta, como `3307`, anote-a porque a usaremos na Aula 13!).
4. Clique em **Admin** ao lado de **MySQL** (ou abra `http://localhost/phpmyadmin/` no navegador).

---

## 3. Script `000-setup-banco-usuario.sql` — Banco Isolado e Menor Privilégio

Na aba **SQL** do phpMyAdmin (como administrador local `root`), execute os comandos abaixo **substituindo `TROQUE_ESTA_SENHA`** por uma senha local forte escolhida pela sua dupla (e anote-a fora do código e fora do Git!):

```sql
-- Execute como administrador do banco. Troque o marcador antes de executar.
-- utf8mb4 aceita Unicode, e a collation binária distingue maiúsculas e minúsculas nas comparações exatas.
CREATE DATABASE IF NOT EXISTS marketflow_db CHARACTER SET utf8mb4 COLLATE utf8mb4_bin;

-- A conta técnica do aplicativo tem permissões de leitura, inclusão e alteração de dados.
CREATE USER IF NOT EXISTS 'marketflow_app'@'127.0.0.1' IDENTIFIED BY 'TROQUE_ESTA_SENHA';
GRANT SELECT, INSERT, UPDATE ON marketflow_db.* TO 'marketflow_app'@'127.0.0.1';

-- O MySQL identifica contas pelo par usuário e host. Este cadastro atende conexões feitas por localhost.
CREATE USER IF NOT EXISTS 'marketflow_app'@'localhost' IDENTIFIED BY 'TROQUE_ESTA_SENHA';
GRANT SELECT, INSERT, UPDATE ON marketflow_db.* TO 'marketflow_app'@'localhost';
```

### Por Que Cada Linha Foi Escrita Assim?
- **`CHARACTER SET utf8mb4`:** suporta todos os acentos do português (`ç`, `ã`, `é`) sem corromper textos.
- **`COLLATE utf8mb4_bin`:** por padrão no MySQL/MariaDB, comparações ignoram maiúsculas/minúsculas (`'Admin' = 'admin'` seria verdadeiro!), o que enfraqueceria nossa regra `CHECK (username = LOWER(username))`. A collation binária faz o banco diferenciar `'Admin'` de `'admin'`, blindando a unicidade!
- **Por que criar `marketflow_app` em vez de conectar como `root`?** **Princípio do menor privilégio:** o aplicativo recebe apenas `SELECT, INSERT, UPDATE` (sem `DELETE` nem `DROP TABLE`!). Criamos as entradas para `'127.0.0.1'` e `'localhost'` para evitar erro `1045 (Access denied)` independentemente da configuração de rede do XAMPP.

---

## 4. Script `001-usuarios.sql` Dissecado Linha por Linha (`A12.02`)

Com o banco `marketflow_db` criado, abra a aba **SQL** (ou **Importar** usando [database/001-usuarios.sql](database/001-usuarios.sql)) e execute **uma única vez**:

```sql
USE marketflow_db;

-- O banco gera o ID, exige um nome de usuário único em minúsculas e restringe os perfis aceitos.
-- A coluna senha_hash guarda o valor produzido pela biblioteca de autenticação.
CREATE TABLE usuario (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE CHECK (username = LOWER(username)),
    senha_hash TEXT NOT NULL,
    perfil VARCHAR(20) NOT NULL CHECK (perfil IN ('Administrador', 'Caixa'))
) ENGINE=InnoDB;
```

| Cláusula SQL | O que faz exatamente? | Por que usamos assim no MarketFlow? |
| --- | --- | --- |
| `id INT NOT NULL AUTO_INCREMENT PRIMARY KEY` | Chave Primária (`PK`) numérica automática. | Identidade única e imutável de cada conta de funcionário. |
| `username VARCHAR(50) NOT NULL UNIQUE` | Login obrigatório de até 50 caracteres, **sem repetição**. | Casa com `MaxLength = 50` do `txtUsuario` (Aula 11) e impede logins duplicados. |
| `CHECK (username = LOWER(username))` | Aceita apenas login todo em letras minúsculas. | Graças à collation `utf8mb4_bin`, impede cadastrar `'Admin'` e `'admin'` como contas separadas. |
| `senha_hash TEXT NOT NULL` | Armazena o **hash criptográfico** gerado pelo C# (Aula 14). | **Jamais** gravamos senha em texto puro no banco! |
| `perfil VARCHAR(20) NOT NULL CHECK (perfil IN (...))` | Aceita exclusivamente `'Administrador'` ou `'Caixa'`. | Casa 100% com o `enum PerfilUsuario` que criaremos na Aula 14. |
| `ENGINE=InnoDB` | Motor transacional padrão. | Garante suporte real a Chaves Estrangeiras (`FOREIGN KEY`) e `COMMIT`/`ROLLBACK`. |

### Conferindo a Tabela Criada
Execute estas consultas na aba **SQL** do phpMyAdmin:

```sql
USE marketflow_db;
SELECT VERSION(), DATABASE();
SHOW CREATE TABLE usuario;
SELECT id, username, perfil FROM usuario;
```

**Resultado esperado:** a tabela existe com todas as restrições listadas e `SELECT id, username, perfil FROM usuario;` devolve **0 linhas** (o primeiro administrador será criado com hash real pela aplicação na Aula 14).

---

## 5. Laboratório Controlado: Violação de Restrições e Transações (`A12.03` e `A12.04`)

Para testar todas as restrições sem sujar a tabela real `usuario`, usamos uma **tabela temporária** (`CREATE TEMPORARY TABLE`), que desaparece automaticamente ao encerrar a sessão SQL.

> [!IMPORTANT]
> **Regra fundamental do phpMyAdmin:** cada clique no botão **Executar** do phpMyAdmin abre uma nova requisição HTTP/conexão. Por isso, envie o bloco inteiro (da criação temporária até o `SELECT`/`DROP`) **no mesmo envio**!

### Experimento #1 — Inserção Válida em Tabela Temporária
```sql
USE marketflow_db;
CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
INSERT INTO laboratorio_usuario (username, senha_hash, perfil)
VALUES ('aluno.1', 'valor-ficticio-de-laboratorio', 'Caixa');
SELECT id, username, perfil FROM laboratorio_usuario;
DROP TEMPORARY TABLE laboratorio_usuario;
```

### Experimento #2 — Provocar Cada Restrição

Envie um teste de cada vez, desde o `USE` até o `INSERT` da mesma letra. Se estiver usando um terminal SQL que mantém a sessão aberta, execute `DROP TEMPORARY TABLE IF EXISTS laboratorio_usuario;` após cada tentativa para liberar a tabela antes do próximo teste.
```sql
-- Teste A: Violação de CHECK (maiúsculas) -> deve FALHAR!
USE marketflow_db;
CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
INSERT INTO laboratorio_usuario (username, senha_hash, perfil)
VALUES ('ALUNO', 'valor-ficticio', 'Caixa');

-- Teste B: Violação de CHECK (perfil inválido) -> deve FALHAR!
USE marketflow_db;
CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
INSERT INTO laboratorio_usuario (username, senha_hash, perfil)
VALUES ('aluno', 'valor-ficticio', 'Gerente');

-- Teste C: Violação de UNIQUE (login duplicado) -> deve FALHAR com erro 1062!
USE marketflow_db;
CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
INSERT INTO laboratorio_usuario (username, senha_hash, perfil)
VALUES ('aluno', 'valor-ficticio', 'Caixa'),
       ('aluno', 'outro-valor', 'Caixa');

-- Teste D: Violação de NOT NULL -> deve FALHAR!
USE marketflow_db;
CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
INSERT INTO laboratorio_usuario (username, senha_hash, perfil)
VALUES ('aluno', NULL, 'Caixa');
```

### Experimento #3 — Transações: `ROLLBACK` vs `COMMIT` (`A12.04`)
Envie todo o bloco abaixo de uma vez e observe que a primeira inserção desaparece enquanto a segunda permanece (e repare também no salto do `id` gerado!):

```sql
USE marketflow_db;
CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;

START TRANSACTION;
INSERT INTO laboratorio_usuario (username, senha_hash, perfil)
VALUES ('teste.desfeito', 'valor-ficticio', 'Caixa');
ROLLBACK;

START TRANSACTION;
INSERT INTO laboratorio_usuario (username, senha_hash, perfil)
VALUES ('teste.confirmado', 'valor-ficticio', 'Administrador');
COMMIT;

SELECT id, username, perfil FROM laboratorio_usuario;
DROP TEMPORARY TABLE laboratorio_usuario;
```

Ao final, rode `SELECT COUNT(*) FROM usuario;` e comprove que a tabela real continua com **0 registros**.

---

## 6. String de Conexão e Diferença Entre Conta do MySQL e Perfil do MarketFlow (`A12.05`)

Na Aula 13, o `MarketFlowApp` usará uma string de conexão no formato `Chave=Valor;`:

```text
Server=127.0.0.1;Port=3306;Database=marketflow_db;User ID=marketflow_app;Password=SUA_SENHA_LOCAL;SslMode=None;DateTimeKind=Utc;
```

| Parâmetro | Significado |
| --- | --- |
| `Server=127.0.0.1` | Endereço local (loopback) do computador onde o XAMPP está rodando. |
| `Port=3306` | Porta TCP exibida pelo módulo MySQL no XAMPP Control Panel. |
| `Database=marketflow_db` | Nome do banco criado no script `000`. |
| `User ID=marketflow_app` | **Conta técnica do banco** usada pelo aplicativo para conversar com o MySQL (diferente do login humano do funcionário!). |
| `SslMode=None` | Aceitável **apenas** em laboratório local `127.0.0.1`; em servidores remotos/nuvem, TLS validado é obrigatório! |
| `DateTimeKind=Utc` | Instrui o driver C# a marcar todas as datas lidas como UTC (essencial para o relatório da Aula 23). |

> [!CAUTION]
> **Segurança absoluta:** jamais salve sua senha real do MySQL dentro de arquivos `.cs`, em capturas de tela ou no GitHub.

---

## 7. Erros Comuns no XAMPP (❌ Errado vs ✅ Certo)

| Erro / Sintoma | Causa provável | Como resolver |
| --- | --- | --- |
| **phpMyAdmin não abre (`Não é possível acessar esse site`)** | Apenas o MySQL foi iniciado; faltou iniciar o **Apache**. | Clique em **Start** no **Apache** no XAMPP Control Panel. |
| **`Table 'laboratorio_usuario' doesn't exist` ao testar** | Enviou `CREATE TEMPORARY TABLE` em um clique e `INSERT` em outro. | Envie todos os comandos do ensaio **juntos** no mesmo bloco SQL. |
| **Login `'ALUNO'` em maiúsculas foi aceito** | Banco criado com collation padrão (`utf8mb4_general_ci`) em vez de `utf8mb4_bin`. | Recrie `marketflow_db` exatamente com `COLLATE utf8mb4_bin`. |

---

## 8. Roteiro de Entrega (`A12.01`–`A12.05`)

Registre preparação, esperado e observado no [Caderno de Evidências](CADERNO-DE-EVIDENCIAS.md) seguindo os critérios da [Aula 12 no Caderno de Atividades](ATIVIDADES-POR-CONCEITO.md#aula-12) (dicionário de dados de `usuario`, resultados das 4 violações, prova de `ROLLBACK`/`COMMIT` e diferenciação entre conta técnica `marketflow_app` e perfil `Caixa`/`Administrador`).

[Anterior: Aula 11 — Interface de login](11-Criando-Interface-Login.md) · [Próxima: Aula 13 — Conexão assíncrona](13-Conectando-Banco-Dados.md) · [Índice](README.md)
