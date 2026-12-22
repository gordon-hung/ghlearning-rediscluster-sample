using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using RedisClusterSample.AppHost.Controllers;
using StackExchange.Redis;

namespace RedisClusterSample.AppHost.UnitTest;

public class StartupTests
{
	/// <summary>
	/// Hosts the real startup pipeline in memory with a substitute database, so no Redis server is contacted.
	/// </summary>
	private sealed class IsolatedAppFactory(IDatabase database) : WebApplicationFactory<StringController>
	{
		protected override void ConfigureWebHost(IWebHostBuilder builder)
			=> builder
				.UseEnvironment("Development")
				.UseSetting("ConnectionStrings:Redis", "redis.invalid:6379")
				.ConfigureTestServices(services => services.AddSingleton(database));
	}

	[Fact]
	public async Task Healthz_ReturnsHealthy()
	{
		await using var factory = new IsolatedAppFactory(Substitute.For<IDatabase>());
		using var client = factory.CreateClient();

		Assert.Equal("Healthy", await client.GetStringAsync("/healthz"));
	}

	[Fact]
	public async Task Swagger_DescribesEveryController()
	{
		await using var factory = new IsolatedAppFactory(Substitute.For<IDatabase>());
		using var client = factory.CreateClient();

		using var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));

		Assert.Equal(
			["/api/hash", "/api/list", "/api/set", "/api/sortedset", "/api/string"],
			document.RootElement.GetProperty("paths").EnumerateObject().Select(x => x.Name).Order(StringComparer.Ordinal));
	}

	[Fact]
	public async Task RedisOptions_AreReadFromTheConnectionString()
	{
		await using var factory = new IsolatedAppFactory(Substitute.For<IDatabase>());

		Assert.Equal("redis.invalid:6379", factory.Services.GetRequiredService<IOptions<RedisOptions>>().Value.ConnectionString);
	}

	[Fact]
	public async Task String_UsesTheRegisteredDatabase()
	{
		var database = Substitute.For<IDatabase>();
		database.KeyExistsAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>()).Returns(true);
		database.StringGetAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
			.Returns((RedisValue)"""[{"Date":"2026-01-02","TemperatureC":20}]""");
		await using var factory = new IsolatedAppFactory(database);
		using var client = factory.CreateClient();

		var result = await client.GetFromJsonAsync<WeatherForecast[]>("/api/string");

		var forecast = Assert.Single(result!);
		Assert.Equal(new DateOnly(2026, 1, 2), forecast.Date);
		Assert.Equal(20, forecast.TemperatureC);
	}
}
