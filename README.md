# ConcurrencyShowcase.API 🚀

[![.NET 10.0](https://img.shields.io/badge/.NET-10.0-blue.svg)](https://dotnet.microsoft.com/)
[![Docker](https://img.shields.io/badge/Docker-Enabled-blue.svg)](https://www.docker.com/)
[![Redis](https://img.shields.io/badge/Redis-Distributed_Lock-red.svg)](https://redis.io/)

A **High-Concurrency Flash Sale / Inventory Booking Showcase** with a classic e-commerce scenario ("inventory deduction" and "order creation"), this project demonstrates the architectural solution with modern asynchronous single-server locking, and **Redis Distributed Lock** solution.

This project implements two distinct architectural solutions within the `TicketsController` to demonstrate their outcomes:

| Implementation          | Keywords                          | Analogy                                                                                                                                                       | Throughput & Hardware Impact                                                                                                                             | Best Use Case                                                                                                      |
| :---------------------- | :-------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------ | :------------------------------------------------------------------------------------------------------------------------------------------------------- | :----------------------------------------------------------------------------------------------------------------- |
| **1. Async Local Lock** | `SemaphoreSlim` <br> `Task.Delay` | **The Buzzer Pager**: While waiting for the order to prepare, the customer steps aside. **The counter is freed** to serve the next person.                    | **Good**. Non-blocking, light on CPU resources. The server stays healthy. However, the lock state lives strictly within a single server's memory.        | **Single-Server Deployments**. This mechanism fails if traffic is load-balanced across multiple Docker containers. |
| **2. Distributed Lock** | `Redis` <br> `LockTakeAsync`      | **The Central Guard**: Before any branch store allows a customer to modify inventory, they must request a global key from the **Redis Central Headquarters**. | **Excellent**. Combines non-blocking asynchronous waiting with a centralized authority. Ensures perfect data consistency across multi-server topologies. | **Microservices / Multi-Container Docker / Cloud Load-Balanced Environments**.                                     |

---

## 🛠️ Tech Stack & Architecture

This project leverages a containerized infrastructure to separate persistent storage from the distributed cache layer:

- **Backend Web API:** .NET 10.0 Web API (Controllers)
- **Relational Database:** PostgreSQL 15 (Stores Product `Stock` and `Orders`)
- **Distributed Cache:** Redis 7.0 (Manages high-performance distributed locking)
- **API Documentation:** OpenAPI + Scalar (Accessible at `/scalar/v1`)

---

## 🚀 Quick Start Guide

### 1. Spin up the Infrastructure (Docker)

Ensure Docker Desktop is running on your machine, then execute the following command in the project root directory:

```bash
# Start PostgreSQL and Redis containers in detached mode
docker compose up -d
```

### 2. Launch the .NET Web

```bash
# Run the Web service
dotnet run
```

### 3. Load Testing: 20-User Simultaneous Flash Sale

```bash
1..20 | ForEach-Object {
    Start-Job -ScriptBlock {
        param($id)
        $body = @{ productId = 1; userId = "User_$id" } | ConvertTo-Json -Compress
        Invoke-RestMethod -Uri "http://localhost:5130/api/Tickets/book-async-lock" -Method Post -ContentType "application/json" -Body $body
    } -ArgumentList $_
} | Out-Null

Get-Job | Wait-Job | Out-Null

Get-Job | Receive-Job

Get-Job | Remove-Job
```

### 4. Test Result
<img width="1798" height="902" alt="螢幕擷取畫面 2026-06-16 151614" src="https://github.com/user-attachments/assets/2d74e55a-7dff-4571-8f82-fb7b8c6a859a" />
