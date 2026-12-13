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
using System.ComponentModel.DataAnnotations;
using System.Collections.Specialized;

namespace PCBuilder.Controllers;

public record NewConnector(int id, string name, List<int> standards);

[ApiController]
[Route("/api/connector")]
public class ConnectorController(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    PcBuilderContext db,
    ILogger<OrdersController> logger): ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetConnector(int id)
    {
        var connector = db.ConnectorTypes.AsNoTracking().Select(c => new ConnectorType()
        {
            Id = c.Id,
            Name = c.Name
        }).Where(c => c.Id == id).ToList();

        if (connector == null)
        {
            return NotFound("Jungties tipas nerastas");
            // return Error(404, "Kompiuterio dalis nerasta");
        }

        return Ok(connector[0]);
    }

    [HttpPost("new")]
    public async Task<IActionResult> AddConnector([FromBody]NewConnector newConn)
    {
        var connector = new ConnectorType()
        {
            // Id = newConn.id,
            Name = newConn.name
        };
        db.ConnectorTypes.Add(connector);
        var res = await db.SaveChangesAsync();
        if(res == 0)
        {
            return Conflict("Nepavyko ikelti jungties tipo");
        }
        foreach(var std in newConn.standards)
        {
            db.ConnectorTypeStandards.Add(new ConnectorTypeStandard()
            {
                ConnectorTypeId = connector.Id,
                StandardId = std
            });
        }
        res = await db.SaveChangesAsync();
        if(res == 0)
        {
            return Conflict("Nepavyko susieti standartu su jungties tipu");
        }
        else return Ok(new { message = "Jungtis pridėta", id = connector.Id});
    }

    // [HttpGet("{id:int}/delete")]
    // public async Task<IActionResult> RemoveConnector(int id)
    // {
    //     var connector = db.ConnectorTypes.AsNoTracking().Select(c => new ConnectorType()
    //     {
    //         Id = c.Id,
    //         Name = c.Name
    //     }).Where(c => c.Id == id).ToList();


    //     if(connector == null)
    //     {
    //         return NotFound("Nerastas jungties tipas");
    //     }

    //     var partConn = db.PhysicalConnectors.AsNoTracking()
    //     .Select(c => new PhysicalConnector()
    //     {
    //         Id = c.Id,
    //         Quantity = c.Quantity,
    //         ComputerPartId = c.ComputerPartId,
    //         ConnectorTypeId = c.ConnectorTypeId
    //     }).Where(c => c.ConnectorTypeId == id).ToList();

    //     foreach(var pconn in partConn)
    //     {
    //         db.PhysicalConnectors.Remove(pconn);
    //     }
    //     var res = db.SaveChangesAsync();

    // }


   
}