USE marketflow_db;

-- Os produtos começam com estoque zero. Reponha pelo menu administrativo.
-- Em nova execução, os códigos já cadastrados mantêm os dados existentes.
INSERT INTO produto (codigo, nome, preco)
VALUES ('A01', 'Arroz 1 kg', 6.90), ('B02', 'Feijão 1 kg', 8.50), ('C03', 'Café 500 g', 19.90)
ON DUPLICATE KEY UPDATE codigo = produto.codigo;
