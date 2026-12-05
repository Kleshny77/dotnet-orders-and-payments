# Orders and Payments

[Русский](README.md) · **English**

## Overview

An ASP.NET Core coursework project. The orders service sends a payment request through Kafka. The payments service debits the account and returns the result. The API gateway provides REST access, while SignalR reports status changes. The repository includes a React prototype and a [Postman collection](postman/KPO_KR3_API_Collection.json).

---

## Components

| Component | Role |
|---|---|
| **API Gateway** | Provides the REST interface, routes HTTP requests to services, and serves the Swagger documentation |
| **Orders Service** | Creates orders, retrieves their status, uses an outbox, and sends SignalR notifications |
| **Payments Service** | Manages user accounts, debits and credits balances, and uses inbox and outbox patterns |
| **Kafka** | Exchanges asynchronous messages on `order-payment-requests` and `order-payment-results` |
| **PostgreSQL** | Provides a separate database for each service |
| **Swagger UI** | Documents the REST API through the gateway |
| **React Frontend** | Provides the browser interface and receives SignalR updates |

---

## Technologies

- C# (.NET 8)
- Kafka via Confluent.Kafka
- PostgreSQL
- SignalR for push notifications
- React and Vite
- Docker and Docker Compose
- Swagger through Swashbuckle
- Postman collection
- Unit and integration tests with xUnit

---

## Features

### Payments Service through the API Gateway

1. **Create an account.** Each user can have one account.
2. **Top up an account.** Credit funds to the balance.
3. **View a balance.** Retrieve the user's current balance.

### Orders Service through the API Gateway

1. **Create an order.** Publishes a payment event asynchronously.
2. **List orders.** Retrieves all orders for a user.
3. **View an order.** Retrieves its status and details.

---

## Order Creation Flow

1. The client sends `POST /orders/create` to the API Gateway.
2. The Orders Service creates an order with status `NEW` and writes an outbox event.
3. `OutboxProcessor` publishes the event to the `order-payment-requests` Kafka topic.
4. The Payments Service reads the event, checks the balance, debits the funds, and writes the result to its outbox.
5. The Payments Service outbox processor publishes the success or failure to `order-payment-results`.
6. The Orders Service consumes the result, updates the order to `FINISHED` or `CANCELLED`, and pushes the change through SignalR.
7. The client receives the status notification.

---

## Database Structure

### Orders Service

```sql
orders (
  id UUID PRIMARY KEY,
  user_id UUID,
  amount BIGINT,
  description TEXT,
  status TEXT CHECK (status IN ('NEW', 'FINISHED', 'CANCELLED')),
  created_at TIMESTAMP
)
outbox_messages (
  id UUID PRIMARY KEY,
  type TEXT,
  payload TEXT,
  sent BOOLEAN,
  created_at TIMESTAMP
)
inbox_messages (
  id INTEGER PRIMARY KEY,
  message_id TEXT,
  received_at TIMESTAMP
)
```

### Payments Service

```sql
accounts (
  id UUID PRIMARY KEY,
  user_id UUID UNIQUE,
  balance BIGINT,
  updated_at TIMESTAMP
)
transactions (
  id UUID PRIMARY KEY,
  account_id UUID,
  amount BIGINT,
  type TEXT CHECK (type IN ('DEBIT', 'CREDIT')),
  reference_order_id UUID,
  created_at TIMESTAMP
)
outbox_messages (
  id UUID PRIMARY KEY,
  type TEXT,
  payload TEXT,
  sent BOOLEAN,
  created_at TIMESTAMP
)
inbox_messages (
  id INTEGER PRIMARY KEY,
  message_id TEXT,
  received_at TIMESTAMP
)
```

---

## Kafka Events and Topics

### Topics

- `order-payment-requests` carries order payment requests (`OrderPaymentRequested`).
- `order-payment-results` carries payment results (`PaymentProcessed`).

### Example OrderPaymentRequested Event

```json
{
  "orderId": "uuid",
  "userId": "uuid",
  "amount": 1000,
  "description": "test purchase"
}
```

### Example PaymentProcessed Event

```json
{
  "orderId": "uuid",
  "userId": "uuid",
  "amount": 1000,
  "success": true,
  "errorMessage": null
}
```

---

## Directory Structure

```
src/
├── api-gateway/          # API Gateway (YARP)
├── order-service/        # Orders service
├── payments-service/     # Payments service
├── frontend/             # React application
└── shared/
    └── contracts/        # Shared contracts
```

---

## Inbox and Outbox

- **Outbox.** The service saves events to the database in the same transaction. An `OutboxProcessor` worker then publishes them to Kafka.
- **Inbox.** The service saves incoming events before processing and uses the event ID to prevent duplicate processing.

---

## Swagger and Postman

- [Swagger UI](http://localhost:8080/swagger)
- [Postman collection](postman/KPO_KR3_API_Collection.json)

---

## Implementation Notes

- The financial logic is idempotent and uses compare-and-swap updates and transactions.
- Kafka and Confluent.Kafka handle asynchronous messaging.
- SignalR pushes order status notifications.
- Docker Compose starts the services and frontend together.
- Automated tests cover part of the application.
- The services implement inbox and outbox patterns.

---

## Run

Compose publishes ports on loopback. The PostgreSQL settings are for local coursework.


```sh
git clone https://github.com/Kleshny77/dotnet-orders-and-payments.git
cd dotnet-orders-and-payments
docker compose up --build -d
```

- [Frontend](http://localhost:8081)
- [Swagger](http://localhost:8080/swagger)

---

## Tests

```sh
dotnet test src/order-service/OrderService.Tests/OrderService.Tests.csproj
dotnet test src/payments-service/PaymentsService.Tests/PaymentsService.Tests.csproj
```
