using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MySqlConnector;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;

namespace PCBuilder.Controllers;

public class ComputerPartController(PcBuilderContext db) : ControllerBase
{
    public async Task<IEnumerable<ComputerPart>> GetConfigurationParts(Configuration configuration)
    {
        return await db.ConfigurationParts.AsNoTracking().Where(p => p.ConfigurationId == configuration.Id)
        .Join(db.ComputerParts, cpart => cpart.PartId, part => part.Id, (cpart, part) => part)
        .ToListAsync();
    }
    
    public async Task<ComputerPart?> PutConfigurationPart(int id, Configuration configuration)
    {
        ComputerPart? part = await db.ComputerParts.FindAsync(id);
        if (part == null) return null;

        ConfigurationPart? configurationpart = await db.ConfigurationParts.Where(p => p.ConfigurationId == configuration.Id && p.PartId == id)
                                                        .FirstOrDefaultAsync();

        if (configurationpart == null)
        {
            db.ConfigurationParts.Add(new ConfigurationPart {
                Quantity = 1,
                ConfigurationId = configuration.Id,
                PartId = id } );
        }
        else
        {
            configurationpart.Quantity++;
            db.ConfigurationParts.Update(configurationpart);
        }

        await db.SaveChangesAsync();
        return part;
    }
    
    public async Task<ComputerPart?> DeleteConfigurationPart(int id, Configuration configuration, bool all = false)
    {
        ComputerPart? part = await db.ComputerParts.FindAsync(id);
        if (part == null) return null;
        
        ConfigurationPart? configurationpart = await db.ConfigurationParts.Where(p => p.ConfigurationId == configuration.Id && p.PartId == id)
                                                        .FirstOrDefaultAsync();

        if (configurationpart == null) return null;
        else
        {
            if (all)
            {
                db.ConfigurationParts.Remove(configurationpart);
            }
            else
            {
                configurationpart.Quantity--;
                if (configurationpart.Quantity == 0) db.ConfigurationParts.Remove(configurationpart);
                else db.ConfigurationParts.Update(configurationpart);
            }
        }

        await db.SaveChangesAsync();
        return part;
    }

    public async Task<int> GetPartAmount(Configuration configuration, ComputerPart part)
    {
        return await db.ConfigurationParts.AsNoTracking().Where(p => p.ConfigurationId == configuration.Id && p.PartId == part.Id)
            .Select(p => p.Quantity).FirstOrDefaultAsync();
    }

    public async Task<List<ConnectorAndItsStandards>> GetConnectorTypesAndCount(ComputerPart part)
    {
        var connectors = db.PhysicalConnectors
            .AsNoTracking()
            .Where(p => p.ComputerPartId == part.Id)
            .Join(db.ConnectorTypes, connid => connid.ConnectorTypeId,
                conntype => conntype.Id, (connid, conntype) => new { Connector = conntype, connid.Quantity });
        
        List<ConnectorAndItsStandards> list = new List<ConnectorAndItsStandards>();
        List<Standard> standards = db.Standards.AsNoTracking().ToList();
        List<ConnectorTypeStandard> connectortypestandards = db.ConnectorTypeStandards.AsNoTracking().ToList();

        foreach(var connector in connectors)
        {
            list.Add(new ConnectorAndItsStandards(
                connector.Connector,
                connector.Quantity,
                connectortypestandards
                    .Where(s => s.ConnectorTypeId == connector.Connector.Id)
                    .Select(s => s.StandardId)
                    .Join(standards, standardid => standardid, standard => standard.Id, (standardid, standard) => standard).ToList()
            ));
        }
        return list;
    }
    
}
