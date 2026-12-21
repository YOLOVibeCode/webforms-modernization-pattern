# The recording behind LegacyTextOrder.txt

Phase 3 needed the order of text .NET Framework gives, on .NET 10, where ICU gives another
(`docs/modernization/findings.md`, Phase 3, 2.1). These are the files that made the table
`src/Acme.OrderDesk.Adapters/Net10/LegacyTextOrder.txt`. The table is checked in. These are only for
making it again, for another culture or another version of Windows, and they are the working files as
they were used. Nothing here is built, tested or run by CI.

| File | What it does |
| --- | --- |
| `RecordNls.cs` | An xUnit test that writes what .NET Framework 4.8 answers under en-US, ignoring case, kana type and width: the sort key of every UTF-16 code unit alone and next to an "a", the keys of the scripts whose characters act on each other, 40,000 random strings, the order a DataView gives 115 names, and the upper case of every character. |
| `emu2.py`, `emu3.py` | Read that recording and work out what each code unit adds to a sort key. Run on its own, each checks itself against the recorded keys: `python3 emu3.py nls/corpus.txt`. |
| `gen_table.py` | Writes the table from what they found. |
| `emu6.py` | The comparison in Python, read from the table. The C# `LegacyTextOrder` was ported from it. It gives the recorded answer for all 638 pairs in `tests/Recorded/text-order.en-US.net48.txt`. |

## Making the table again

1. Copy `RecordNls.cs` into `tests/Acme.OrderDesk.Business.Tests` and run that project on .NET
   Framework 4.8 on Windows. CI does it: push a throwaway branch and start the workflow. The
   recording is in `actual/nls`, which the run keeps in its `test-results-and-packages` artifact.
   Do not merge the copy.
2. In a folder with that `nls` folder in it, run
   `python3 path/to/tools/nls/gen_table.py LegacyTextOrder.txt header.txt`, where `header.txt` holds
   the comment lines at the top of the checked-in table. Leave it out for the entries alone.
3. Run the adapter tests on both targets against the new table.

The recording runs to hundreds of thousands of lines, so it is not in the repository. `findings.md`,
Phase 3, says what it holds and what the table leaves out.
