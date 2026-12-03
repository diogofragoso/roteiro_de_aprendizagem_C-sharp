USE marketflow_db;

-- Execute este bloco inteiro no phpMyAdmin. Deve retornar uma linha.
CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
INSERT INTO laboratorio_usuario(username, senha_hash, perfil)
VALUES ('aluno.1', 'valor-ficticio-de-laboratorio', 'Caixa');
SELECT id, username, perfil FROM laboratorio_usuario;
DROP TEMPORARY TABLE laboratorio_usuario;

-- Experimente um bloco inválido por vez. Para cada novo envio, inclua a criação.
-- CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
-- INSERT INTO laboratorio_usuario(username, senha_hash, perfil)
-- VALUES ('ALUNO', 'valor-ficticio', 'Caixa'); -- CHECK de normalização

-- CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
-- INSERT INTO laboratorio_usuario(username, senha_hash, perfil)
-- VALUES ('aluno', 'valor-ficticio', 'Gerente'); -- CHECK de perfil

-- CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
-- INSERT INTO laboratorio_usuario(username, senha_hash, perfil)
-- VALUES ('aluno', 'valor-ficticio', 'Caixa'), ('aluno', 'outro-valor', 'Caixa'); -- UNIQUE

-- CREATE TEMPORARY TABLE laboratorio_usuario LIKE usuario;
-- INSERT INTO laboratorio_usuario(username, senha_hash, perfil)
-- VALUES ('aluno', NULL, 'Caixa'); -- NOT NULL
