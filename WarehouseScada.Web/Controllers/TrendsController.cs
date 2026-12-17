using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseScada.Web.Data;
using WarehouseScada.Web.Services;

namespace WarehouseScada.Web.Controllers;

[Authorize]
public sealed class TrendsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly SchemeConfigService _scheme;

    public TrendsController(ApplicationDbContext db, SchemeConfigService scheme)
    {
        _db = db;
        _scheme = scheme;
    }

    public IActionResult Index()
    {
        return View(_scheme.GetSensors());
    }

    [HttpGet]
    public async Task<IActionResult> Data(string topic, int minutes = 60)
    {
        var sensors = _scheme.GetSensors();
        var sensor = sensors.FirstOrDefault(s => s.Topic == topic) ?? sensors.First();

        var recent = await _db.SensorSamples
            .Where(s => s.Topic == sensor.Topic)
            .OrderByDescending(s => s.Id)
            .Take(200)
            .ToListAsync();

        if (minutes > 0)
        {
            DateTimeOffset cutoff = DateTimeOffset.UtcNow.AddMinutes(-minutes);
            recent = recent.Where(s => s.MeasuredAtUtc >= cutoff).ToList();
        }

        recent.Reverse();
        return Json(new
        {
            sensor = sensor.Name,
            topic = sensor.Topic,
            max = sensor.Max,
            points = recent.Select(s => new
            {
                time = s.MeasuredAtUtc.ToLocalTime().ToString("HH:mm:ss"),
                value = s.Value,
                unit = s.Unit
            })
        });
    }
}
