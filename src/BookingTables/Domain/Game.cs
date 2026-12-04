using System.ComponentModel.DataAnnotations;

namespace BookingTables.Domain;

/// <summary>A game guests can book. It decides which table type is used and for how long.</summary>
public class Game : IValidatableObject
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string? Description { get; set; }

    public TableType RequiredTableType { get; set; }

    /// <summary>How long one session of this game occupies a table.</summary>
    [Range(15, 720)]
    public int DurationMinutes { get; set; } = 60;

    [Range(1, 50)]
    public int MinPlayers { get; set; } = 1;

    [Range(1, 50)]
    public int MaxPlayers { get; set; } = 4;

    /// <summary>Inactive games are hidden from guests but kept for history.</summary>
    public bool IsActive { get; set; } = true;

    public TimeSpan Duration => TimeSpan.FromMinutes(DurationMinutes);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MaxPlayers < MinPlayers)
        {
            yield return new ValidationResult("Max players must be at least the min players.", [nameof(MaxPlayers)]);
        }
    }
}
