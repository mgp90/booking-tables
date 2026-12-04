using System.ComponentModel.DataAnnotations;

namespace BookingTables.Domain;

/// <summary>A game guests can book. It decides which table type is used and for how long.</summary>
public class Game : IValidatableObject
{
    public int Id { get; set; }

    [RequiredField, MaxChars(100)]
    public string Name { get; set; } = "";

    [MaxChars(500)]
    public string? Description { get; set; }

    public int TableTypeId { get; set; }

    /// <summary>The kind of table this game is played on.</summary>
    public TableType? TableType { get; set; }

    /// <summary>How long one session of this game occupies a table.</summary>
    [Between(15, 720)]
    public int DurationMinutes { get; set; } = 60;

    [Between(1, 50)]
    public int MinPlayers { get; set; } = 1;

    [Between(1, 50)]
    public int MaxPlayers { get; set; } = 4;

    /// <summary>Inactive games are hidden from guests but kept for history.</summary>
    public bool IsActive { get; set; } = true;

    public TimeSpan Duration => TimeSpan.FromMinutes(DurationMinutes);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MaxPlayers < MinPlayers)
        {
            yield return new ValidationResult(Text.T("Max players must be at least the min players."), [nameof(MaxPlayers)]);
        }
    }
}
