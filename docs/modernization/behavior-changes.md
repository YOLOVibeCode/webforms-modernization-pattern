# Behavior changes

Places where the modernized code answers differently from the legacy code on purpose. Only two
kinds of change may do that: closing a security hole, and a change a person approved in writing.
Each one has its own commit and names the tests that state the new answer.

The Phase 1 entries change nothing on .NET Framework 4.8. The Phase 2 entry changes what the site
itself does.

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

## Phase 2

### 3. The order search no longer lets its text change the statement

The order list pasted the search text into its SQL statement. A customer's name with an
apostrophe broke the statement, and text written for the purpose changed what it selected. The
search now hands the text, and the status, to the database as parameters.

| Search | Before | After |
| --- | --- | --- |
| `O'Brien` | "Search failed: SQL logic error" with the database's message, a line in the log, no list | the two orders of O'Brien Builders, $1,610.10 not yet shipped |
| `zz' OR 'a' LIKE 'a` | all seven orders: the text had turned the condition into one every order meets | no orders: no customer's name holds that text |
| export of `O'Brien` | the same failure as the search, and no file | a file with the two orders |

- Why: a security hole. Anyone who can reach the order list could change the statement it runs
  (SQL injection). The ground rules allow closing one without asking first; this is the change
  the approved inventory planned ("When LIST-1 moves, its statement takes the search text and the
  status as parameters, in a commit of its own").
- What is kept: everything else about the search. Letters compare without case for A to Z only
  (`caf&eacute;` finds Caf&eacute; Royale Supply, `CAF&Eacute;` finds nothing); `%` and `_` still
  match any characters; the list is newest first; the export has the same columns, in the same
  code page. What a failed search does is kept too, the message and the log line, though no text
  makes the search fail any more.
- The status was glued in the same way. Only the drop-down's own values can reach it, so
  nothing changes there.
- Tests: the golden cases "A name with an apostrophe", "Search text that changes the query" and
  "Exporting a search that fails" in `tests/golden/order-list.json`, whose expected values were
  recorded again by CI run 50696003606 and nowhere else changed;
  `OrderSearchTests.A_name_with_an_apostrophe_finds_its_orders`,
  `OrderSearchTests.Search_text_cannot_change_the_statement`,
  `OrderSearchTests.Percent_and_underscore_still_match_any_characters` and
  `OrderCsvTests.The_same_search_as_the_list`.

## Phase 3

None. The business library and its adapters build for .NET 10 as well, and where .NET 10 would
answer differently, the order of text and upper case, the .NET 10 build gives the answers .NET
Framework gave (`findings.md`, Phase 3, 2). The .NET Framework build runs as before.

## Phase 4

The Web Forms site is unchanged. These entries are where the new front end answers differently
from it on purpose. The first two came with the first page (commit 6540d53): the new front end
never had the old answer. The third was approved by the repository owner after the last page.

### 1. An error shows a short message, not the exception

The Web Forms site set `customErrors mode="Off"`, so every user saw the exception, its stack trace
and the paths on the server. The new front end shows "Something went wrong. It has been written to
the log." in place of the page, or of the whole window when the error is in the header, and writes
the error to the log as `Global.asax` did ("Unhandled error on" and the address). A security fix:
the stack trace told anyone where the code and the files are.

Tests: `PageTests.A_value_the_site_would_have_refused_shows_the_error_and_is_logged`,
`PageTests.A_role_the_list_did_not_offer_takes_the_whole_page`.

### 2. Every text is encoded

The Web Forms pages wrote some texts into the page as HTML: the promo code on the order page, the
promo message, the action and error texts. Blazor encodes every text it shows. A security fix,
and one no page shows: request validation, which the new front end keeps (`findings.md`, Phase 4,
2), refuses text with markup before it is saved, so no stored text reads differently. The golden
journeys compare the decoded texts of both front ends and match.

### 3. The role belongs to the connection, not the session

The Web Forms site kept the acting role in the session, so every tab of a browser shared it and a
reload kept it, for 30 minutes after the last request. The new front end keeps it for the
connection: each tab has its own, and a reload or a new tab starts as Clerk. Approved by the
repository owner on 2026-12-20, for the same reason the site never checked it: the drop-down only
stands in for signing in, and no page loses anything by it.

Tests: `PageTests.Switching_role_starts_the_order_again`, `ShellViewModelTests.Everyone_starts_as_clerk`.
