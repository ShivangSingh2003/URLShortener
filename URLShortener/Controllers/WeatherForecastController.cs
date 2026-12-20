using Microsoft.AspNetCore.Mvc;
using URLShortener.Infrastructure;
using URLShortener.Application;

namespace URLShortener.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private readonly IIdGenerator _idGenerator;
        public WeatherForecastController()
        {
            _idGenerator = new SnowflakeIdGenerator();
        }
        private static readonly string[] Summaries =
        [
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        ];

        [HttpGet(Name = "GetWeatherForecast")]
        public IEnumerable<WeatherForecast> Get()
        {
            return Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = _idGenerator.GenerateNextId(1, 1, DateTime.UtcNow, new DateTime(2026, 11, 1)),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }
    }
}
