using Xunit;

// Serilog's two-stage bootstrap logger uses the process-wide static Log.Logger, and each
// WebApplicationFactory boots the real API entry point. Run host-based tests sequentially so
// two concurrent hosts cannot race on reloading or freezing that shared logger.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
