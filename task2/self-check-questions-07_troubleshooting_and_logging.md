# Performance Testing & Scaling Q&A

## 1. Performance vs. Load vs. Stress Testing

* **Performance testing:** Broad umbrella term for measuring how a system behaves under a workload (latency, throughput, CPU/memory usage, error rates). Load and stress testing are specific types of performance testing.
* **Load testing:** Evaluates system behavior under **expected or projected normal/peak traffic** to verify SLA compliance (response times, concurrency targets, resource utilization).
* **Stress testing:** Pushes the system **beyond normal or peak capacity** (often to failure or saturation) to find breaking points, bottlenecks, resource exhaustion, and how gracefully it recovers.

| Aspect | Performance Testing | Load Testing | Stress Testing |
| :--- | :--- | :--- | :--- |
| **Primary Goal** | Measure speed, stability, and resource usage | Validate capacity under expected/peak load | Find breaking points and failure/recovery behavior |
| **Workload Level** | Varies by scenario | Expected normal to peak traffic | Above peak / extreme / sustained overload |
| **Typical Output** | Baseline metrics (p95/p99 latency, RPS) | Pass/fail against SLAs and capacity limits | Bottlenecks, failure modes, recovery time |

## 2. When to Prefer Vertical Scaling Over Horizontal

Vertical scaling (bigger CPU, RAM, or faster IOPS on a single machine) is often preferable when:

* **Stateful or non-partitioned bottlenecks exist:** Primary relational databases, legacy monolithic components, or systems that are hard to shard/partition often hit limits where scaling up is simpler than distributed coordination.
* **Distributed overhead hurts:** Multi-node coordination, network hops, or cross-node locking would add latency or complexity for a moderate workload.
* **Licensing or software constraints apply:** Commercial software or single-node engines licensed per instance/socket—or lacking multi-node support—favor vertical growth.
* **Simplicity and early stage:** You want minimal operational complexity and are not yet hitting single-machine ceilings or high-availability requirements.

## 3. Does ASP.NET Core API Support Horizontal Scaling?

**Yes.** ASP.NET Core is designed to run well across multiple instances behind a load balancer or container orchestrator.

* **Stateless request handling:** Individual HTTP requests are handled independently through `HttpContext` and per-request DI scopes rather than requiring server-bound session state.
* **Non-blocking async I/O:** Uses Kestrel and the `.NET ThreadPool` with `async`/`await`, keeping worker threads free during I/O and scaling cleanly across cores and instances.
* **What to watch for when scaling horizontally:**
  * Avoid storing critical session state or exclusive in-memory locks/caches solely in local instance RAM if instances must behave consistently—use distributed stores (such as Redis) or stateless tokens instead.
  * Ensure shared infrastructure (databases, message brokers, file/blob storage) and distributed data protection keys (for cookies/tokens/encryption) are configured for multi-instance environments.