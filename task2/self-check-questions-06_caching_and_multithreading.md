# ASP.NET Core & Concurrency Q&A

## 1. How ASP.NET API Handles Multiple Requests

ASP.NET Core uses an asynchronous, non-blocking request pipeline backed by the **Kestrel** web server and the **.NET ThreadPool**.

* **ThreadPool & `async`/`await`:** Incoming requests are handled concurrently; awaiting I/O (databases, HTTP calls) releases the worker thread back to the pool instead of blocking it.
* **Per-request state:** Each request gets its own `HttpContext` and dependency-injection **scope** (`Scoped` services live for one request; `Transient` per resolution; `Singleton` across app lifetime).
* **Concurrency safety:** Controllers and middlewares are generally shared or short-lived, so shared state must be thread-safe.

---

## 2. Caching: Benefits, Downsides, and When to Apply

* **Benefits:** Lowers latency, reduces database/upstream load, improves throughput, and cuts compute/API costs.
* **Downsides:** Stale data risk, cache invalidation complexity, extra memory/infrastructure cost, and cold-start ("cache stampede") spikes.
* **When to apply:** Use it for read-heavy endpoints, expensive computations or queries, and data that tolerates bounded staleness or has clear invalidation triggers.

---

## 3. In-Memory vs. Distributed vs. Request Caching

| Scope | Where It Lives | Best For | Key Trade-off |
| :--- | :--- | :--- | :--- |
| **In-Memory** (`IMemoryCache`) | Single app instance RAM | Fast local lookups, small/moderate data | Not shared across instances; lost on restart/eviction |
| **Distributed** (`IDistributedCache`, e.g., Redis) | External shared store/cluster | Multi-instance/scaled apps, shared session/data | Network latency and serialization overhead |
| **Request / Output** | Single HTTP request or response cache | Deduplicating work within one request or caching HTTP responses | Scoped to one request or response lifetime/cache rules |

---

## 4. Session Affinity vs. Thread Affinity

* **Session affinity (sticky sessions):** Routes requests from the same client/session to the same backend server instance (common when session state or local caches sit in that server's memory).
* **Thread affinity:** Ties execution of code or UI/synchronization context to a specific OS thread (common in UI frameworks; less relevant in ASP.NET Core, which uses async continuations on the `ThreadPool`).
* **When to consider session affinity:** When an app stores non-replicated session state in local memory or relies on instance-local state—though stateless tokens or distributed caches are usually preferred for horizontal scaling.

---

## 5. Race Conditions and Deadlocks (and Single-Threaded Apps)

* **Race condition:** Output or state depends on unpredictable timing/interleaving of concurrent operations accessing shared data without proper synchronization.
* **Deadlock:** Two or more execution paths wait indefinitely for locks or resources held by each other.
* **In a single-threaded application:** True multi-thread data races do not occur, but **re-entrancy/state-ordering bugs** still happen. **Deadlocks are still possible**—for example, waiting synchronously on an async task/event that requires the single thread to complete, or a re-entrant non-reentrant lock.

---

## 6. Why Static Constructors and Fields Need Care in Multithreaded Code

* **Static fields:** Shared across all threads in the process; concurrent reads/writes without synchronization cause race conditions, torn reads, or corrupted collections.
* **Static constructors:** Run once per type before first use, and .NET guarantees thread-safe initialization—but if a static constructor acquires a lock or triggers code that waits on another thread holding a lock, **deadlocks** can occur.

---

## 7. .NET Features for Race Conditions and Deadlocks

* **Mutual exclusion & locks:** `lock` (`Monitor`), `SemaphoreSlim` (supports `WaitAsync`), `Mutex`, `ReaderWriterLockSlim`.
* **Lock-free / atomic operations:** `Interlocked` (`CompareExchange`, `Increment`), `volatile` (for visibility/reordering constraints, not compound atomicity).
* **Thread-safe collections:** `System.Collections.Concurrent` (`ConcurrentDictionary<TKey, TValue>`, `ConcurrentQueue<T>`, `Channel<T>` for producer/consumer pipelines).
* **Deadlock prevention:** Prefer `async`/`await` end-to-end (avoid `.Result` or `.Wait()`), enforce a strict lock-acquisition order, use timeouts (`WaitAsync` with timeout/`CancellationToken`), and keep lock scopes short.