using System.Text.Json;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using NSubstitute;

using RedisClusterSample.AppHost.Controllers;

using StackExchange.Redis;

namespace RedisClusterSample.AppHost.UnitTest.Controllers;

public class RedisControllerTests
{
	private static readonly WeatherForecast[] Stored =
	[
		new() { Date = new DateOnly(2026, 1, 3), TemperatureC = 30 },
		new() { Date = new DateOnly(2026, 1, 1), TemperatureC = 10 },
		new() { Date = new DateOnly(2026, 1, 2), TemperatureC = 20 },
	];

	private static IDatabase CreateDatabase(bool keyExists)
	{
		var database = Substitute.For<IDatabase>();
		database.KeyExistsAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>()).Returns(keyExists);
		return database;
	}

	private static T WithContext<T>(T controller) where T : ControllerBase
	{
		controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
		return controller;
	}

	private static async Task<List<WeatherForecast>> ToListAsync(IAsyncEnumerable<WeatherForecast> source)
	{
		var list = new List<WeatherForecast>();
		await foreach (var item in source)
		{
			list.Add(item);
		}
		return list;
	}

	private static RedisValue Json(WeatherForecast forecast) => JsonSerializer.Serialize(forecast);

	private static int CallCount(IDatabase database, string method)
		=> database.ReceivedCalls().Count(call => call.GetMethodInfo().Name == method);

	[Fact]
	public async Task String_WhenKeyMissing_GeneratesAndStoresFiveForecasts()
	{
		var database = CreateDatabase(keyExists: false);

		var result = await ToListAsync(WithContext(new StringController(database)).GetAsync());

		Assert.Equal(5, result.Count);
		Assert.Equal(1, CallCount(database, nameof(IDatabase.StringSetAsync)));
		Assert.Equal(0, CallCount(database, nameof(IDatabase.StringGetAsync)));
		await database.Received(1).KeyExistsAsync("StringController:GetAsync", Arg.Any<CommandFlags>());
	}

	[Fact]
	public async Task String_WhenKeyExists_ReturnsCachedForecasts()
	{
		var database = CreateDatabase(keyExists: true);
		database.StringGetAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>()).Returns((RedisValue)JsonSerializer.Serialize(Stored));

		var result = await ToListAsync(WithContext(new StringController(database)).GetAsync());

		Assert.Equal(Stored.Select(f => f.Date), result.Select(f => f.Date));
		Assert.Equal(0, CallCount(database, nameof(IDatabase.StringSetAsync)));
	}

	[Fact]
	public async Task Hash_WhenKeyMissing_StoresForecastsAndSetsExpiry()
	{
		var database = CreateDatabase(keyExists: false);
		database.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>()).Returns([]);

		await ToListAsync(WithContext(new HashController(database)).GetAsync());

		Assert.Equal(1, CallCount(database, nameof(IDatabase.HashSetAsync)));
		Assert.Equal(1, CallCount(database, nameof(IDatabase.KeyExpireAsync)));
	}

	[Fact]
	public async Task Hash_ReturnsEntriesOrderedByFieldAndSkipsEmptyValues()
	{
		var database = CreateDatabase(keyExists: true);
		database.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>()).Returns(
		[
			new HashEntry(2, Json(Stored[0])),
			new HashEntry(0, Json(Stored[1])),
			new HashEntry(3, RedisValue.EmptyString),
			new HashEntry(1, Json(Stored[2])),
		]);

		var result = await ToListAsync(WithContext(new HashController(database)).GetAsync());

		Assert.Equal([10, 20, 30], result.Select(f => f.TemperatureC));
		Assert.Equal(0, CallCount(database, nameof(IDatabase.HashSetAsync)));
	}

	[Fact]
	public async Task List_WhenKeyMissing_PushesFiveForecasts()
	{
		var database = CreateDatabase(keyExists: false);
		database.ListRangeAsync(Arg.Any<RedisKey>(), Arg.Any<long>(), Arg.Any<long>(), Arg.Any<CommandFlags>()).Returns([]);

		await ToListAsync(WithContext(new ListController(database)).GetAsync());

		Assert.Equal(5, CallCount(database, nameof(IDatabase.ListRightPushAsync)));
		Assert.Equal(1, CallCount(database, nameof(IDatabase.KeyExpireAsync)));
	}

	[Fact]
	public async Task List_ReturnsItemsInListOrder()
	{
		var database = CreateDatabase(keyExists: true);
		database.ListRangeAsync(Arg.Any<RedisKey>(), Arg.Any<long>(), Arg.Any<long>(), Arg.Any<CommandFlags>())
			.Returns(Stored.Select(Json).ToArray());

		var result = await ToListAsync(WithContext(new ListController(database)).GetAsync());

		Assert.Equal([30, 10, 20], result.Select(f => f.TemperatureC));
	}

	[Fact]
	public async Task Set_WhenKeyMissing_AddsFiveMembers()
	{
		var database = CreateDatabase(keyExists: false);
		database.SetMembersAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>()).Returns([]);

		await ToListAsync(WithContext(new SetController(database)).GetAsync());

		Assert.Equal(5, CallCount(database, nameof(IDatabase.SetAddAsync)));
	}

	[Fact]
	public async Task Set_ReturnsMembersOrderedByDateAndSkipsEmptyValues()
	{
		var database = CreateDatabase(keyExists: true);
		database.SetMembersAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
			.Returns([.. Stored.Select(Json), RedisValue.EmptyString]);

		var result = await ToListAsync(WithContext(new SetController(database)).GetAsync());

		Assert.Equal([10, 20, 30], result.Select(f => f.TemperatureC));
	}

	[Fact]
	public async Task SortedSet_WhenKeyMissing_AddsFiveMembers()
	{
		var database = CreateDatabase(keyExists: false);
		database.SortedSetRandomMembersAsync(Arg.Any<RedisKey>(), Arg.Any<long>(), Arg.Any<CommandFlags>()).Returns([]);

		await ToListAsync(WithContext(new SortedSetController(database)).GetAsync());

		Assert.Equal(5, CallCount(database, nameof(IDatabase.SortedSetAddAsync)));
	}

	[Fact]
	public async Task SortedSet_ReturnsRandomMembersOrderedByDate()
	{
		var database = CreateDatabase(keyExists: true);
		database.SortedSetRandomMembersAsync(Arg.Any<RedisKey>(), Arg.Any<long>(), Arg.Any<CommandFlags>())
			.Returns(Stored.Select(Json).ToArray());

		var result = await ToListAsync(WithContext(new SortedSetController(database)).GetAsync());

		Assert.Equal([10, 20, 30], result.Select(f => f.TemperatureC));
		await database.Received(1).SortedSetRandomMembersAsync("SortedSetController:GetAsync", 5, Arg.Any<CommandFlags>());
	}
}
