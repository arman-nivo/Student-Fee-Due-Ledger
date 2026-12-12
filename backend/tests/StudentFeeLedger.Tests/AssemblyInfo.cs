using Xunit;

// The integration tests create a real PostgreSQL database each, so they run one after another.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
