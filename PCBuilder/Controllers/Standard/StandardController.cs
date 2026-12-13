using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public record StandardRecord(int id, string name);
public record StandardListRecord(List<StandardRecord> std_list);

[ApiController]
[Route("/api/standards")]
public class StandardController(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    PcBuilderContext db,
    ILogger<OrdersController> logger): ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetStandards()
    {
        List<StandardRecord> std_list = new List<StandardRecord>();
        var standards = db.Standards.AsNoTracking().ToList();        
        foreach(var std in standards)
        {
            std_list.Add(new StandardRecord(std.Id, std.Name));
        }
        return Ok(new StandardListRecord(std_list));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetStandard(int id)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var standard = db.Standards.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Id,
                s.Name})
                .Where(s => s.Id == id)
                .ToList()[0];
        if (standard == null)
        {
            return NotFound("Standartas nerastas");
            // return Error(404, "Kompiuterio dalis nerasta");
        }

        return Ok(new
        {
            standard.Id,
            standard.Name
        });
    }
}