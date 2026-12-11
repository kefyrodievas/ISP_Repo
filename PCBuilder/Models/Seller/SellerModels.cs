using System.ComponentModel.DataAnnotations.Schema;

namespace PCBuilder.Models;

[Table("Akcija")]
public class Promotion
{
    [Column("Id")] public int Id { get; set; }
    [Column("Pradzios_data")] public DateTime StartDate { get; set; }
    [Column("Pabaigos_data")] public DateTime EndDate { get; set; }
    [Column("Procentai")] public double Percent { get; set; }
    [Column("FK_Kompiuterio_dalis")] public int ComputerPartId { get; set; }
}
