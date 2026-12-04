using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models.Db;

namespace PCBuilder.Controllers.Api;

[Route("/api/paieska")]
public class PaieskaController(PcBuilderContext db) : ApiValdiklis
{
    [HttpGet("dalys")]
    public async Task<IActionResult> GautiDalis(
        [FromQuery(Name = "frazė")] string? fraze,
        [FromQuery] string? kategorija,
        [FromQuery] string? gamintojas,
        [FromQuery] double? kainaNuo,
        [FromQuery] double? kainaIki,
        [FromQuery] string? jungtiesTipas,
        [FromQuery] string? rusiavimas)
    {
        if (kainaNuo > kainaIki)
        {
            return Klaida(400, "Neteisingas kainų intervalas");
        }

        var query = db.KompiuterioDalys.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(fraze))
        {
            var phrase = fraze.Trim();
            query = query.Where(d =>
                d.Pavadinimas.Contains(phrase) ||
                d.Gamintojas.Contains(phrase) ||
                d.Modelis.Contains(phrase));
        }

        if (!string.IsNullOrWhiteSpace(kategorija))
        {
            query = query.Where(d => d.Kategorija == kategorija);
        }

        if (!string.IsNullOrWhiteSpace(gamintojas))
        {
            query = query.Where(d => d.Gamintojas == gamintojas);
        }

        if (!string.IsNullOrWhiteSpace(jungtiesTipas))
        {
            query = query.Where(d => d.Jungtys.Any(j => j.JungtiesTipas.Pavadinimas == jungtiesTipas));
        }

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var rows = await query
            .Select(d => new
            {
                d.Id,
                d.Pavadinimas,
                d.Gamintojas,
                d.Modelis,
                d.Kategorija,
                d.Reitingas,
                d.PaskelbimoData,
                AtsiliepimuKiekis = d.Atsiliepimai.Count(a =>
                    a.Busena == AtsiliepimoBusena.Aktyvus || a.Busena == AtsiliepimoBusena.Redaguotas),
                Kaina = d.Kainos
                    .OrderByDescending(k => k.NustatymoData).ThenByDescending(k => k.Id)
                    .Select(k => (double?)k.Suma).FirstOrDefault(),
                Nuolaida = d.Akcijos
                    .Where(a => a.PradziosData < tomorrow && a.PabaigosData >= today)
                    .Max(a => (double?)a.Procentai),
                Nuotrauka = d.Nuotraukos
                    .OrderBy(n => n.EilesNumeris)
                    .Select(n => n.Url).FirstOrDefault()
            })
            .ToListAsync();

        var parts = rows
            .Select(d => new
            {
                d.Id,
                d.Pavadinimas,
                d.Gamintojas,
                d.Modelis,
                d.Kategorija,
                d.Reitingas,
                d.AtsiliepimuKiekis,
                d.PaskelbimoData,
                d.Kaina,
                d.Nuolaida,
                AkcijosKaina = SkaiciuotiAkcijosKaina(d.Kaina, d.Nuolaida),
                d.Nuotrauka
            })
            .Where(d => kainaNuo == null || (d.AkcijosKaina ?? d.Kaina) >= kainaNuo)
            .Where(d => kainaIki == null || (d.AkcijosKaina ?? d.Kaina) <= kainaIki);

        parts = rusiavimas switch
        {
            "kaina-didejanciai" => parts.OrderBy(d => d.AkcijosKaina ?? d.Kaina ?? double.MaxValue),
            "kaina-mazejanciai" => parts.OrderByDescending(d => d.AkcijosKaina ?? d.Kaina ?? -1),
            "reitingas" => parts.OrderByDescending(d => d.Reitingas),
            _ => parts.OrderByDescending(d => d.PaskelbimoData)
        };

        return Ok(parts);
    }

    [HttpGet("dalys/{id:int}")]
    public async Task<IActionResult> GautiDali(int id)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var part = await db.KompiuterioDalys.AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new
            {
                d.Id,
                d.Pavadinimas,
                d.Aprasymas,
                d.Gamintojas,
                d.Modelis,
                d.Svoris,
                d.Plotis,
                d.Ilgis,
                d.Gylis,
                d.SandelioKiekis,
                d.Kategorija,
                d.Reitingas,
                Kaina = d.Kainos
                    .OrderByDescending(k => k.NustatymoData).ThenByDescending(k => k.Id)
                    .Select(k => (double?)k.Suma).FirstOrDefault(),
                Nuolaida = d.Akcijos
                    .Where(a => a.PradziosData < tomorrow && a.PabaigosData >= today)
                    .Max(a => (double?)a.Procentai),
                Nuotraukos = d.Nuotraukos
                    .OrderBy(n => n.EilesNumeris)
                    .Select(n => new { n.Id, n.Url, n.Pavadinimas }).ToList(),
                Jungtys = d.Jungtys
                    .OrderBy(j => j.Id)
                    .Select(j => new { j.Id, j.JungtiesTipas.Pavadinimas, j.Kiekis }).ToList(),
                Atsiliepimai = d.Atsiliepimai
                    .Where(a => a.Busena == AtsiliepimoBusena.Aktyvus || a.Busena == AtsiliepimoBusena.Redaguotas)
                    .OrderByDescending(a => a.PaskelbimoData)
                    .Select(a => new
                    {
                        a.Id,
                        Autorius = a.Paskyra.Slapyvardis,
                        a.Tekstas,
                        a.Ivertinimas,
                        a.PaskelbimoData,
                        a.KeitimoData,
                        a.Busena
                    }).ToList()
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync();

        if (part == null)
        {
            return Klaida(404, "Kompiuterio dalis nerasta");
        }

        return Ok(new
        {
            part.Id,
            part.Pavadinimas,
            part.Aprasymas,
            part.Gamintojas,
            part.Modelis,
            part.Svoris,
            part.Plotis,
            part.Ilgis,
            part.Gylis,
            part.SandelioKiekis,
            part.Kategorija,
            part.Reitingas,
            part.Kaina,
            part.Nuolaida,
            AkcijosKaina = SkaiciuotiAkcijosKaina(part.Kaina, part.Nuolaida),
            part.Nuotraukos,
            part.Jungtys,
            part.Atsiliepimai
        });
    }

    [HttpGet("dalys/{id:int}/kainu-istorija")]
    public async Task<IActionResult> GautiKainuIstorija(
        int id,
        [FromQuery] DateTime? nuo,
        [FromQuery] DateTime? iki)
    {
        if (nuo > iki)
        {
            return Klaida(400, "Neteisingas laikotarpis");
        }

        var name = await db.KompiuterioDalys
            .Where(d => d.Id == id)
            .Select(d => d.Pavadinimas)
            .FirstOrDefaultAsync();

        if (name == null)
        {
            return Klaida(404, "Kompiuterio dalis nerasta");
        }

        var from = nuo?.Date;
        var end = iki?.Date.AddDays(1);

        var all = await db.Kainos.AsNoTracking()
            .Where(k => k.KompiuterioDalisId == id)
            .OrderBy(k => k.NustatymoData).ThenBy(k => k.Id)
            .Select(k => new { k.Id, Kaina = k.Suma, k.NustatymoData })
            .ToListAsync();

        var promotions = await db.Akcijos.AsNoTracking()
            .Where(a => a.KompiuterioDalisId == id)
            .Where(a => from == null || a.PabaigosData >= from)
            .Where(a => end == null || a.PradziosData < end)
            .OrderBy(a => a.PradziosData)
            .Select(a => new { a.Id, a.PradziosData, a.PabaigosData, a.Procentai })
            .ToListAsync();

        return Ok(new
        {
            Pavadinimas = name,
            IsVisoIrasu = all.Count,
            PradineKaina = from == null ? null : all.LastOrDefault(k => k.NustatymoData < from)?.Kaina,
            Kainos = all.Where(k =>
                (from == null || k.NustatymoData >= from) &&
                (end == null || k.NustatymoData < end)),
            Akcijos = promotions
        });
    }

    [HttpGet("filtrai")]
    public async Task<IActionResult> GautiFiltrus()
    {
        var manufacturers = await db.KompiuterioDalys
            .Select(d => d.Gamintojas).Distinct().OrderBy(g => g).ToListAsync();
        var connectors = await db.JungtiesTipai
            .Select(t => t.Pavadinimas).Distinct().OrderBy(p => p).ToListAsync();

        return Ok(new
        {
            Kategorijos = DaliesKategorija.Visos,
            Gamintojai = manufacturers,
            JungciuTipai = connectors
        });
    }

    private static double? SkaiciuotiAkcijosKaina(double? price, double? discount) =>
        price == null || discount == null ? null : Math.Round(price.Value * (1 - discount.Value / 100), 2);
}
