using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseScada.Web.Notifications;

namespace WarehouseScada.Web.Controllers;

[Authorize(Policy = "CanConfigure")]
public sealed class NotificationsController : Controller
{
    private readonly NotificationService _notifications;

    public NotificationsController(NotificationService notifications)
    {
        _notifications = notifications;
    }

    public IActionResult Index() => View(_notifications.Channels);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Test()
    {
        string text = "Тестове повідомлення SCADA складського комплексу. Надіслав: " + User.Identity?.Name;
        int configured = _notifications.Channels.Count(c => c.IsConfigured);
        int delivered = await _notifications.SendAsync(text);
        TempData["Message"] = $"Доставлено через {delivered} з {configured} налаштованих каналів.";
        return RedirectToAction("Index");
    }
}
