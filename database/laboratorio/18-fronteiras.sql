USE marketflow_db;

-- Dia local 15/06/2026 em São Paulo (UTC-03:00).
CREATE TEMPORARY TABLE laboratorio_venda (
    id INT PRIMARY KEY,
    criado_em DATETIME(6) NOT NULL,
    total DECIMAL(12,2) NOT NULL
);

INSERT INTO laboratorio_venda VALUES
    (1, '2026-06-15 02:59:59.999999', 7.00),
    (2, '2026-06-15 03:00:00.000000', 60.30),
    (3, '2026-06-16 02:59:59.999999', 8.50),
    (4, '2026-06-16 03:00:00.000000', 40.00);

SELECT id, criado_em, total FROM laboratorio_venda
WHERE criado_em >= '2026-06-15 03:00:00' AND criado_em < '2026-06-16 03:00:00'
ORDER BY criado_em;
-- Esperado: ids 2 e 3, total 68,80.
DROP TEMPORARY TABLE laboratorio_venda;
