using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseScada.Core.Control;
using WarehouseScada.Core.Entities;
using WarehouseScada.Web.Data;
using WarehouseScada.Web.Services;

namespace WarehouseScada.Web.Controllers;

[Authorize(Policy = "CanConfigure")]
public sealed class SettingsController : Controller
{
    private readonly SchemeConfigService _scheme;
    private readonly IMqttCommandPublisher _mqtt;
    private readonly ApplicationDbContext _db;

    public SettingsController(
        SchemeConfigService scheme,
        IMqttCommandPublisher mqtt,
        ApplicationDbContext db)
    {
        _scheme = scheme;
        _mqtt = mqtt;
        _db = db;
    }

    public IActionResult Index()
    {
        ViewBag.Actuators = _scheme.GetActuators();
        return View(_scheme.GetSensors());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateMax(string topic, double max)
    {
        if (max < -50 || max > 2000)
        {
            TempData["Message"] = "Аварійний поріг має бути в діапазоні [-50; 2000].";
            return RedirectToAction("Index");
        }

        if (_scheme.UpdateMax(topic, max))
        {
            string userName = User.Identity?.Name ?? "unknown";
            _db.ControlAuditEvents.Add(new ControlAuditEvent
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Category = "Threshold",
                Actor = userName,
                Target = topic,
                Details = $"Поріг аварії: {max}"
            });
            await _db.SaveChangesAsync();
            TempData["Message"] = $"Поріг {max} збережено користувачем {userName}.";
        }
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSetpoint(string id, double onLevel, double offLevel)
    {
        var act = _scheme.GetActuatorById(id);
        if (act is null)
        {
            TempData["Message"] = "Виконавчий механізм не знайдено.";
            return RedirectToAction("Index");
        }

        var (isValid, error) = HysteresisEvaluator.ValidateSetpoints(onLevel, offLevel, act.OnWhenAbove, act.MinRange, act.MaxRange);
        if (!isValid)
        {
            TempData["Message"] = error;
            return RedirectToAction("Index");
        }

        string userName = User.Identity?.Name ?? "unknown";
        _scheme.UpdateActuatorSetpoints(id, onLevel, offLevel);
        bool sent = await _mqtt.PublishSetpointCommandAsync(
            act.SetpointTopic,
            new SetpointCommand(onLevel, offLevel, userName, DateTimeOffset.UtcNow));

        _db.ControlAuditEvents.Add(new ControlAuditEvent
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Category = "Setpoint",
            Actor = userName,
            Target = act.Name,
            Details = sent ? $"On={onLevel}, Off={offLevel} {act.Unit}" : $"On={onLevel}, Off={offLevel} [MQTT offline]"
        });
        await _db.SaveChangesAsync();

        TempData["Message"] = $"Уставки для {act.Name} оновлено (On={onLevel}, Off={offLevel} {act.Unit}).";
        return RedirectToAction("Index");
    }
}
