-- Execute como administrador do banco. Troque o marcador antes de executar.
CREATE DATABASE IF NOT EXISTS marketflow_db CHARACTER SET utf8mb4 COLLATE utf8mb4_bin;

CREATE USER IF NOT EXISTS 'marketflow_app'@'127.0.0.1' IDENTIFIED BY 'TROQUE_ESTA_SENHA';
GRANT SELECT, INSERT, UPDATE ON marketflow_db.* TO 'marketflow_app'@'127.0.0.1';

CREATE USER IF NOT EXISTS 'marketflow_app'@'localhost' IDENTIFIED BY 'TROQUE_ESTA_SENHA';
GRANT SELECT, INSERT, UPDATE ON marketflow_db.* TO 'marketflow_app'@'localhost';
