using System.Globalization;
using System.Reflection.Metadata.Ecma335;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public record ConfigurationDto(int id, string name, string description, double price, IEnumerable<ComputerPartDto>? parts);
public record PostPutConfigurationDto(string name, string description, double price);

[Route("/api/configurations")]
[Authorize(Roles = "Pirkėjas")]
public class ConfigurationController(PcBuilderContext db) : ControllerBase
{
    private readonly ComputerPartController _computerPartController = new(db);
    private readonly PriceController _priceController = new(db);
    private readonly DiscountController _discountController = new(db);
    
    // [HttpGet("")]
    // public async Task<IActionResult> GetConfigurations()
    // { 
    //     Console.Write(BuyerAccountId);
    //     return Ok(db.Configurations.AsNoTracking()
    //         .Where(c => c.AccountId == BuyerAccountId)
    //         .Select(c => new ConfigurationDto(
    //             c.Id,
    //             c.Name,
    //             c.Description,
    //             c.Price,
    //              _computerPartController.GetConfigurationParts(c).Result
    //                 .Select(part => new ComputerPartDto(
    //                     part.Id,
    //                     part.Name,
    //                     _computerPartController.GetPartAmount(c, part).Result,
    //                     _priceController.GetNewestComputerPartPrice(part).Result,
    //                     _discountController.GetNewestComputerPartDiscount(part).Result
    //                 ))
    //         )));
    // }

    [HttpGet("")]
    public async Task<IActionResult> GetConfigurations()
    {
        List<Configuration> configurations = await db.Configurations
                                        .AsNoTracking()
                                        .Where(c => c.AccountId == BuyerAccountId)
                                        .ToListAsync();

        var result = new List<ConfigurationDto>();

        foreach (var c in configurations)
        {
            IEnumerable<ComputerPart> parts = await _computerPartController.GetConfigurationParts(c);
            List<ComputerPartDto> partDtos = new List<ComputerPartDto>();

            foreach (var part in parts)
                partDtos.Add(new ComputerPartDto(part.Id, part.Name, 0, 0, 0));

            result.Add(new ConfigurationDto(c.Id, c.Name, c.Description, c.Price, partDtos));
        }

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetConfiguration(int id)
    {
        Configuration? configuration = await db.Configurations
                                                .AsNoTracking()
                                                .Where(c => c.Id == id && c.AccountId == BuyerAccountId)
                                                .FirstOrDefaultAsync();
        if (configuration == null) return NotFound("Komplektacija nerasta");

        return Ok(new ConfigurationDto(id,
            configuration.Name,
            configuration.Description,
            configuration.Price,
            _computerPartController.GetConfigurationParts(configuration).Result
                        .Select(part => new ComputerPartDto(
                        part.Id,
                        part.Name,
                        _computerPartController.GetPartAmount(configuration, part).Result,
                        _priceController.GetNewestComputerPartPrice(part).Result,
                        _discountController.GetNewestComputerPartDiscount(part).Result
                    )))
        );
    }

    [HttpGet("{id:int}/compatibility")]
    public async Task<IActionResult> CheckCompatibility(int id)
    {
        Configuration? configuration = await db.Configurations
            .AsNoTracking()
            .Where(c => c.Id == id && c.AccountId == BuyerAccountId)
            .FirstOrDefaultAsync();
        if (configuration == null) return NotFound("Komplektacija nerasta");

        IEnumerable<ComputerPart> parts = await _computerPartController.GetConfigurationParts(configuration);

        List<List<ConnectorAndItsStandards>> result = new List<List<ConnectorAndItsStandards>>();

        // foreach(ComputerPart part in parts) {
        //     List<ConnectorAndItsStandards> connectors = await _computerPartController.GetConnectorTypesAndCount(part);
        // }

        // parts.Result.Select(p => _computerPartController.GetConnectorTypesAndCount(p).Result);
        
        // Task<IEnumerable<ConnectorAndItsStandards>> result = _computerPartController.GetConnectorTypesAndCount();
        return Ok(result);
    }

    [HttpPost("")]
    public async Task<IActionResult> PostConfiguration([FromBody] PostPutConfigurationDto dto)
    {
        Configuration configuration = new Configuration
            { Name = dto.name, Description = dto.description, Price = dto.price, AccountId = BuyerAccountId };
        await db.Configurations.AddAsync(configuration);
        await db.SaveChangesAsync();
        return Ok(new ConfigurationDto(configuration.Id, configuration.Name, configuration.Description, configuration.Price, null));
    }
    
    [HttpPut("{id:int}")]
    public async Task<IActionResult> PutConfiguration(int id, [FromBody] PostPutConfigurationDto dto)
    {
        Configuration? configuration = await db.Configurations.FindAsync(id);
        if (configuration == null) return NotFound("Komplektacija nerasta");
        if (configuration.AccountId != BuyerAccountId) 
            return Forbid("Draudžiama redaguoti ne savo komplektaciją");
        
        configuration.Name = dto.name;
        configuration.Description = dto.description;
        configuration.Price = dto.price;
        db.Configurations.Update(configuration);
        await db.SaveChangesAsync();
        return Ok(new ConfigurationDto(configuration.Id, configuration.Name, configuration.Description, configuration.Price, null));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteConfiguration(int id)
    {
        Configuration? configuration = await db.Configurations.FindAsync(id);
        if (configuration == null) return NotFound("Komplektacija nerasta");
        if (configuration.AccountId != BuyerAccountId) 
            return Forbid("Draudžiama trinti ne savo komplektaciją");
        
        db.Configurations.Remove(configuration);
        await db.SaveChangesAsync();
        return Ok("Komplektacija pašalinta");
    }
    
    [HttpPut("{id:int}/part/{pid:int}")]
    public async Task<IActionResult> PutConfigurationPart(int id, int pid)
    {
        Configuration? configuration = await db.Configurations.FindAsync(id);
        if (configuration == null) return NotFound("Komplektacija nerasta");
        if (configuration.AccountId != BuyerAccountId) 
            return Forbid("Draudžiama redaguoti ne savo komplektaciją");

        Task<ComputerPart?> result = _computerPartController.PutConfigurationPart(pid, configuration);
        if (result.Result == null) return NotFound("Kompiuterio dalis nerasta");
        
        return Ok("Kompiuterio dalis pridėta iš komplektacijos");
    }
    
    [HttpDelete("{id:int}/part/{pid:int}")]
    public async Task<IActionResult> DeleteConfigurationPart(int id, int pid)
    {
        Configuration? configuration = await db.Configurations.FindAsync(id);
        if (configuration == null) return NotFound("Komplektacija nerasta");
        if (configuration.AccountId != BuyerAccountId) 
            return Forbid("Draudžiama redaguoti ne savo komplektaciją");

        Task<ComputerPart?> result = _computerPartController.DeleteConfigurationPart(pid, configuration);
        if (result.Result == null) return NotFound("Kompiuterio dalis komplektacijoje nerasta");
        
        // configuration.ComputerParts.Remove(result.Result);
        // await db.SaveChangesAsync();
        return Ok("Kompiuterio dalis pašalinta iš komplektacijos");
    }
    
    private int BuyerAccountId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        CultureInfo.InvariantCulture);
}
