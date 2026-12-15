---
title: "Building DevERP: Designing an Offline-First Desktop ERP with SQLite WAL Mode"
slug: "deverp-wal"
date: "2026-08-01"
category: "ARCHITECTURE & DATABASE"
description: "Why we chose SQLite over cloud databases for software consultant cash flow tracking, and how PRAGMA journal_mode = WAL eliminates lock contention."
cover: ""
readingTime: "6 min read"
draft: false
---

Software consultants and freelance engineers frequently handle sensitive multi-currency bank wires, deliverables, and invoices across varying internet reliability. When engineering **DevERP PRO**, we chose an unapologetically offline-first philosophy: 100% data sovereignty, zero cloud database dependencies, and sub-millisecond local queries.

## The Problem with Traditional Desktop Database Locking

By default, SQLite uses a rollback journal for atomic commits. This operates by acquiring an exclusive lock on the database file whenever a write occurs. On a Windows desktop with active WPF UI data binding, running a background batch import or generating a 30-day runway cash flow report while simultaneously creating an invoice caused visible 200–500ms dispatcher stutters.

## The Solution: Write-Ahead Logging (WAL)

In WAL mode, changes are written to a separate `.db-wal` file rather than overwriting the original database file. Readers never wait for writers, and writers never wait for readers.

```csharp
// DevErpDbContext.cs - SQLite Initialization
protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    var connection = new SqliteConnection(connectionString);
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = @"
        PRAGMA journal_mode = WAL;
        PRAGMA synchronous = NORMAL;
        PRAGMA temp_store = MEMORY;
        PRAGMA mmap_size = 268435456;
    ";
    command.ExecuteNonQuery();
    optionsBuilder.UseSqlite(connection);
}
```

## Key Production Takeaways

- **Concurrent Read/Write:** Financial forecasting calculations run in the background without freezing user input in WPF.
- **Instant Crash Recovery:** If the desktop app terminates abruptly during a power outage, the uncommitted WAL transactions rollback cleanly on next launch.
- **Portability:** A complete encrypted snapshot of the user's business can be exported as a single file and restored anywhere in seconds.
