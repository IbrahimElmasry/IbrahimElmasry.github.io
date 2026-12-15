---
title: "Clean Architecture in .NET 8: Practical Separation vs Over-Engineering"
slug: "clean-architecture"
date: "2026-05-01"
category: "SYSTEM DESIGN"
description: "How to apply Uncle Bob's Clean Architecture and CQRS without drowning in boilerplate interfaces and redundant mapping layers."
cover: ""
readingTime: "7 min read"
draft: false
---

Clean Architecture is frequently celebrated, yet frequently misunderstood. Developers often create 15 separate projects with redundant DTO-to-Domain-to-ViewModel mappers for a straightforward CRUD feature. Here is how I structure clean, pragmatic solutions.

## The Four Core Tiers

1. **Core / Domain:** Entities, Value Objects, and Domain Exceptions. Zero dependencies on ASP.NET Core, EF Core, or third-party packages.
2. **Application:** Commands, Queries, Validators, and Interfaces. This layer declares *what* needs to happen using MediatR and FluentValidation.
3. **Infrastructure:** Implementations of persistence, external payment gateways (Stripe), email providers, and system clock.
4. **API / Presentation:** Controllers or Minimal API endpoints that map incoming HTTP requests into Application commands.

## The Vertical Slice Compromise

Instead of spreading a single feature across 6 folders, group features into cohesive vertical slices within Application:

```text
Features/
└── Invoices/
    ├── CreateInvoiceCommand.cs
    ├── CreateInvoiceValidator.cs
    ├── CreateInvoiceHandler.cs
    └── InvoiceCreatedEvent.cs
```

This allows rapid navigation, isolated unit testing, and confidence that modifications to invoice creation cannot unintentionally alter user authentication logic.
