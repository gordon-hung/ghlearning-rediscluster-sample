namespace RedisClusterSample.AppHost.UnitTest;

public class WeatherForecastTests
{
	[Theory]
	[InlineData(0, 32)]
	[InlineData(100, 211)]
	[InlineData(-20, -3)]
	public void TemperatureF_IsConvertedFromCelsius(int celsius, int fahrenheit)
	{
		var forecast = new WeatherForecast { TemperatureC = celsius };

		Assert.Equal(fahrenheit, forecast.TemperatureF);
	}
}
