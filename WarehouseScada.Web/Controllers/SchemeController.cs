using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseScada.Core.Entities;
using WarehouseScada.Web.Data;
using WarehouseScada.Web.Services;

namespace WarehouseScada.Web.Controllers;

[Authorize]
public sealed class SchemeController : Controller
{
    private readonly LiveValueCache _cache;
    private readonly ActuatorStateCache _actuatorCache;
    private readonly SchemeConfigService _scheme;
    private readonly IMqttCommandPublisher _mqtt;
    private readonly ApplicationDbContext _db;

    public SchemeController(
        LiveValueCache cache,
        ActuatorStateCache actuatorCache,
        SchemeConfigService scheme,
        IMqttCommandPublisher mqtt,
        ApplicationDbContext db)
    {
        _cache = cache;
        _actuatorCache = actuatorCache;
        _scheme = scheme;
        _mqtt = mqtt;
        _db = db;
    }

    public IActionResult Index()
    {
        ViewBag.Actuators = _scheme.GetActuators();
        return View(_scheme.GetSensors());
    }

    [HttpGet]
    public IActionResult Current() => Json(_cache.GetAll());

    [HttpGet]
    public IActionResult Actuators() => Json(_actuatorCache.GetAll());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanSaveReadings")]
    public async Task<IActionResult> ControlActuator(string id, string mode, bool? isOn)
    {
        var actuator = _scheme.GetActuatorById(id);
        if (actuator is null)
        {
            return BadRequest("Невідомий виконавчий механізм.");
        }

        string normalizedMode = (mode ?? "AUTO").Trim().ToUpperInvariant();
        if (normalizedMode != "AUTO" && normalizedMode != "MANUAL")
        {
            return BadRequest("Некоректний режим керування.");
        }

        string userName = User.Identity?.Name ?? "unknown";
        var command = new ActuatorCommand(normalizedMode, isOn, userName, DateTimeOffset.UtcNow);
        bool sent = await _mqtt.PublishActuatorCommandAsync(actuator.CommandTopic, command);

        string details = normalizedMode == "MANUAL"
            ? $"MANUAL -> {(isOn == true ? "УВІМК" : "ВИМК")}"
            : "AUTO (гістерезис)";

        _db.ControlAuditEvents.Add(new ControlAuditEvent
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Category = "Command",
            Actor = userName,
            Target = actuator.Name,
            Details = sent ? details : $"{details} [MQTT offline]"
        });
        await _db.SaveChangesAsync();

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            return Ok(new { ok = sent, details });
        }

        TempData["ControlMessage"] = $"{actuator.Name}: {details}";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanSaveReadings")]
    public async Task<IActionResult> SetScenario(string scenario)
    {
        string normalized = (scenario ?? "NORMAL").Trim().ToUpperInvariant();
        if (normalized is not ("NORMAL" or "ALARM_CO2" or "ALARM_COLD"))
        {
            return BadRequest("Невідомий сценарій.");
        }

        string userName = User.Identity?.Name ?? "unknown";
        bool sent = await _mqtt.PublishScenarioCommandAsync(new ScenarioCommand(normalized, userName, DateTimeOffset.UtcNow));

        _db.ControlAuditEvents.Add(new ControlAuditEvent
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Category = "Scenario",
            Actor = userName,
            Target = "Симулятор",
            Details = sent ? $"Сценарій: {normalized}" : $"Сценарій: {normalized} [MQTT offline]"
        });
        await _db.SaveChangesAsync();

        TempData["ControlMessage"] = $"Сценарій симулятора: {normalized}";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanSaveReadings")]
    public async Task<IActionResult> Save()
    {
        string userName = User.Identity?.Name ?? "unknown";
        foreach (var r in _cache.GetAll())
        {
            _db.SensorSamples.Add(new SensorSample
            {
                Topic = r.Topic,
                Value = r.Value,
                Unit = r.Unit,
                MeasuredAtUtc = r.MeasuredAtUtc,
                SavedBy = userName
            });
        }
        await _db.SaveChangesAsync();
        return RedirectToAction("History");
    }

    public async Task<IActionResult> History(string? topic, DateTime? from, DateTime? to)
    {
        var list = await QueryHistoryAsync(topic, from, to, 150);
        ViewBag.Sensors = _scheme.GetSensors();
        ViewBag.SelectedTopic = topic ?? "";
        ViewBag.From = from?.ToString("yyyy-MM-dd") ?? "";
        ViewBag.To = to?.ToString("yyyy-MM-dd") ?? "";
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(string? topic, DateTime? from, DateTime? to)
    {
        var list = await QueryHistoryAsync(topic, from, to, 2000);
        var sb = new StringBuilder();
        sb.AppendLine("Id,MeasuredAtLocal,Topic,Value,Unit,SavedBy");
        foreach (var s in list)
        {
            string dt = s.MeasuredAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
            sb.AppendLine($"{s.Id},\"{dt}\",\"{s.Topic}\",{s.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"{s.Unit}\",\"{s.SavedBy}\"");
        }
        byte[] bom = Encoding.UTF8.GetPreamble();
        byte[] body = Encoding.UTF8.GetBytes(sb.ToString());
        byte[] result = new byte[bom.Length + body.Length];
        Buffer.BlockCopy(bom, 0, result, 0, bom.Length);
        Buffer.BlockCopy(body, 0, result, bom.Length, body.Length);
        return File(result, "text/csv; charset=utf-8", "warehouse_history.csv");
    }

    private async Task<List<SensorSample>> QueryHistoryAsync(string? topic, DateTime? from, DateTime? to, int take)
    {
        var all = await _db.SensorSamples
            .OrderByDescending(s => s.Id)
            .Take(take * 3)
            .ToListAsync();

        IEnumerable<SensorSample> filtered = all;
        if (!string.IsNullOrWhiteSpace(topic))
        {
            filtered = filtered.Where(s => s.Topic == topic);
        }
        if (from.HasValue)
        {
            DateTimeOffset fromUtc = new DateTimeOffset(from.Value.Date, TimeZoneInfo.Local.GetUtcOffset(from.Value)).ToUniversalTime();
            filtered = filtered.Where(s => s.MeasuredAtUtc >= fromUtc);
        }
        if (to.HasValue)
        {
            DateTimeOffset toUtc = new DateTimeOffset(to.Value.Date.AddDays(1), TimeZoneInfo.Local.GetUtcOffset(to.Value)).ToUniversalTime();
            filtered = filtered.Where(s => s.MeasuredAtUtc < toUtc);
        }
        return filtered.Take(take).ToList();
    }
}
