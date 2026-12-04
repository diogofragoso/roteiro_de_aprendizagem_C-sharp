-- Execute como administrador do banco. Troque o marcador antes de executar.
-- utf8mb4 aceita Unicode, e a collation binária distingue maiúsculas e minúsculas nas comparações exatas.
CREATE DATABASE IF NOT EXISTS marketflow_db CHARACTER SET utf8mb4 COLLATE utf8mb4_bin;

-- A conta técnica do aplicativo tem permissões de leitura, inclusão e alteração de dados.
CREATE USER IF NOT EXISTS 'marketflow_app'@'127.0.0.1' IDENTIFIED BY 'TROQUE_ESTA_SENHA';
GRANT SELECT, INSERT, UPDATE ON marketflow_db.* TO 'marketflow_app'@'127.0.0.1';

-- O MySQL identifica contas pelo par usuário e host. Este cadastro atende conexões feitas por localhost.
CREATE USER IF NOT EXISTS 'marketflow_app'@'localhost' IDENTIFIED BY 'TROQUE_ESTA_SENHA';
GRANT SELECT, INSERT, UPDATE ON marketflow_db.* TO 'marketflow_app'@'localhost';
