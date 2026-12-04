USE marketflow_db;

-- O cabeçalho guarda o pagamento e o operador. A operação única impede duas vendas com o mesmo identificador.
-- O índice por data apoia as consultas de relatório por período.
CREATE TABLE venda (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    operacao CHAR(36) NOT NULL UNIQUE,
    usuario_id INT NOT NULL,
    forma_pagamento VARCHAR(20) NOT NULL,
    criado_em DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    total DECIMAL(12,2) NOT NULL CHECK (total > 0),
    recebido DECIMAL(12,2) NOT NULL,
    CHECK ((forma_pagamento = 'Dinheiro' AND recebido >= total)
        OR (forma_pagamento = 'PixSimulado' AND recebido = total)),
    FOREIGN KEY (usuario_id) REFERENCES usuario(id),
    INDEX ix_venda_criado_em (criado_em)
) ENGINE=InnoDB;

-- O nome e o preço unitário registram o estado do produto no momento da venda.
-- A chave composta permite uma linha por produto em cada venda.
CREATE TABLE venda_item (
    venda_id INT NOT NULL,
    produto_id INT NOT NULL,
    nome VARCHAR(120) NOT NULL,
    quantidade INT NOT NULL CHECK (quantidade > 0),
    preco_unitario DECIMAL(10,2) NOT NULL CHECK (preco_unitario > 0),
    PRIMARY KEY (venda_id, produto_id),
    FOREIGN KEY (venda_id) REFERENCES venda(id),
    FOREIGN KEY (produto_id) REFERENCES produto(id)
) ENGINE=InnoDB;
