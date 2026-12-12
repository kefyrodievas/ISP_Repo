using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MySqlConnector;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;

namespace PCBuilder.Controllers;

public record ComputerPartDto(int id, string name, int quantity, double price, double discount);
public record ConnectorAndItsStandards(ConnectorType connectorType, int connectorCount, IEnumerable<Standard>? standarts);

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
    
    public async Task<ComputerPart?> DeleteConfigurationPart(int id, Configuration configuration)
    {
        ComputerPart? part = await db.ComputerParts.FindAsync(id);
        if (part == null) return null;
        
        ConfigurationPart? configurationpart = await db.ConfigurationParts.Where(p => p.ConfigurationId == configuration.Id && p.PartId == id)
                                                        .FirstOrDefaultAsync();

        if (configurationpart == null) return null;
        else
        {
            configurationpart.Quantity--;
            if (configurationpart.Quantity == 0) db.ConfigurationParts.Remove(configurationpart);
            else db.ConfigurationParts.Update(configurationpart);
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
            .Join(db.ConnectorTypes, connid => connid.Id,
                conntype => conntype.Id, (connid, conntype) => new { Connector = conntype, connid.Quantity });
        
        List<ConnectorAndItsStandards> list = new List<ConnectorAndItsStandards>();

        foreach(var connector in connectors)
        {
            list.Add(new ConnectorAndItsStandards(
                connector.Connector,
                connector.Quantity,
                db.ConnectorTypeStandards.Where(s => s.ConnectorId == connector.Connector.Id)
                    .Select(s => s.StandardId)
                    .Join(db.Standards, standardid => standardid, standard => standard.Id, (standardid, standard) => standard).ToList()
            ));
        }
        return list;
        // return await db.PhysicalConnectors
        //     .AsNoTracking()
        //     .Where(p => p.ComputerPartId == part.Id)
        //     .Join(db.ConnectorTypes, connid => connid.Id,
        //         conntype => conntype.Id, (connid, conntype) => new { Connector = conntype, connid.Quantity })
        //     .Select(p => new ConnectorAndItsStandards(
        //         p.Connector,
        //         p.Quantity,
        //     db.ConnectorTypeStandards.Where(s => s.ConnectorId == p.Connector.Id)
        //             .Select(s => s.StandardId)
        //             .Join(db.Standards, standardid => standardid, standard => standard.Id, (standardid, standard) => standard).ToList()
        //     )).ToListAsync();
    }
    
}
