1. What are the benefits and drawbacks of unit tests?
- Benefits: Fast execution, easy debugging, isolate individual components, catch regressions early.
- Drawbacks: Can be brittle, require maintenance, and may not detect issues between components.
2. What are the benefits and drawbacks of integration tests?
- Benefits: Verify that different components work together correctly, catch interface and communication issues.
- Drawbacks: Slower, more complex to maintain, and failures can be harder to diagnose.
3. What are the benefits and drawbacks of end-to-end tests?
- Benefits: Validate complete user flows, test real-world behavior, and provide confidence in the overall system.
- Drawbacks: Slow, expensive to maintain, prone to flakiness, and harder to debug.
4. When/why would you do database integration tests?
To verify that application code interacts correctly with the database, including queries, transactions, constraints, migrations, mappings, and persistence behavior.
5. How does the testing trophy differ from the testing pyramid?
- Testing Pyramid: Emphasizes many unit tests, fewer integration tests, and a small number of end-to-end tests.
- Testing Trophy: Emphasizes static analysis, a large number of integration tests, fewer unit tests, and a smaller number of end-to-end tests.
The trophy prioritizes testing application behavior and integration rather than implementation details.
6. What code coverage metrics do you know? What metric would you use?
- Line coverage: Percentage of executed lines.
- Statement coverage: Percentage of executed statements.
- Branch coverage: Percentage of executed decision branches.
- Function coverage: Percentage of functions called.
- Condition coverage: Percentage of boolean conditions evaluated to both true and false.
I would use branch coverage combined with line coverage because it provides better insight into whether important decision paths have been tested.
7. What is a practically reasonable percentage of code coverage?
Typically, 70–85% is a reasonable target for meaningful coverage. Critical business logic should aim for higher coverage, while trivial code may not need extensive tests.