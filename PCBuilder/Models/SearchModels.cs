using System.ComponentModel.DataAnnotations.Schema;

namespace PCBuilder.Models;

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
    public List<ConnectorTypeStandard> Standards { get; set; } = [];
}

[Table("Standartas")]
public class Standard
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pavadinimas")] public string Name { get; set; } = string.Empty;
}

[Table("Jungties_tipo_standartas")]
public class ConnectorTypeStandard
{
    [Column("Id")] public int Id { get; set; }
    [Column("FK_Jungties_tipas")] public int ConnectorTypeId { get; set; }
    [Column("FK_Standartas")] public int StandardId { get; set; }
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
