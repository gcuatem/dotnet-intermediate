### 1. What is a message queue? What do message queues store and transfer?
A **message queue** is an asynchronous messaging component that buffers communication between producers and consumers so they do not need to run or process work simultaneously.

* **What they store:** Messages waiting to be processed—typically structured payloads (such as JSON) along with metadata, headers, and delivery/retry state.
* **What they transfer:** Commands, jobs, or events (such as *"send order confirmation email"*) decoupled in time and load from the producing service.

---

### 2. Describe the publisher/subscriber pattern. The difference between Pub/Sub and Observable patterns.
In the **Publisher/Subscriber (Pub/Sub)** pattern, publishers send messages/events to a topic or channel without knowing who the consumers are, and subscribers register to receive matching messages asynchronously—typically through an intermediary broker or event bus.

* **Pub/Sub vs. GoF Observer (Observable):**
  * **Pub/Sub** decouples publishers and subscribers indirectly through a third component (a broker, channel, or event bus) and is commonly used across modules, processes, or distributed services with asynchronous delivery and routing/filtering rules.
  * **GoF Observer** (*Gang of Four*) defines a direct one-to-many dependency between a concrete/abstract *Subject* and its *Observers*: the subject maintains references to its observers and notifies them directly (typically synchronously in memory) when its state changes.

---

### 3. What is a Message Bus? How does it work?
A **Message Bus** is a centralized messaging backbone or routing layer that moves messages/events between decoupled services using standardized formats, channels/topics, and routing rules.

* **How it works:**
  1. A producer publishes a message (command or event) to the bus instead of calling a downstream service directly.
  2. The bus routes or distributes the message based on topic, routing key, or subscription rules.
  3. One or more consumers receive or pull the message asynchronously and process it independently, using retries or dead-letter queues when failures occur.

---

### 4. What is the difference between message queue and web services?
* **Coupling and communication model:** Web services (such as REST/HTTP or gRPC) usually operate via synchronous request/response calls where the caller waits for a response and depends on service availability; message queues are asynchronous and decouple sender and receiver in time.
* **Resilience under load:** Web services can fail or time out during traffic spikes or downstream slowdowns, whereas message queues absorb bursts and hold messages until consumers can process them.

---

### 5. Describe the difference between RabbitMQ and Kafka. Provide some use cases for each of them: in which scenarios you’ll use RabbitMQ, Kafka?
* **RabbitMQ** is a message broker centered on work/task queues and flexible message routing (exchanges and bindings), typically removing or acknowledging individual messages once processed.
* **Kafka** is a distributed append-only event log where consumers read ordered records using offsets, retaining events for a configured retention window and supporting high-throughput replay.

**When to use RabbitMQ:**
* Background jobs and task queues (such as sending emails/notifications, generating PDFs/tickets, or processing orders).
* Complex routing rules or per-message acknowledgment/work-queue semantics with low-to-moderate latency needs.

**When to use Kafka:**
* High-volume event streaming, telemetry, activity tracking, or audit/change-data logs.
* Scenarios requiring log retention, replaying historical events for multiple independent consumer groups, or real-time stream processing.