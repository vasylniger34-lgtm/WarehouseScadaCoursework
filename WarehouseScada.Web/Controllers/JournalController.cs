using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseScada.Web.Data;
using WarehouseScada.Web.Security;

namespace WarehouseScada.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class JournalController : Controller
{
    private readonly ApplicationDbContext _db;

    public JournalController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.AuditEvents = await _db.ControlAuditEvents
            .OrderByDescending(e => e.Id)
            .Take(50)
            .ToListAsync();

        var logins = await _db.LoginEvents
            .OrderByDescending(e => e.Id)
            .Take(50)
            .ToListAsync();

        return View(logins);
    }
}
