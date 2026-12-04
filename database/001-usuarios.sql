USE marketflow_db;

-- O banco gera o ID, exige um nome de usuário único em minúsculas e restringe os perfis aceitos.
-- A coluna senha_hash guarda o valor produzido pela biblioteca de autenticação.
CREATE TABLE usuario (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE CHECK (username = LOWER(username)),
    senha_hash TEXT NOT NULL,
    perfil VARCHAR(20) NOT NULL CHECK (perfil IN ('Administrador', 'Caixa'))
) ENGINE=InnoDB;
