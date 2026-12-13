using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[Route("/api/configurations")]
[Authorize(Roles = "Pirkėjas")]
public class ConfigurationController(PcBuilderContext db, IWebHostEnvironment environment) : ControllerBase
{
    private readonly ComputerPartController _computerPartController = new(db);
    private readonly PriceController _priceController = new(db);
    private readonly DiscountController _discountController = new(db);
    private readonly string criteriaFile = Path.Combine(environment.ContentRootPath, "Other", "Database", "criteria.txt");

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
        if (configuration == null) return NotFound("Komplektacija nerasta arba yra neprieinama");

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

        List<ComputerPart> parts = (await _computerPartController.GetConfigurationParts(configuration)).ToList();

        List<List<ConnectorAndItsStandards>> standards = new List<List<ConnectorAndItsStandards>>();

        foreach(ComputerPart part in parts) {
            standards.Add(await _computerPartController.GetConnectorTypesAndCount(part));
        }

        List<List<string>> incompatibilityList = new List<List<string>>();

        if (System.IO.File.Exists(criteriaFile))
        {
            string[,] criteria;
            string[] allCriteria = System.IO.File.ReadAllLines(criteriaFile);
            criteria = new string[allCriteria.Length,2];
            int ind = 0;
            foreach(string criterion in allCriteria)
            {
                string[] lineparts = criterion.Split(" ");
                criteria[ind, 0] = lineparts[0];
                criteria[ind, 1] = lineparts[1];
                ind++;
            }

            for (int j = 0; j < criteria.GetLength(0); j++)
            {
                List<ComputerPart> parts1 = new List<ComputerPart>();
                List<ComputerPart> parts2 = new List<ComputerPart>();
                List<List<ConnectorAndItsStandards>> standards1 = new List<List<ConnectorAndItsStandards>>();
                List<List<ConnectorAndItsStandards>> standards2 = new List<List<ConnectorAndItsStandards>>();
                for (int i = 0; i < parts.Count(); i++)
                {
                    if (parts[i].Category.ToLower().Contains(criteria[j, 0].ToLower()))
                    {
                        parts1.Add(parts[i]);
                        standards1.Add(standards[i]);
                    }
                    else if (parts[i].Category.ToLower().Contains(criteria[j, 1].ToLower()))
                    {
                        parts2.Add(parts[i]);
                        standards2.Add(standards[i]);
                    }
                }

                if (parts1.Count() != 0 && parts2.Count() != 0)
                {
                    HashSet<Standard> flattened2 = new HashSet<Standard>(standards2.SelectMany(part => part)
                                                                    .SelectMany(part => part.standards));

                    for (int i = 0; i < parts1.Count(); i++)
                    {
                        HashSet<Standard> flattened1 = new HashSet<Standard>(standards1[i].SelectMany(connector => connector.standards));
                        bool found = false;
                        foreach(Standard standard in flattened1)
                        {
                            if (flattened2.Count(s => s.Name == standard.Name) > 0)
                            {
                                found = true;
                                break;
                            }
                        }
                        if (!found) incompatibilityList.Add(new List<string> {parts1[i].Name, parts2[0].Category, parts2[0].Category + " neturi tinkamos jungties"});
                    }
                }
            }
        }
        else return UnprocessableEntity("Įvyko klaida.");

        return Ok(incompatibilityList);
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
        
        IEnumerable<ComputerPart> parts = await _computerPartController.GetConfigurationParts(configuration);
        foreach(ComputerPart part in parts)
        {
            await _computerPartController.DeleteConfigurationPart(part.Id, configuration, true);
        }
        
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
        
        return Ok("Kompiuterio dalis pašalinta iš komplektacijos");
    }
    
    private int BuyerAccountId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        CultureInfo.InvariantCulture);
}
