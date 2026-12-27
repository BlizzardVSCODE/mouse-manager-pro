using Xunit;

// L (the localization catalog) keeps one process-wide language. Test classes that switch the language
// must not run at the same time as classes that read localized text, so the suite runs one test at a time.
// The whole suite takes under a second, so the lost parallelism costs nothing and removes the flake (#11).
[assembly: CollectionBehavior(DisableTestParallelization = true)]
