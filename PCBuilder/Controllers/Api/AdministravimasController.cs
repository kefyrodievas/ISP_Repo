using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models.Db;

namespace PCBuilder.Controllers.Api;

public record BlokavimoUzklausa(string? Priezastis, DateTime? PabaigosData, bool Informuoti);

public record AktyvavimoUzklausa(bool Informuoti);

public record SlepimoUzklausa(string? Priezastis);

[Authorize(Roles = "Administratorius")]
[Route("/api/administravimas")]
public class AdministravimasController(
    PcBuilderContext db,
    ILogger<AdministravimasController> logger) : ApiValdiklis
{
    private const int PriezastiesIlgis = 200;

    [HttpGet("paskyros")]
    public async Task<IActionResult> GautiPaskyras([FromQuery] string? paieska)
    {
        var query = db.Paskyros.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(paieska))
        {
            var phrase = paieska.Trim();
            query = query.Where(p =>
                p.Slapyvardis.Contains(phrase) ||
                (p.Vardas + " " + p.Pavarde).Contains(phrase) ||
                p.ElPastas.Contains(phrase));
        }

        var now = DateTime.Now;

        var accounts = await query
            .OrderBy(p => p.Slapyvardis)
            .Select(p => new
            {
                p.Id,
                p.Slapyvardis,
                p.Vardas,
                p.Pavarde,
                p.ElPastas,
                p.Role,
                p.RegistracijosData,
                p.Uzblokuota,
                BlokavimoPabaiga = p.Blokavimai
                    .Where(b => p.Uzblokuota && b.PradziosData <= now && b.PabaigosData > now)
                    .Max(b => (DateTime?)b.PabaigosData)
            })
            .ToListAsync();

        return Ok(accounts);
    }

    [HttpPost("paskyros/{id:int}/blokuoti")]
    public async Task<IActionResult> Blokuoti(int id, [FromBody] BlokavimoUzklausa request)
    {
        var reason = request.Priezastis?.Trim();
        var now = DateTime.Now;

        if (string.IsNullOrEmpty(reason))
        {
            return Klaida(400, "Nurodykite blokavimo priežastį");
        }

        if (reason.Length > PriezastiesIlgis)
        {
            return Klaida(400, $"Priežastis negali būti ilgesnė nei {PriezastiesIlgis} simbolių");
        }

        if (request.PabaigosData == null || request.PabaigosData <= now)
        {
            return Klaida(400, "Blokavimo pabaigos data turi būti ateityje");
        }

        var account = await db.Paskyros.FindAsync(id);

        if (account == null)
        {
            return Klaida(404, "Paskyra nerasta");
        }

        if (account.Uzblokuota)
        {
            return Klaida(409, "Paskyra jau užblokuota");
        }

        account.Uzblokuota = true;
        db.Blokavimai.Add(new Blokavimas
        {
            PradziosData = now,
            PabaigosData = request.PabaigosData.Value,
            Priezastis = reason,
            PaskyraId = id
        });
        await db.SaveChangesAsync();

        if (request.Informuoti)
        {
            ImituotiPranesima(account.ElPastas);
        }

        return Ok(new { pranesimas = "Būsena pakeista" });
    }

    [HttpPost("paskyros/{id:int}/aktyvuoti")]
    public async Task<IActionResult> Aktyvuoti(int id, [FromBody] AktyvavimoUzklausa request)
    {
        var account = await db.Paskyros.FindAsync(id);

        if (account == null)
        {
            return Klaida(404, "Paskyra nerasta");
        }

        if (!account.Uzblokuota)
        {
            return Klaida(409, "Paskyra jau aktyvi");
        }

        var now = DateTime.Now;
        var activeBlocks = await db.Blokavimai
            .Where(b => b.PaskyraId == id && b.PabaigosData > now)
            .ToListAsync();

        foreach (var block in activeBlocks)
        {
            block.PabaigosData = now;
        }

        account.Uzblokuota = false;
        await db.SaveChangesAsync();

        if (request.Informuoti)
        {
            ImituotiPranesima(account.ElPastas);
        }

        return Ok(new { pranesimas = "Būsena pakeista" });
    }

    [HttpGet("atsiliepimai")]
    public async Task<IActionResult> GautiAtsiliepimus()
    {
        var reviews = await db.Atsiliepimai.AsNoTracking()
            .OrderByDescending(a => a.PaskelbimoData)
            .Select(a => new
            {
                a.Id,
                Dalis = a.KompiuterioDalis.Pavadinimas,
                Autorius = a.Paskyra.Slapyvardis,
                a.Ivertinimas,
                a.Tekstas,
                a.PaskelbimoData,
                a.Busena
            })
            .ToListAsync();

        return Ok(reviews);
    }

    [HttpPost("atsiliepimai/{id:int}/slepti")]
    public async Task<IActionResult> Slepti(int id, [FromBody] SlepimoUzklausa request)
    {
        var review = await RastiAtsiliepima(id);

        if (review == null)
        {
            return Klaida(404, "Atsiliepimas nerastas");
        }

        if (review.Busena != AtsiliepimoBusena.Aktyvus && review.Busena != AtsiliepimoBusena.Redaguotas)
        {
            return Klaida(409, "Atsiliepimas jau paslėptas");
        }

        review.Busena = AtsiliepimoBusena.TrintasAdministratoriaus;
        await PerskaiciuotiReitinga(review);
        await db.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(request.Priezastis))
        {
            ImituotiPranesima(review.Paskyra.ElPastas);
        }

        return Ok(new { pranesimas = "Komentaras paslėptas" });
    }

    [HttpDelete("atsiliepimai/{id:int}")]
    public async Task<IActionResult> Trinti(int id)
    {
        var review = await RastiAtsiliepima(id);

        if (review == null)
        {
            return Klaida(404, "Atsiliepimas nerastas");
        }

        db.Atsiliepimai.Remove(review);
        await PerskaiciuotiReitinga(review);
        await db.SaveChangesAsync();

        return Ok(new { pranesimas = "Atsiliepimas ištrintas" });
    }

    private Task<Atsiliepimas?> RastiAtsiliepima(int id) =>
        db.Atsiliepimai
            .Include(a => a.Paskyra)
            .Include(a => a.KompiuterioDalis)
            .FirstOrDefaultAsync(a => a.Id == id);

    private async Task PerskaiciuotiReitinga(Atsiliepimas removed)
    {
        var average = await db.Atsiliepimai
            .Where(a => a.KompiuterioDalisId == removed.KompiuterioDalisId && a.Id != removed.Id)
            .Where(a => a.Busena == AtsiliepimoBusena.Aktyvus || a.Busena == AtsiliepimoBusena.Redaguotas)
            .AverageAsync(a => (double?)a.Ivertinimas);

        removed.KompiuterioDalis.Reitingas = (float)(average ?? 0);
    }

    private void ImituotiPranesima(string email) =>
        logger.LogInformation("Išsiųstas pranešimas {ElPastas}", email);
}
