using System.ComponentModel.DataAnnotations.Schema;

namespace PCBuilder.Models;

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
