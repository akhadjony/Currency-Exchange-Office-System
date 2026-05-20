-- Currency Exchange Office - SQLite schema
-- Mirrors the EF Core model used by the WCF service. EF will run the
-- equivalent of this on first start via Database.EnsureCreated(), so this
-- file is included primarily for documentation / manual provisioning.

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Users (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    Username      TEXT    NOT NULL UNIQUE,
    PasswordHash  TEXT    NOT NULL,
    PasswordSalt  TEXT    NOT NULL,
    Email         TEXT    NOT NULL,
    CreatedAt     TEXT    NOT NULL
);

CREATE TABLE IF NOT EXISTS Balances (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId        INTEGER NOT NULL,
    CurrencyCode  TEXT    NOT NULL,
    Amount        REAL    NOT NULL DEFAULT 0,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    UNIQUE (UserId, CurrencyCode)
);

CREATE TABLE IF NOT EXISTS Transactions (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId          INTEGER NOT NULL,
    Type            INTEGER NOT NULL, -- 0 = TopUp, 1 = Buy, 2 = Sell
    SourceCurrency  TEXT    NOT NULL,
    TargetCurrency  TEXT    NOT NULL,
    SourceAmount    REAL    NOT NULL,
    TargetAmount    REAL    NOT NULL,
    RateApplied     REAL    NOT NULL,
    ExecutedAt      TEXT    NOT NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS Sessions (
    Token       TEXT PRIMARY KEY,
    UserId      INTEGER NOT NULL,
    CreatedAt   TEXT NOT NULL,
    ExpiresAt   TEXT NOT NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS IX_Transactions_UserId_ExecutedAt
    ON Transactions(UserId, ExecutedAt DESC);

CREATE INDEX IF NOT EXISTS IX_Balances_UserId
    ON Balances(UserId);

CREATE INDEX IF NOT EXISTS IX_Sessions_UserId
    ON Sessions(UserId);
