# Behavior changes

Places where the modernized code answers differently from the legacy code on purpose. Only two
kinds of change may do that: closing a security hole, and a change a person approved in writing.
Each one has its own commit and names the tests that state the new answer.

Nothing listed here changes what the code does on .NET Framework 4.8.

## Phase 1

### 1. On .NET 10 the log writes an exception the way .NET 10 writes it

`Log.Error` appends the text the runtime gives the exception.

| Exception | .NET Framework 4.8 | .NET 10 |
| --- | --- | --- |
| with an inner exception | `outer ---> inner` on one line | `outer`, then ` ---> inner` on the next line |
| `AggregateException` | the message, the first inner exception, then every inner exception again, numbered from 0 | the message with the inner messages added in brackets, the first inner exception, then the others, numbered from 1 |

- Why the old answer is not kept: the text is the runtime's. Keeping the old layout would take a
  formatter of our own, and it still could not give an `AggregateException` its old message.
- What is kept: every line of the entry ends in CR LF on every operating system.
- Approved by the repository owner on 2026-12-20, when the Phase 1 run stopped to ask
  (pull request #2). The choice offered and taken: "The runtime's text".
- Tests: `LogTests.Error_writes_an_inner_exception_on_the_line_after_the_outer_one` states the
  .NET 10 answer. `LogTests.Error_writes_an_inner_exception_on_the_same_line_as_the_outer_one`
  states the .NET Framework answer and is unchanged. `LogTests.Error_writes_an_exception_that_holds_several_others`
  states one answer per target.
