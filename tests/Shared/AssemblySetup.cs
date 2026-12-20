// The libraries under test read process-wide state: the configuration file, the current culture,
// the application's base folder. Tests that change it must not overlap, so nothing runs in parallel.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]
