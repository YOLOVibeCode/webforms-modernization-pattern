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

### 2. On .NET 10 `ObjectCopier.DeepClone` copies with what the host supplies

`DeepClone` copies an object by writing it out and reading it back with `BinaryFormatter`.
.NET 10 does not have `BinaryFormatter`.

| | .NET Framework 4.8 | .NET 10 |
| --- | --- | --- |
| a type that is not marked serializable | refused: `ArgumentException` | the same |
| null | null | the same |
| anything else | a copy made by `BinaryFormatter` | the copy the host's `IObjectCloner` makes |
| no cloner from the host | does not arise | `InvalidOperationException` that names `HostServices.ObjectCloner` |

- Why the old answer is not kept: there is nothing in .NET 10 to make that copy with. What a copy
  is like (fields marked `NonSerialized` left out, references inside the graph kept) is now up to
  the host's cloner.
- What is kept: the member, its signature, and its two refusals, in the same order.
- The one caller in the site copies the cart, a `DataTable`. For that a host's cloner needs one
  line, `DataTable.Copy()`, and the test below shows it gives the copy the page relies on.
- Approved by the repository owner on 2026-12-20, when the Phase 1 run stopped to ask
  (pull request #2). The choice offered and taken: "Host supplies a cloner".
- Tests: `ObjectCopierTests.On_NET_10_the_copy_is_the_one_the_host_makes`,
  `On_NET_10_without_a_cloner_from_the_host_DeepClone_says_what_is_missing`,
  `On_NET_10_the_host_is_not_asked_about_null_or_about_a_type_that_is_not_serializable` (.NET 10
  only); `Null_comes_back_as_null`, `A_type_that_is_not_serializable_is_refused`,
  `The_check_looks_at_the_declared_type_not_at_the_object` and
  `A_DataTable_is_copied_with_its_columns_rows_and_row_states` (both targets). The five tests of
  what a `BinaryFormatter` copy is like run on .NET Framework only and are unchanged.
