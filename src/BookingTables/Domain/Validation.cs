using System.ComponentModel.DataAnnotations;

namespace BookingTables.Domain;

// The standard validation attributes with messages in the user's language (see Text).
// They derive from the standard ones, so the database model reads them the same way.

/// <summary>Like [Required], with a translated message.</summary>
public sealed class RequiredFieldAttribute : RequiredAttribute
{
    public RequiredFieldAttribute()
    {
        ErrorMessageResourceType = typeof(Text);
        ErrorMessageResourceName = nameof(Text.Required);
    }
}

/// <summary>Like [MaxLength], with a translated message.</summary>
public sealed class MaxCharsAttribute : MaxLengthAttribute
{
    public MaxCharsAttribute(int length) : base(length)
    {
        ErrorMessageResourceType = typeof(Text);
        ErrorMessageResourceName = nameof(Text.MaxChars);
    }
}

/// <summary>Like [Range] for whole numbers, with a translated message.</summary>
public sealed class BetweenAttribute : RangeAttribute
{
    public BetweenAttribute(int minimum, int maximum) : base(minimum, maximum)
    {
        ErrorMessageResourceType = typeof(Text);
        ErrorMessageResourceName = nameof(Text.NumberBetween);
    }
}
