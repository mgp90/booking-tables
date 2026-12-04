namespace BookingTables.Domain;

/// <summary>The two kinds of gaming tables in the shop.</summary>
public enum TableType
{
    /// <summary>Tall table, guests play standing up.</summary>
    High = 1,

    /// <summary>Low table, guests play sitting down.</summary>
    Low = 2,
}

public static class TableTypeExtensions
{
    public static string Label(this TableType type) => type switch
    {
        TableType.High => "High (standing)",
        TableType.Low => "Low (seated)",
        _ => type.ToString(),
    };
}
