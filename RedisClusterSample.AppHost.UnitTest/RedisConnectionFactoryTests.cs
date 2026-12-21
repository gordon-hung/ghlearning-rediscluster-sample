using Microsoft.Extensions.Options;

namespace RedisClusterSample.AppHost.UnitTest;

public class RedisConnectionFactoryTests
{
	[Fact]
	public void Constructor_WithoutAbortConnect_ExposesDatabaseAndDisposes()
	{
		// abortConnect=false lets the multiplexer start without a reachable Redis server.
		var options = Options.Create(new RedisOptions { ConnectionString = "127.0.0.1:1,abortConnect=false,connectTimeout=100" });

		var factory = new RedisConnectionFactory(options);

		Assert.NotNull(factory.Database);
		factory.Dispose();
		factory.Dispose();
	}

	[Fact]
	public void RedisOptions_DefaultsToLocalhost()
		=> Assert.Equal("localhost", new RedisOptions().ConnectionString);
}
