USE marketflow_db;

CREATE TABLE produto (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(30) NOT NULL UNIQUE CHECK (CHAR_LENGTH(TRIM(codigo)) >= 1),
    nome VARCHAR(120) NOT NULL CHECK (CHAR_LENGTH(TRIM(nome)) >= 2),
    preco DECIMAL(10,2) NOT NULL CHECK (preco > 0),
    estoque INT NOT NULL DEFAULT 0 CHECK (estoque >= 0),
    ativo BOOLEAN NOT NULL DEFAULT TRUE CHECK (ativo IN (0, 1))
) ENGINE=InnoDB;

CREATE TABLE movimento_estoque (
    id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    produto_id INT NOT NULL,
    usuario_id INT NOT NULL,
    quantidade INT NOT NULL,
    motivo VARCHAR(20) NOT NULL,
    criado_em DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    CHECK ((motivo = 'Reposicao' AND quantidade > 0) OR (motivo = 'Venda' AND quantidade < 0)),
    FOREIGN KEY (produto_id) REFERENCES produto(id),
    FOREIGN KEY (usuario_id) REFERENCES usuario(id)
) ENGINE=InnoDB;
