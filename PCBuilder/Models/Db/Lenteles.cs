using System.ComponentModel.DataAnnotations.Schema;

namespace PCBuilder.Models.Db;

[Table("Kompiuterio_dalis")]
public class KompiuterioDalis
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pavadinimas")] public string Pavadinimas { get; set; } = string.Empty;
    [Column("Aprasymas")] public string Aprasymas { get; set; } = string.Empty;
    [Column("Gamintojas")] public string Gamintojas { get; set; } = string.Empty;
    [Column("Modelis")] public string Modelis { get; set; } = string.Empty;
    [Column("Svoris")] public double Svoris { get; set; }
    [Column("Plotis")] public double Plotis { get; set; }
    [Column("Ilgis")] public double Ilgis { get; set; }
    [Column("Gylis")] public double Gylis { get; set; }
    [Column("Sandelio_kiekis")] public int SandelioKiekis { get; set; }
    [Column("Paskelbimo_data")] public DateTime PaskelbimoData { get; set; }
    [Column("Kategorija")] public string Kategorija { get; set; } = string.Empty;
    [Column("Reitingas")] public float Reitingas { get; set; }
    [Column("FK_Paskyra")] public int PaskyraId { get; set; }

    public List<Kaina> Kainos { get; set; } = [];
    public List<Nuotrauka> Nuotraukos { get; set; } = [];
    public List<Akcija> Akcijos { get; set; } = [];
    public List<FizineJungtis> Jungtys { get; set; } = [];
    public List<Atsiliepimas> Atsiliepimai { get; set; } = [];
}

[Table("Kaina")]
public class Kaina
{
    [Column("Id")] public int Id { get; set; }
    [Column("Kaina")] public double Suma { get; set; }
    [Column("Nustatymo_data")] public DateTime NustatymoData { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int KompiuterioDalisId { get; set; }
}

[Table("Nuotrauka")]
public class Nuotrauka
{
    [Column("Id")] public int Id { get; set; }
    [Column("URL")] public string Url { get; set; } = string.Empty;
    [Column("Pavadinimas")] public string Pavadinimas { get; set; } = string.Empty;
    [Column("Eiles_numeris")] public int EilesNumeris { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int KompiuterioDalisId { get; set; }
}

[Table("Akcija")]
public class Akcija
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pradzios_data")] public DateTime PradziosData { get; set; }
    [Column("Pabaigos_data")] public DateTime PabaigosData { get; set; }
    [Column("Procentai")] public double Procentai { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int KompiuterioDalisId { get; set; }
}

[Table("Fizine_jungtis")]
public class FizineJungtis
{
    [Column("Id")] public int Id { get; set; }
    [Column("Kiekis")] public int Kiekis { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int KompiuterioDalisId { get; set; }
    [Column("FK_Jungties_tipas")] public int JungtiesTipasId { get; set; }

    public JungtiesTipas JungtiesTipas { get; set; } = null!;
}

[Table("Jungties_tipas")]
public class JungtiesTipas
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pavadinimas")] public string Pavadinimas { get; set; } = string.Empty;
}

[Table("Paskyra")]
public class Paskyra
{
    [Column("Id")] public int Id { get; set; }
    [Column("Slapyvardis")] public string Slapyvardis { get; set; } = string.Empty;
    [Column("Vardas")] public string Vardas { get; set; } = string.Empty;
    [Column("Pavarde")] public string Pavarde { get; set; } = string.Empty;
    [Column("El_Pastas")] public string ElPastas { get; set; } = string.Empty;
    [Column("Slaptazodzio_hash_kodas")] public string SlaptazodzioHashKodas { get; set; } = string.Empty;
    [Column("Role")] public string Role { get; set; } = string.Empty;
    [Column("Uzblokuota")] public bool Uzblokuota { get; set; }
    [Column("Registracijos_data")] public DateTime RegistracijosData { get; set; }
    [Column("Paskutinio_prisijungimo_data")] public DateTime? PaskutinioPrisijungimoData { get; set; }

    public List<Blokavimas> Blokavimai { get; set; } = [];
}

[Table("Blokavimas")]
public class Blokavimas
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pradzios_data")] public DateTime PradziosData { get; set; }
    [Column("Pabaigos_data")] public DateTime PabaigosData { get; set; }
    [Column("Priezastis")] public string Priezastis { get; set; } = string.Empty;
    [Column("FK_Paskyra")] public int PaskyraId { get; set; }
}

[Table("Atsiliepimas")]
public class Atsiliepimas
{
    [Column("Id")] public int Id { get; set; }
    [Column("Paskelbimo_data")] public DateTime PaskelbimoData { get; set; }
    [Column("Keitimo_data")] public DateTime? KeitimoData { get; set; }
    [Column("Tekstas")] public string Tekstas { get; set; } = string.Empty;
    [Column("Ivertinimas")] public int Ivertinimas { get; set; }
    [Column("Atsiliepimo_busena")] public string Busena { get; set; } = AtsiliepimoBusena.Aktyvus;
    [Column("FK_Paskyra")] public int PaskyraId { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int KompiuterioDalisId { get; set; }

    public Paskyra Paskyra { get; set; } = null!;
    public KompiuterioDalis KompiuterioDalis { get; set; } = null!;
}

public static class AtsiliepimoBusena
{
    public const string Aktyvus = "Aktyvus";
    public const string Redaguotas = "Redaguotas";
    public const string TrintasAdministratoriaus = "Trintas_administratoriaus";
}

public static class DaliesKategorija
{
    public static readonly string[] Visos =
    [
        "Procesorius",
        "Motininė plokštė",
        "Operatyvioji atmintis",
        "Vaizdo plokštė",
        "Maitinimo blokas",
        "Procesoriaus aušintuvas"
    ];
}
