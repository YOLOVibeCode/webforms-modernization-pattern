# Findings

What the modernization found, phase by phase. A finding is something a person should know: a
place where the old and the new runtime answer differently, something in today's behavior that
looks wrong, or something that was not checked. Each one names the test that shows it.

Nothing listed under "looks wrong" was fixed. Today's behavior is the specification.

## Phase 1: the shared libraries on .NET Framework 4.8 and .NET 10

Where the answers were measured:

| Runtime | Machine |
| --- | --- |
| .NET Framework 4.8 (4.8.9366), x64 | GitHub Actions, Windows Server 2025 |
| .NET 10.0.16 | GitHub Actions, Windows Server 2025 |
| .NET 10.0.16 | GitHub Actions, Ubuntu 26.04 (ICU 78) |

The tests are in `tests/Acme.Common.Tests` and `tests/Acme.Data.Tests` and run on both targets
unless a line says otherwise. The files in `tests/Recorded` were written by .NET Framework 4.8:
they are what the code did before anything changed.

The .NET Framework 4.8 build of both libraries is the same as before this phase, instruction for
instruction. Every change below sits inside `#if` for the .NET 10 build, or in the `Net10` folder
that only the .NET 10 build compiles. `PublicApiTests` compares the public API of each build with
a recorded listing (`PublicApi.net48.txt`, `PublicApi.net10.0.txt`).

### 1. Where the runtimes differ and the .NET 10 build gives the .NET Framework answer

**1.1 A double written without a format.** .NET Framework writes at most 15 significant digits
(7 for a float): `0.1 * 3` reads `0.3`. .NET 10 writes the shortest text that reads back as the
same number: `0.30000000000000004`. Asking .NET 10 for 15 digits is not enough either. It still
differs at a value exactly halfway between two 15-digit numbers (.NET Framework goes away from
zero, .NET 10 to the even digit) and at negative zero (`0` against `-0`).

| Recorded on .NET Framework 4.8 | Values | .NET 10 differs, no format | .NET 10 differs, 15 (7) digits |
| --- | --- | --- | --- |
| doubles | 3,999,104 | 3,163,496 | 27,259 |
| floats | 1,496,062 | 918,116 | 11,802 |

- Members: `Units.FormatWeight`, `DataRowExtensions.Str`, `CsvExport.ToCsv`.
- .NET 10 build: `LegacyFormat` in Acme.Common writes the .NET Framework text. Its routine was
  run against the full recording on .NET 10.0.16 and gave the recorded text for every value.
- Tests: `UnitsTests` (all six), `DataRowExtensionsTests.Str_writes_a_double_with_at_most_fifteen_significant_digits`,
  `Str_rounds_a_halfway_value_away_from_zero_and_writes_negative_zero_without_a_sign`,
  `Str_writes_every_double_in_the_recording_the_way_it_was_recorded` (and `..._float_...`),
  `CsvExportTests.ToCsv_writes_numbers_the_way_Str_does`, and `LegacyFormatTests` (.NET 10 only).
- The repository keeps a sample of the recording: `doubles.net48.tsv` (854 values, 232 of them
  halfway) and `floats.net48.tsv` (301, 151 halfway). The full comparison ran once in CI.

**1.2 The culture en-US.** .NET Framework takes a culture's settings from Windows (NLS). .NET 10
takes them from ICU on every operating system, and ICU's en-US is not the same:

| Setting | .NET Framework 4.8 | .NET 10 |
| --- | --- | --- |
| Negative currency | `($12.50)` | `-$12.50` |
| Decimals of `N` and `P` | 2 | 3 |
| Patterns in the list for a short date (`d`) | 7 | 3 |
| Patterns in the list for a short time (`t`) | 4 | 1 |
| Before AM/PM (Linux, macOS) | a space | a narrow no-break space (U+202F) |
| Shortest day names (Windows) | Su Mo Tu | S M T |

- Members: everything that formats or parses with the current culture: `Money.Format`,
  `TextUtil.Stamp`, the log's time stamp, `DataRowExtensions.Str`, `Int`, `Dec`, `Dbl`, `CsvExport.ToCsv`.
- .NET 10 build: `LegacyCulture.EnUS` in Acme.Common is en-US with every setting written out as
  .NET Framework has it. The libraries keep following the current culture; the host installs this
  one (see section 5).
- Tests: `CultureTests.En_US_formats_and_parses_the_way_it_was_recorded` against
  `culture.en-US.net48.txt` (141 lines: settings, patterns, a table of formatted and parsed
  values), `MoneyTests.Format_writes_US_dollars_under_the_culture_the_site_runs_in`,
  `TextUtilTests.Stamp_writes_the_short_date_and_time_under_the_culture_the_site_runs_in`.

**1.3 The bytes of a CSV export.** `CsvExport.ToBytes` uses `Encoding.Default`. On .NET Framework
that is the ANSI code page of the Windows it runs on: Windows-1252. On .NET 10 it is UTF-8 on
every operating system, so a euro sign would reach Excel as three bytes.

- .NET 10 build: code page 1252 by name. It writes the same byte as .NET Framework for every one
  of the 65,536 UTF-16 code units, including the characters 1252 lacks.
- Tests: `CsvExportTests.ToBytes_writes_every_UTF16_code_unit_the_way_it_was_recorded` against
  `windows-1252.net48.bin`, `ToBytes_writes_Windows_1252_and_replaces_what_does_not_fit`,
  `ToBytes_has_no_byte_order_mark`.
- Assumption: the servers the site runs on have ANSI code page 1252, as the CI machine has. A
  server set to another code page wrote other bytes on .NET Framework and would get 1252 now.

**1.4 A double read from text.** `DataRowExtensions.Dbl` on a column that holds text.

| Text | .NET Framework 4.8 | .NET 10 |
| --- | --- | --- |
| `1e400` | `OverflowException` | positive infinity, no error |
| `-0`, `-1e-400` | 0 | negative zero, which prints `-0` |
| `nan`, `-NaN`, a sign before the infinity symbol | `FormatException` | a value, no error |

- .NET 10 build: `Dbl` gives the .NET Framework answer for all three.
- Tests: `DataRowExtensionsTests.Dbl_fails_on_text_that_names_a_number_too_large_for_a_double`,
  `Dbl_reads_text_that_names_negative_zero_as_plain_zero`,
  `Dbl_reads_those_words_only_when_they_are_spelled_exactly`.

**1.5 Line ends in the log.** `Log` ended a line with `Environment.NewLine`, and the runtime
breaks the text of an exception into lines the same way. That is CR LF on Windows and LF alone on
Linux.

- .NET 10 build: a line of the log ends in CR LF on every operating system, and so does every line
  inside an exception's text.
- Tests: `LogTests.Info_appends_one_line_to_a_file_named_for_today`,
  `The_file_is_UTF8_without_a_byte_order_mark`,
  `Error_writes_a_thrown_exception_with_where_it_was_thrown_on_the_next_line`,
  `MailerTests.Send_notes_the_message_in_the_log`, `DbInstallerTests.It_notes_the_schema_file_name_in_the_log`.

**1.6 Characters a path may not hold.** `PathUtil.Resolve` joins the path to the program folder
with `Path.Combine`. On .NET Framework that refuses a double quote, an angle bracket, a bar and
the control characters (`ArgumentException`, "Illegal characters in path."). On .NET 10 it joins
whatever it is given.

- .NET 10 build: `Resolve` refuses the same characters itself, on every operating system.
- Tests: `PathUtilTests.Resolve_refuses_a_tilde_path_that_holds_a_character_a_path_may_not_hold`,
  `Resolve_lets_every_other_character_through`.

**1.7 `System.Web`.** .NET 10 has no `HttpContext.Current`. Two members used it: `Log` for the
role of the signed-in user, `PathUtil.Resolve` for the folder `~` stands for.

- .NET 10 build: the host supplies each through an interface with one member, `ICurrentUser` and
  `IApplicationRoot`, set on `HostServices`. Without a host the answers are the ones
  .NET Framework gives outside a web request: the account the program runs as, and the program
  folder.
- Tests: `LogTests.Inside_a_web_request_the_line_carries_the_role_from_the_session` and
  `Inside_a_web_request_without_a_role_the_line_carries_the_account_the_program_runs_as` (one
  version per target, same names), `PathUtilTests.Inside_a_web_application_a_tilde_path_is_under_the_folder_the_host_names`
  (.NET 10 only), `LogTests.Inside_a_web_application_the_default_folder_is_under_the_application_root` (.NET 10 only).
- Limit: see 3.1.

**1.8 `ConfigurationManager`.** Not part of .NET 10. The .NET 10 build takes it from the package
`System.Configuration.ConfigurationManager` 10.0.16. It reads `<program>.dll.config`, in the same
format. Tests: `AppConfigTests` (all six), unchanged, pass on both.

**1.9 Registering the database provider.** The legacy site names its provider in a
`<system.data>` section of the configuration file. .NET 10 refuses a configuration file that has
that section. No library change: a host on .NET 10 registers the provider in code (section 5).
Tests: `DatabaseTests` (all fifteen) pass on both; `tests/Acme.Data.Tests/DatabaseTestBase.cs`
shows the registration.

**1.10 Text compared by the culture's rules.** `PathUtil.Resolve` asks `path.StartsWith("~")` and
`TextUtil.FirstLine` asks `text.IndexOf("\n")`. Both follow the culture's rules for comparing
text. To those rules some characters are not there at all, and others belong to the character
before them. Which ones is the runtime's business. `ComparisonTests` puts each of the 65,536
UTF-16 code units next to the tilde and the line feed and lists the ones for which the answer is
not what comparing character by character gives:

| Code units that | .NET Framework 4.8 | .NET 10, Windows | .NET 10, Linux |
| --- | --- | --- | --- |
| are looked past before a `~` (the soft hyphen, U+00AD, is one) | 3,237 | 323 | 323 |
| hide a `~` they follow (combining marks and modifier letters) | 500 | 486 | 514 |
| hide a line feed they follow | 500 | 0 | 0 |
| change the answer before a line feed | 0 | 0 | 0 |

Only 122 code units are looked past before a `~` by both runtimes, and .NET 10 on Windows does
not agree with .NET 10 on Linux either. None of these characters is in a path the site configures.

- .NET 10 build: `LegacyComparison` (internal to Acme.Common) carries the two lists
  .NET Framework 4.8 gave and answers both questions from them, on every operating system.
- Tests: `ComparisonTests.Every_character_next_to_a_tilde_or_a_line_feed_is_treated_the_way_that_was_recorded`
  against `comparison.en-US.net48.txt`, the same recording on both targets, and the readable
  example `PathUtilTests.Resolve_looks_past_a_soft_hyphen_before_the_tilde_but_not_past_a_zero_width_space`.
- Limits: the lists were recorded under en-US and are used whatever the culture. Only single code
  units were recorded; a run of looked-past characters is treated like one of them.

### 2. Decided by a person

Three places where the .NET Framework answer could not or should not be carried over as it was.
The pattern's rule there is to stop and ask. The run did, and the owner of the repository decided
(pull request #2, 2026-12-20).

| Question | Decision | Where it is now |
| --- | --- | --- |
| `ObjectCopier.DeepClone` copies with `BinaryFormatter`, which .NET 10 does not have. | The host supplies a cloner. | `behavior-changes.md`, 2 |
| `PathUtil.Resolve` and `TextUtil.FirstLine` compare text by the culture's rules, and the runtimes have different rules. | Reproduce .NET Framework. | 1.10 above; no behavior change |
| The runtime writes the text of an exception, and .NET 10 writes it differently. | The log shows the runtime's text. | `behavior-changes.md`, 1 |

### 3. Differences that stay

**3.1 Inside a web application, `~` paths other than the plain ones.** On .NET Framework
`PathUtil.Resolve` hands the path to the web server (`Server.MapPath`) when there is a web
request. On .NET 10 the host names the root folder and the library joins the rest, exactly as it
does outside a web request. For the paths the site configures (`~/App_Data/logs`,
`~/App_Data/mail`) the two agree: the smoke test reads both folders. What the web server did
with anything else (`~/a/../b`, `~/../x`, `~logs`) was not measured, because a unit test cannot
host ASP.NET, and is not reproduced.

**3.2 Cultures other than en-US.** `Web.config` pins the site to en-US, and that is the one
culture carried over. Any other culture is ICU's on .NET 10. For de-DE and fr-FR that means three
decimals for `N` and `P`, AM/PM designators where .NET Framework has none, and other abbreviated
month names (March is `Mrz` on .NET Framework and M&auml;r on .NET 10). The de-DE and fr-FR
cases in the tests pass on both runtimes: they use only what the two agree on.

**3.3 Text the runtime writes about an exception.** The log and the callers pass it on.

- The lines of a stack trace (method names, file names, line numbers) are the runtime's.
  `LogTests.Error_writes_a_thrown_exception_with_where_it_was_thrown_on_the_next_line` looks only
  at the first of them.
- An exception that names a parameter adds the name to its message in its own words:
  `Parameter name: source` on a line of its own on .NET Framework, `(Parameter 'source')` on
  .NET 10. `RuntimeTests.How_an_ArgumentException_names_its_parameter` states both, and
  `ObjectCopierTests.A_type_that_is_not_serializable_is_refused` compares the start of the message.
- How an exception with an inner exception is laid out: `behavior-changes.md`, 1.

**3.4 The operating system.** On Linux the path separator is `/`, a backslash is an ordinary
character (`Path.GetFileName("a\\b")` is `a\b`), `C:\x` is not a rooted path, and a bar is a legal
file name. The tests build the paths they expect with `Path.Combine`, so they state the same rule
on each system, not the same string.

**3.5 Doubles the pages format themselves.** Not library code, but the next phases move it.
`RuntimeTests` writes both answers down side by side:

| Expression | .NET Framework 4.8 | .NET 10 |
| --- | --- | --- |
| `(2.675).ToString("F2")` | `2.68` | `2.67` |
| `(0.35).ToString("F1")` | `0.4` | `0.3` |
| `string.Format("{0:C}", 2.675)` | `$2.68` | `$2.67` |
| `Math.Round(-0.4).ToString()` | `0` | `-0` |
| `(-0.001).ToString("C")` | `$0.00` | `($0.00)` |

.NET Framework rounds a double twice, first to 15 significant digits. .NET 10 rounds once, the
number as it is stored. Money is `REAL` in this database and the pages write it with `{0:C}`, so
this is the difference with the most money in it. A picture such as `{0:0.0}` rounds the same way
on both. Tests: `RuntimeTests` (the three about doubles).

**3.6 The version of the packages.** Each package now holds both builds, under the version it had
(1.4.2 and 2.1.0). A published version must not change its content, so the number has to go up
before these reach a feed. That is a release decision; nothing in this repository publishes them.

### 4. Checked and found the same on both runtimes

- **`REAL` to `decimal`.** `DataRowExtensions.Dec` gives the same decimal, with the same trailing
  zeros, for every recorded double (854) and float (301), halfway values included.
  `Dec_converts_every_double_in_the_recording_the_way_it_was_recorded` (and `..._float_...`).
- **White space.** `TextUtil.FirstLine` trims the same 24 code units (`ComparisonTests`).
- **Mail.** The whole `.eml` file is the same apart from the `Date` line: headers, encoding of
  text that is not ASCII, line wrapping. `MailerTests` (first three). Not when a line of the body
  starts with a dot, which none of these bodies did: Phase 2, 5. The .NET 10 build writes that dot
  as .NET Framework does now.
- **Decimal arithmetic.** Every `MoneyTests` case: rounding of halves, the scale a result keeps,
  overflow.
- **The database.** `DatabaseTests` and `DbInstallerTests` against System.Data.SQLite 1.0.119, on
  Windows and Linux.
- **32-bit and 64-bit.** .NET Framework writes the same text for every recorded double in both.

### 5. What a host on .NET 10 owes the libraries

1. Install the site's culture, which `Web.config` used to do:
   `CultureInfo.DefaultThreadCurrentCulture = LegacyCulture.EnUS` (and the UI culture, and the
   current thread's).
2. Say who the request is for and where the application lives: `HostServices.CurrentUser` and
   `HostServices.ApplicationRoot`.
3. Register the database provider in code, and keep `<system.data>` out of the configuration
   file: `DbProviderFactories.RegisterFactory("System.Data.SQLite", SQLiteFactory.Instance)`.
4. Ship the settings as `<program>.dll.config`.
5. Write a double through `LegacyFormat.Number` wherever a page used to write one with no format.
6. Supply a cloner, `HostServices.ObjectCloner`, if anything it runs still calls
   `ObjectCopier.DeepClone`. For a `DataTable`, `DataTable.Copy()` is enough.

### 6. Not compared

- Text with more digits than a `double` or a `decimal` holds. The runtimes may round the last
  digit differently when they parse it.
- Sequences of characters in the text comparisons of 1.10. Only single code units were tried.
- Messages of the runtime's own exceptions, beyond the ones the tests name.
- Dates in forms other than the ones `DataRowExtensionsTests` reads.
- .NET Framework on a machine with another ANSI code page or changed Region settings.
- Speed.

### 7. Looks wrong today, not fixed

| Where | What it does | Test |
| --- | --- | --- |
| `CsvExport.ToBytes` | A character Windows-1252 lacks is replaced without a word: a Greek capital omega becomes `O`, a Chinese character becomes `?`. | `CsvExportTests.ToBytes_writes_Windows_1252_and_replaces_what_does_not_fit` |
| `DataRowExtensions.Str` and `Dec` | The same `REAL` can read one way as text and another as a decimal. At a halfway value the text goes away from zero and the decimal goes to the even digit: `-56211748698314.25` is `-56211748698314.3` and `-56211748698314.2`. | `doubles.net48.tsv` against `decimals-of-doubles.net48.tsv` |
| `DataRowExtensions.Dec` | Text is read in the current culture. Under de-DE `8.25` is 825. | `Dec_converts_numbers_and_reads_text_in_the_current_culture` |
| `DataRowExtensions.Date` | A date value is written in the current culture and read back in the invariant one. It loses its fraction of a second, and under a culture that writes the day first it cannot be read at all. | `Date_reads_a_real_date_value_back_without_its_fraction_of_a_second`, `Date_cannot_read_a_real_date_value_under_a_culture_that_writes_the_day_first` |
| `DataRowExtensions.Flag` | 0.5 is false: the number is rounded before it is compared with zero. | `Flag_is_true_for_any_number_that_is_not_zero_after_rounding` |
| `Money.Format` | Under another culture the amount gets that culture's currency sign and is not converted. | `MoneyTests.Format_follows_the_current_culture` |
| `Units.FormatWeight` | It does not round. `12.6 lb` appears only because 15 digits hide what `4.2 * 3` really is. | `UnitsTests.FormatWeight_writes_at_most_fifteen_significant_digits` |
| `TextUtil.Truncate` | It counts UTF-16 code units, so it can cut an emoji in half, and it fails when the limit is under three. | `Truncate_counts_an_emoji_as_two_characters_and_can_cut_it_in_half`, `Truncate_fails_when_the_limit_leaves_no_room_for_the_dots` |
| `PathUtil.Resolve` | `~logs` and `~~//logs` are taken for `~/logs`, `~/a/../b` is not tidied, and an invisible character before the `~` is looked past (1.10). | `Resolve_accepts_a_tilde_without_a_slash`, `Resolve_does_not_tidy_the_path` |
| `AppConfig` | An empty value counts as missing, `1` is not a boolean, and `1,000` is not an integer: each falls back to the default without a word. | `AppConfigTests` |
| `ObjectCopier.DeepClone` | The check for "serializable" looks at the declared type, not at the object: a `List<int>` held as `IList<int>` is refused, and a wrapper with something unserializable inside gets past it. | `ObjectCopierTests.The_check_looks_at_the_declared_type_not_at_the_object` |
| `Log` | Any failure to write is swallowed. | `LogTests.A_log_that_cannot_be_written_does_not_fail_the_caller` |

## Phase 2: the business rules out of the pages

Where it was measured: the HTTP suite (`tests/Acme.OrderDesk.Web.HttpTests`) drove the site under
IIS Express on GitHub Actions, Windows Server 2025, and recorded the cases in `tests/golden`. The
unit tests (`tests/Acme.OrderDesk.Business.Tests`) and the adapter tests
(`tests/Acme.OrderDesk.Adapters.Tests`) run on .NET Framework 4.8 on the same machine, every
commit. A golden case is named in quotes; a test by its class and method.

### 1. Looks wrong today, not fixed

The inventory listed these while reading the pages. Each is now shown by a test. None was fixed
except the order search, a security hole: `behavior-changes.md`, Phase 2.

| Where | What it does | Shown by |
| --- | --- | --- |
| Calculate and Submit | The quote and the saved order can differ by a cent: Calculate rounds half a cent of tax up, Submit to the even cent. $21.47 is quoted and $21.46 saved. | "The quote and the saved order can differ by a cent"; `TaxRatesTests.The_tax_the_two_copies_of_the_pricing_round_differently` |
| Calculate and Submit | SPRING5 took 5% off a quote until the end of May 31, 2026. Submit's copy has no clock and gives it nothing at any date, and the order keeps the code. | `OrderQuotesTests.SPRING5_takes_another_5_percent_until_the_end_of_May_31_2026` (from the code); "SPRING5 after May 2026" |
| Submit | An unknown promo code is saved on the order without a word. Calculate says "Promo code not recognized." | "A promo code nobody knows" |
| Dashboard | "Open orders" leaves held orders out. Everywhere else they count as open. | `DeskFiguresTests.After_an_order_goes_on_credit_hold` |
| Dashboard | The trend compares this month so far with the whole of last month. | `DeskFiguresTests.This_month_starts_at_midnight_on_the_first_and_last_month_is_the_calendar_month_before` |
| Dashboard | A credit limit of 0 shows 0.0% used and no flag, whatever the balance. | `CreditWatchTests.A_limit_of_zero_shows_no_share_and_no_flag` |
| Tax | In TX and FL the safety lines are subtracted at their full price from a net that is already discounted. | `TaxRatesTests.Texas_leaves_out_safety_gear_at_its_full_price_even_after_a_discount`; "Safety gear on a discounted order in Texas"; "A taxable amount below zero counts as zero" |
| Weight | Weights are added as binary floating-point numbers, so a weight a hair over a whole pound pays for the next one. | `CartTests.Weights_add_up_in_binary_floating_point`; `ShippingRatesTests.A_weight_a_hair_over_a_whole_pound_pays_for_the_next_pound`; "Weights are added as binary floating-point numbers" |
| Order entry | The price is taken when a line is added. Submit checks the stock again but not the price: `OrderSubmission` has nothing to read a price with, and saves the cart's own lines. | `CartEditorTests.A_new_line_takes_the_product_as_it_is_now`; `OrderSubmissionTests.What_Submit_saved_logged_and_mailed` |
| Order numbers | Two orders numbered at the same moment get the same number, and the database takes both. | `OrderNumbersTests.Two_orders_numbered_before_either_is_saved_get_the_same_number`; `SubmissionAdaptersTests.Nothing_in_the_database_keeps_order_numbers_unique` |
| Submit, cancel | The writes go one after the other with no transaction. The tests show their order; a failure halfway was not tried. | `OrderSubmissionTests.The_stock_is_checked_then_the_order_saved_then_logged_then_mailed`; `OrderCancellationTests.Cancelled` |
| Submit | The 500-character limit counts the spaces that are trimmed off before the notes are saved. | "Notes that fit only once their spaces are trimmed"; `OrderSubmissionTests.Notes_are_measured_before_their_spaces_are_trimmed` |
| E-mails | Customer and product names go into the HTML without encoding: "Hello Baker & Sons Hardware,". | "The restocking fee is at least $5.00" (`order-detail.json`) |
| Header | Anyone can act as a manager: the role is a drop-down. | "Releasing a credit hold takes a manager" |
| Order search | A failed search shows the database's own message. Since the search takes parameters, nothing typed on the page makes it fail. | `OrderListTests.A_search_that_fails_gives_the_database_s_message_and_is_logged` |
| Order list, order detail | "Late" means two things: LATE TO SHIP is an approved order older than twice the stale limit, LATE an open order past its promised date. | `OrderListTests.A_new_order_is_stale_after_the_limit_and_an_approved_one_late_after_twice_the_limit`; `OrderDetailsTests.An_order_is_late_from_the_day_after_its_promised_date` |
| Order list | The order date is read with the site's culture here and with the invariant culture everywhere else. Under th-TH an order from 2026 is read as one from 1483. | `OrderListTests.The_order_date_is_read_in_the_site_s_culture` (from the code) |

### 2. Found while moving

- **The discount cap cannot be reached.** Both copies of the pricing cut a discount down to the
  merchandise. With today's codes the most an order gets is the better of its tier and 10%, plus
  $25.00 on $200.00 or more, or its tier plus 5% before June 2026: never the whole merchandise.
  The cap moved as it was; no test reaches it.
- **The credit share rounds a half to the even digit.** `Math.Round` on a decimal does, so a
  customer at 100.05% of the limit shows 100.0% and NEAR LIMIT, not OVER LIMIT.
  `CreditWatchTests.The_share_is_rounded_to_a_tenth_before_it_is_flagged`.

### 3. For Phase 3: where .NET 10 will answer differently

Both show in the business tests, which pass on .NET Framework 4.8 and were also run on .NET 10 on
macOS (ICU) while the rules moved. They are not fixed here: Phase 2 changes where code lives, not
what it runs on.

- **The order of customer names.** ICU sorts O'Brien Builders and Oak-Ridge Tools before
  Oakridge Fasteners. .NET Framework sorts them after it, and the site showed that order.
  `OrderEntryChoicesTests.The_customers_in_the_order_the_site_showed_them` fails on .NET 10.
- **The space before AM and PM.** On Linux and macOS, .NET 10 writes a narrow no-break space
  (U+202F) where .NET Framework writes a space (Phase 1, 1). Every time the site writes with
  `TextUtil.Stamp` changes with it: the footer, the log, the e-mails, the order page.
  `OrderSubmissionTests.The_mail_for_an_order_that_will_ship`, `..._on_credit_hold` and
  `OrderShipmentTests.Shipping_an_approved_order` fail on .NET 10 on those systems.

### 4. Not checked

- A failure halfway through the writes of Submit or of a cancellation.
- A mail server that fails: no golden case makes it fail. The unit tests that do are written from
  the code (`OrderSubmissionTests.A_mail_that_fails_is_logged_and_the_order_stands`,
  `OrderShipmentTests.A_mail_that_fails_is_logged_and_the_order_stays_shipped`).
- A price that changes between adding a line and submitting the order.
- Clock boundaries that no CI run reaches (2 PM sharp, weekends, May 31 2026, the first of a
  month): those tests are written from the code, and say so.

### 5. Found after the merge

**The HTTP suite failed at some times of day.** CI on `main` failed the night PR #3 was merged:
five order-entry cases, each in the body of a confirmation e-mail, where the recording had
`$24..99` and the site gave `$24.99`. The site writes each message to its pickup folder the way
SMTP sends it, and .NET Framework doubles a dot that starts a line (RFC 5321, 4.5.2). Whether a
dot starts a line depends on where the encoder wrapped the body, and that moves with the length
of the time written in it: "11:02 PM" breaks the line one character later than "1:19 AM". The
suite decoded the body but left the doubled dot in. It now takes the dot off, as a mail server
does, and CI recorded the bodies again: four of them changed, each by one dot.
`Mail.Read` in the HTTP suite.

**A dot that starts a line of a mail file: .NET Framework writes it twice, .NET 10 wrote it once.**
The file .NET Framework writes holds the message as SMTP sends it; the one .NET 10 wrote held the
message as a mail server delivers it. Which one reaches a customer depends on the service that
reads the pickup folder, which this repository does not have. The repository owner decided that the
.NET 10 build writes the file as .NET Framework does, and it does: `Mailer` writes the message in a
folder of its own inside the pickup folder, doubles the dot, and moves the file in, so a mail server
never sees it half-done (`PickupFile`, in the .NET 10 build only). The .NET Framework build is
unchanged. `MailerTests.A_dot_that_starts_a_line_is_doubled` (both targets) and
`MailerTests.Nothing_but_the_message_is_left_in_the_pickup_folder`. The mail readers of both
front ends' tests now take the first dot off every file, as a mail server does.

## Phase 3: the business library on .NET Framework 4.8 and .NET 10

Where it was measured: CI on GitHub Actions ran the business and adapter tests on .NET Framework
4.8 (Windows Server 2025) and on .NET 10 (Windows Server 2025 and Ubuntu), every commit. The
.NET 10 tests were also run on macOS (arm64), where the database tests cannot load SQLite.

What .NET Framework answered was recorded in CI by a test written for the purpose and then
removed. Under en-US, ignoring case, kana type and width, as a DataView does, it recorded:

- the sort key `CompareInfo.GetSortKey` gives each of the 65,536 UTF-16 code units, alone, after
  an "a" and before one, and each character above U+FFFF;
- the sort keys of 293,861 short sequences in the scripts whose characters act on each other:
  kana, jamo, Thai, Lao, Devanagari, Hebrew, Arabic, combining marks;
- the sort keys of 40,115 strings: 40,000 drawn at random, the 115 names, and the empty string;
- the answer of `CompareInfo.Compare` for 86,784 pairs of them;
- the order a DataView gave the 115 names;
- the upper case of every character.

Windows' sort version on that machine was 394498 (00000001-57ee-1e5c-00b4-d0000bb1e11e).

### 1. Adding .NET 10 to the tests first did not make the build fail

The prompt's first step adds `net10.0` to the test project alone and expects the build to fail.
It built, with warning NU1702: NuGet took the .NET Framework build of the business library for the
.NET 10 tests, and they ran against it. Red came from running the tests, not from building them.
The business library then built for .NET 10 with no change to its source and no warning. The
prompt now makes NU1702 an error in that step, and the build fails as it says.

### 2. Where the runtimes differ and the .NET 10 build gives the .NET Framework answer

On .NET 10 a `CultureInfo` can carry .NET Framework's formats for numbers and dates, which is what
Acme.Common's `LegacyCulture` does (Phase 1, 1). It cannot carry .NET Framework's comparison of
text or its upper case: `CompareInfo` and `TextInfo` are sealed and have no public constructor. So
the business library asks for those two through interfaces of its own, `ITextOrder` and
`IUpperCase`, and the adapters answer: on .NET Framework the platform, as before; on .NET 10 the
answers .NET Framework gave, from the recording.

**2.1 The order of text.** The order page lists the customers as a DataView sorted them: by
`CompareInfo.Compare` under en-US, ignoring case, kana type and width. .NET Framework compares with
Windows' rules, .NET 10 with ICU's. Windows' word sort sets hyphens and apostrophes aside and
compares them last; ICU sorts them before the letters. So ICU lists O'Brien Builders and Oak-Ridge
Tools before Oakridge Fasteners, and the site listed them after it. Of the 638 recorded pairs in
`tests/Recorded`, .NET 10 on macOS put 112 in another order.

- .NET 10 build: `SiteTextOrder` compares with `LegacyTextOrder`, which carries the weights .NET
  Framework gives each code unit (`LegacyTextOrder.txt`, 9,862 entries, generated from the
  recording) and puts them together the way the recording shows .NET Framework does: primary
  weights, then the diacritics, then kana, then the punctuation word sort set aside with its
  place, and last the combining marks that follow no letter.
- Measured against the whole recording, the weights give .NET Framework's sort key:
  - for every character above U+FFFF;
  - for 40,101 of the 40,114 strings that are not empty. The other 13 hold old Hangul or a
    repeat mark, as `LegacyTextOrder.txt` calls them;
  - for 278,988 of the 293,861 short sequences. Each of the others has old Hangul, a filler or a
    consonant followed directly by a final.
- `LegacyTextOrder` gives `Compare`'s answer for 86,678 of the 86,784 pairs, and it puts the 115
  names in the order the DataView did. Its C# code gives the same answers as the Python script
  the rules were worked out with, for all 86,784 pairs and for 587,720 pairs of the sequences.
- Tests: `SiteTextOrderTests.Compares_each_recorded_pair_the_way_dotNET_Framework_did` against
  `text-order.en-US.net48.txt`, the same 638 pairs on both targets; the readable examples in
  `SiteTextOrderTests`; `ChoicesTests.The_customers_in_the_order_the_site_showed_them`, the golden
  order of the seeded customers, on both targets.
- Limits. The weights were recorded under en-US and are used whatever the culture; Web.config sets
  en-US for the whole site. Where `LegacyTextOrder` gives another answer than .NET Framework:

| Strings with | Recorded pairs | Answered otherwise |
| --- | --- | --- |
| A combining mark that follows no letter: at the start, after punctuation, after a private-use character | 7,936 | 103 |
| A leading consonant jamo followed directly by a final, or by a vowel when one of the two is old Hangul or a filler | 6 | 1 |
| Three or more combining marks on one letter | 26 | 1 |
| None of these | 78,816 | 1 |

  The jamo: Windows makes one weight of the consonant and the letter after it, from a table that
  was not recorded. Modern Korean is reproduced, written as syllables or letter by letter (a
  consonant, a vowel and a final).

  The last pair is a space, `|`, `n`, U+FFF7, U+02C4, U+317E and an apostrophe, against the same
  with U+032C after the `n`: two marks on one letter, one of them after a character that does
  not count. .NET Framework's `Compare` puts the pair the other way round from its own sort keys,
  and `LegacyTextOrder` gives the sort keys' answer. No rule found explains it.

**2.2 Upper case.** A promo code is upper-cased with the site's culture before it is compared
and saved on the order. .NET 10 upper-cases 474 characters that .NET Framework leaves as they are,
because it follows a later version of Unicode: the Georgian letters, U+019B, U+023F and others.
None of them is or becomes an ASCII letter or digit, so every promo code matches as before, but the
code saved on an order with such a character in it would change.

- .NET 10 build: `SiteUpperCase` upper-cases with `LegacyUpperCase`, the 1,031 characters .NET
  Framework upper-cases, in 153 runs.
- Tests: `SiteUpperCaseTests.Upper_cases_each_character_the_way_that_was_recorded` against
  `upper-case.en-US.net48.txt`: every code unit and every supplementary character, on both
  targets.

**2.3 A time in the business tests.** The fake that stands in for `SiteText` in the business
tests took its patterns from the platform's en-US, and on .NET 10 on Linux and macOS that puts a
narrow no-break space before AM and PM (Phase 1, 1). Three tests failed there (Phase 2, 3). The
fake now spells out .NET Framework's patterns. The site itself is not affected: on .NET 10 its
host installs `LegacyCulture` (Phase 1, 5).

### 3. Checked and found the same on both runtimes

- The other places the business library uses the culture: reading a quantity and a product id
  (`CartEditor`), reading an order's date (`OrderList`), writing the ship date into an e-mail
  (`OrderSubmission`) and writing an order number (`OrderNumbers`). Their tests pass on both
  targets with the platform's own en-US, and the site on .NET 10 uses `LegacyCulture`.
- Trimming a promo code or a quantity: both runtimes trim the same 24 characters (Phase 1, 4).
- Every adapter: all 76 adapter tests pass on .NET 10 on Windows and Linux, against a database
  made from the site's scripts. The adapters needed nothing else for .NET 10.

### 4. Found on the way

- **.NET Framework's own `Compare` and `GetSortKey` disagree.** For 490 of the 86,784 recorded
  pairs, comparing the two sort keys gives another answer than `Compare`:

  | Where | Pairs |
  | --- | --- |
  | A combining mark follows no letter | 419 |
  | The kana digraphs U+309F and U+30FF, which `Compare` reads as the two kana they stand for | 26 |
  | Diacritic weights add up past 255: the key keeps one byte of the sum, `Compare` the whole sum | 25 |
  | The empty string against characters that do not count: its key is empty | 19 |
  | The pair no rule explains (2.1) | 1 |

  A DataView uses `Compare`, so `LegacyTextOrder` follows `Compare`.
- **The vowel A did not join a final consonant.** Checking the numbers for this page showed it:
  a final's weight is the vowel A's (U+1161) with another last byte, and the first rule told
  vowels and finals apart by the wrong byte. A test pinned it and failed, and the rule was
  corrected: `SiteTextOrderTests.A_final_consonant_and_the_vowel_before_it_count_as_one`.
- **A test decoded the CSV export as UTF-8 on .NET 10.** `OrderCsvTests` read the file with
  `Encoding.Default`, which is the ANSI code page on .NET Framework and UTF-8 on .NET 10. The
  export writes Windows-1252 on both (Phase 1, 1). The test now decodes it as Windows-1252.
- **The adapters' tests needed what Acme.Data's tests needed** to run on .NET 10: a config file
  without `<system.data>`, and the database provider registered in code (Phase 1, 5, item 3).

### 5. Not compared

- Other Windows versions. Windows changes its sort weights from one version to the next, so
  .NET Framework itself orders some text otherwise on another Windows. The .NET 10 build gives the
  answers of the version that was recorded, everywhere.
- Other cultures than en-US, for the text order and the upper case.
- Text unlike any that was recorded. The rules were worked out from the recording and checked
  against it; a string unlike any of the 86,784 pairs may still be compared otherwise.

## Phase 4: a front end in MVVM on .NET 10

Where it was measured: CI on GitHub Actions ran the view model tests
(`tests/Acme.OrderDesk.ViewModels.Tests`) and the new front end's tests
(`tests/Acme.OrderDesk.App.Tests`) on .NET 10, Windows Server 2025 and Ubuntu, every commit,
beside the Web Forms site and its HTTP suite on .NET Framework 4.8. The front end's tests play
every golden case in `tests/golden` against the new pages with bUnit, over the app's own services
and a database made from `database/`, and compare what they record with what the Web Forms site
recorded. On macOS (arm64), where SQLite cannot load, the view model tests and the page tests over
fakes ran, and the journeys reported themselves skipped.

The front end is a Blazor Web App, every page interactive on the server, with view models written
with CommunityToolkit.Mvvm (`src/Acme.OrderDesk.ViewModels`, `src/Acme.OrderDesk.App`). What each
page shows and does, and where that went, is in `pages.md`. The pages were built simplest first:
the dashboard, the order list, one order, a new order. All 80 golden cases passed against the new
front end the first time every page existed (run 50724555134); no page needed a change for them.

### 1. A rule Phase 2 missed

- **The dashboard rounded the trend.** `Default.aspx.cs` wrote the change against last month with
  `Math.Round`, which takes a half to the even neighbour and a small fall to minus zero. That is a
  rule, so it moved to the business library first, test-first, as
  `DeskFigures.ChangeInWholePercent`: `DeskFiguresTests.The_change_in_whole_percent_takes_a_half_to_the_even_neighbour`.

### 2. What Web Forms did that no code asked for

Each of these was done by the framework or the browser, not by the site's code, so no rule
inventory listed it. The new front end does each one in a view model, with a test.

- **ASP.NET refused what a page did not offer.** Event validation refused a posted value that was
  not one of a list's options, and request validation refused text with a "<" before a letter,
  "!", "/" or "?", or a "&#", each before any of the site's code ran. The business library relies
  on both: `CustomerLookup` and `ProductLookup` read any row by its id, and nothing after them can
  ask whether an account is closed or a product discontinued, as `Customer` and `Product` do not
  say; and `OrderDetail.aspx` writes a saved promo code as HTML. A Blazor page takes whatever the
  browser sends over its connection, so without these checks nothing would stop an order for the
  closed account, or a promo code that the Web Forms page, still running on the same database,
  would serve as live markup. `WhatTheSiteRefuses` pins the Web Forms
  behavior over HTTP; `Posted` makes the same checks in the view models, and a refused value is an
  error, logged, as it was: `PostedTests`, and the `..._is_refused` tests of each view model.
- **A form post sent a line break as CR LF.** The notes were stored with CR LF because the browser
  sent them so. A text area in a Blazor page hands over what it holds, LF alone. The view model
  sends the notes as a form post did:
  `OrderEntryViewModelTests.Notes_go_with_their_line_breaks_as_a_browser_posted_them`. The golden
  journeys cannot see this: bUnit hands over the text of the case as it is.
- **Each request started the page again.** A Web Forms page was made new for every request, so
  going to `OrderDetail.aspx?id=7` from `?id=4` showed order 7, and the role switch, which
  redirected to the same address, emptied the order being entered. Blazor keeps a page when only
  its query changes. The layout makes a new page and view model on every navigation, to the same
  address too, and on every change of role: `PageTests.Switching_role_starts_the_order_again`.
- **A label without view state cleared on every postback; a hidden panel drew nothing; a change
  event came only on a change.** Every action clears the error first; `Found`, `TotalsVisible` and
  `Submitted` stand for the panels; the customer's terms are shown only when the customer changes,
  but choosing the same customer again still clears the error, as its postback did:
  `OrderEntryViewModelTests.Choosing_the_same_customer_again_clears_the_error`.
- **The export was the response.** The button's postback answered with the file. Now the view
  model hands the file to `IFileDownload`, which the app sends to the browser with a few lines of
  JavaScript (`wwwroot/download.js`). The journeys compare the file: type, name, size and lines.

### 3. Differences that stay, for the repository owner to decide

- **The role belongs to the connection, not the session.** The Web Forms site kept the role and
  the order being entered in the session: every tab of a browser shared them, a reload kept them,
  and they lasted 30 minutes after the last request. The new front end keeps them for the
  connection (`IActingRole`, `IOrderEntryCart`, scoped services): each tab has its own, and a
  reload or a new tab starts as Clerk. The order entry page made its order new on every visit
  anyway, so only the role shows the difference. Keeping it across reloads would need it stored in
  the browser; as the role is the site's stand-in for signing in, real sign-in may be the better
  answer.
- **The error page.** The site sent every user the exception and its stack trace
  (`customErrors mode="Off"`). The new front end shows "Something went wrong. It has been written
  to the log." and logs the error as `Global.asax` did: `behavior-changes.md`, Phase 4.
- **All text is encoded.** The Web Forms pages wrote some texts as HTML: the promo code on the
  order page, the promo message, the action and error texts. Blazor encodes every text. With the
  checks in 2, no text with markup gets that far, so no page shows anything differently.
- **Markup in a field when the role is switched.** The Web Forms role switch posted the whole
  form, so markup in a field brought the error page. The new page starts again and drops the
  field. Nothing is saved either way.

### 4. Comparing two front ends with one reader

The new pages keep the Web Forms addresses (`/Orders.aspx`) and control ids (`lblCount`, without
`MainContent_`), so one piece of code reads both. The HTTP suite's reader, normalizer and
comparison moved to `tests/Shared/Golden`, shared by both suites, and learned the forms a Blazor
page takes: a text area's text in a `value` attribute, `<br>` for `<br />`, `checked` and
`selected` without a value. The pages had to fit the reader in turn: a label's span on one line,
a `name` on every field.

### 5. Found on the way

- **A vulnerable package came with bUnit.** Microsoft.Extensions.Validation 10.0.13 has a
  high-severity advisory (GHSA-rqwp-67g9-2w53, a denial of service in ASP.NET Core), fixed in
  10.0.16. The test project references 10.0.16. The advisory covers the ASP.NET Core runtime below
  10.0.16 as well, so run the app on 10.0.16 or later.
- **Registering the SQLite provider loads its native library.** `SQLiteFactory`'s static
  constructor does, so on an ARM Mac the host's setup failed before any test ran. The setup is now
  in three steps (`OrderDeskHost`), and the tests that need no database run there.
- **The database scripts lived in the Web Forms project.** They moved to `database/`, so the new
  front end and the adapter tests do not need the Web Forms project.

### 6. Not compared

- A real browser. The journeys drive the pages on the server with bUnit. The connection, the
  download script and the browser's side of the bindings were not run in a browser; the smoke test
  checks that each address answers and that the scripts are served.
- The look. The reader compares texts, not positions or styles.
- Two tabs, a reload, and a session that expires (3).
- Many users at once.
