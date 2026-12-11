using System.ComponentModel.DataAnnotations.Schema;

namespace PCBuilder.Models;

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
