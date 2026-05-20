-- Optional sample seed data. Run after schema.sql.
-- Demo password is "P@ssword1" (hashed with PBKDF2-SHA256 below).
-- For real use, register through the WCF service so hashing/salt are produced
-- correctly. The hash below is only meaningful when paired with this salt.

INSERT INTO Users (Username, PasswordHash, PasswordSalt, Email, CreatedAt) VALUES
    ('demo', '$replace-with-real-hash$', '$replace-with-real-salt$', 'demo@example.com', '2026-01-01T00:00:00Z');

INSERT INTO Balances (UserId, CurrencyCode, Amount) VALUES
    (1, 'PLN', 10000.00),
    (1, 'USD', 0.00),
    (1, 'EUR', 0.00);
