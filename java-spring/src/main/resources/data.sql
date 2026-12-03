-- Sample data. The same data is seeded by the C# implementation.
-- A fully sold investment is one with no purchase lots left (investment 4).

INSERT INTO investment (id, user_id, name, symbol, asset_type) VALUES
    (1, 1, 'ACME Corp',                  'ACME', 'STOCK'),
    (2, 1, 'Contoso 5% Corporate Bond',  'CNTB', 'BOND'),
    (3, 1, 'Global Equity Index Fund',   'GEIF', 'MUTUAL_FUND'),
    (4, 1, 'Legacy Holdings Inc',        'LGCY', 'STOCK'),
    (5, 2, 'Initech Inc',                'INIT', 'STOCK'),
    (6, 2, 'Delisted Corp',              'DLST', 'STOCK');

INSERT INTO purchase (investment_id, shares, price_per_share, purchase_date) VALUES
    (1, 10,      100.00, DATE '2025-01-15'),
    (1,  5,      120.00, DATE '2026-03-01'),
    (2, 20,       98.50, DATE '2026-06-10'),
    (3, 12.3456,  45.10, DATE '2025-08-20'),
    (5,  8,       55.00, DATE '2026-01-10'),
    (6,  5,       10.00, DATE '2025-05-05');
