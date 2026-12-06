using System.ComponentModel.DataAnnotations.Schema;

namespace PCBuilder.Models.Db;

// Entity classes use English names; the [Table] and [Column] attributes keep the
// existing Lithuanian database schema unchanged.

[Table("Kompiuterio_dalis")]
public class ComputerPart
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pavadinimas")] public string Name { get; set; } = string.Empty;
    [Column("Aprasymas")] public string Description { get; set; } = string.Empty;
    [Column("Gamintojas")] public string Manufacturer { get; set; } = string.Empty;
    [Column("Modelis")] public string Model { get; set; } = string.Empty;
    [Column("Svoris")] public double Weight { get; set; }
    [Column("Plotis")] public double Width { get; set; }
    [Column("Ilgis")] public double Length { get; set; }
    [Column("Gylis")] public double Depth { get; set; }
    [Column("Sandelio_kiekis")] public int Stock { get; set; }
    [Column("Paskelbimo_data")] public DateTime PublishedAt { get; set; }
    [Column("Kategorija")] public string Category { get; set; } = string.Empty;
    [Column("Reitingas")] public float Rating { get; set; }
    [Column("FK_Paskyra")] public int AccountId { get; set; }

    public List<Price> Prices { get; set; } = [];
    public List<Photo> Photos { get; set; } = [];
    public List<Promotion> Promotions { get; set; } = [];
    public List<PhysicalConnector> Connectors { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];
}

[Table("Kaina")]
public class Price
{
    [Column("Id")] public int Id { get; set; }
    [Column("Kaina")] public double Amount { get; set; }
    [Column("Nustatymo_data")] public DateTime SetAt { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int ComputerPartId { get; set; }
}

[Table("Nuotrauka")]
public class Photo
{
    [Column("Id")] public int Id { get; set; }
    [Column("URL")] public string Url { get; set; } = string.Empty;
    [Column("Pavadinimas")] public string Name { get; set; } = string.Empty;
    [Column("Eiles_numeris")] public int Position { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int ComputerPartId { get; set; }
}

[Table("Akcija")]
public class Promotion
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pradzios_data")] public DateTime StartDate { get; set; }
    [Column("Pabaigos_data")] public DateTime EndDate { get; set; }
    [Column("Procentai")] public double Percent { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int ComputerPartId { get; set; }
}

[Table("Fizine_jungtis")]
public class PhysicalConnector
{
    [Column("Id")] public int Id { get; set; }
    [Column("Kiekis")] public int Quantity { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int ComputerPartId { get; set; }
    [Column("FK_Jungties_tipas")] public int ConnectorTypeId { get; set; }

    public ConnectorType ConnectorType { get; set; } = null!;
}

[Table("Jungties_tipas")]
public class ConnectorType
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pavadinimas")] public string Name { get; set; } = string.Empty;
}

[Table("Paskyra")]
public class Account
{
    [Column("Id")] public int Id { get; set; }
    [Column("Slapyvardis")] public string Username { get; set; } = string.Empty;
    [Column("Vardas")] public string FirstName { get; set; } = string.Empty;
    [Column("Pavarde")] public string LastName { get; set; } = string.Empty;
    [Column("El_Pastas")] public string Email { get; set; } = string.Empty;
    [Column("Slaptazodzio_hash_kodas")] public string PasswordHash { get; set; } = string.Empty;
    [Column("Role")] public string Role { get; set; } = string.Empty;
    [Column("Uzblokuota")] public bool IsBlocked { get; set; }
    [Column("Registracijos_data")] public DateTime RegisteredAt { get; set; }
    [Column("Paskutinio_prisijungimo_data")] public DateTime? LastLoginAt { get; set; }

    public List<AccountBlock> Blocks { get; set; } = [];
}

[Table("Blokavimas")]
public class AccountBlock
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pradzios_data")] public DateTime StartDate { get; set; }
    [Column("Pabaigos_data")] public DateTime EndDate { get; set; }
    [Column("Priezastis")] public string Reason { get; set; } = string.Empty;
    [Column("FK_Paskyra")] public int AccountId { get; set; }
}

[Table("Atsiliepimas")]
public class Review
{
    [Column("Id")] public int Id { get; set; }
    [Column("Paskelbimo_data")] public DateTime PublishedAt { get; set; }
    [Column("Keitimo_data")] public DateTime? EditedAt { get; set; }
    [Column("Tekstas")] public string Text { get; set; } = string.Empty;
    [Column("Ivertinimas")] public int Rating { get; set; }
    [Column("Atsiliepimo_busena")] public string Status { get; set; } = ReviewStatus.Active;
    [Column("FK_Paskyra")] public int AccountId { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int ComputerPartId { get; set; }

    public Account Account { get; set; } = null!;
    public ComputerPart ComputerPart { get; set; } = null!;
}

// Values stored in the database, so they stay in Lithuanian.
public static class ReviewStatus
{
    public const string Active = "Aktyvus";
    public const string Edited = "Redaguotas";
    public const string HiddenByAdmin = "Trintas_administratoriaus";
}

public static class PartCategory
{
    public static readonly string[] All =
    [
        "Procesorius",
        "Motininė plokštė",
        "Operatyvioji atmintis",
        "Vaizdo plokštė",
        "Maitinimo blokas",
        "Procesoriaus aušintuvas"
    ];
}
