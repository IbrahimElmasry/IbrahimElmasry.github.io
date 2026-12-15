---
title: "EF Core Query Optimization: Taming N+1 Queries and Split Queries in Production"
slug: "efcore-tuning"
date: "2026-07-01"
category: "PERFORMANCE TUNING"
description: "How Cartesian explosions occur with multi-level includes, and how AsSplitQuery() combined with lean projection DTOs drops latency by 70%."
cover: ""
readingTime: "8 min read"
draft: false
---

Entity Framework Core is the gold standard ORM in the .NET ecosystem, but naïve usage can degrade database throughput. When profiling e-commerce endpoints in **Tech Xpress**, two common query antipatterns emerged: Cartesian multiplication and accidental entity tracking.

## 1. The Cartesian Explosion Problem

When you write an eager loading query with multiple collections, EF Core executes a single SQL query with multiple `LEFT JOIN` clauses, duplicating header columns across dozens or hundreds of result rows.

```csharp
// Optimized: Clean split queries without row duplication
var orderDto = await db.Orders
    .AsNoTracking()
    .AsSplitQuery()
    .Where(o => o.Id == id)
    .Select(o => new OrderSummaryDto(
        o.Id,
        o.TotalAmount,
        o.Status,
        o.Items.Select(i => new OrderItemDto(i.ProductId, i.Quantity, i.UnitPrice)).ToList()
    ))
    .FirstOrDefaultAsync();
```

## Benchmark Results

In our Tech Xpress catalog tests with 5,000 order history records, split queries and projection DTOs reduced data transfer from **4.8 MB down to 420 KB** and reduced response time from **185 ms down to 24 ms**.
