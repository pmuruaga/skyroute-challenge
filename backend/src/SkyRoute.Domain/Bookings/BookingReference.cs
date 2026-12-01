namespace SkyRoute.Domain.Bookings;

public sealed record BookingReference
{
    public const string Prefix = "SKY-";

    private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    public BookingReference(string value)
    {
        if (!IsValid(value))
            throw new ArgumentException("Booking reference must look like SKY-7F3K9Q.", nameof(value));

        Value = value;
    }

    public string Value { get; }

    public static BookingReference Generate()
    {
        Span<char> suffix = stackalloc char[6];
        for (var i = 0; i < suffix.Length; i++)
            suffix[i] = Alphabet[Random.Shared.Next(Alphabet.Length)];

        return new BookingReference(Prefix + new string(suffix));
    }

    public static bool IsValid(string? value)
    {
        if (value is null || value.Length != Prefix.Length + 6 || !value.StartsWith(Prefix, StringComparison.Ordinal))
            return false;

        for (var i = Prefix.Length; i < value.Length; i++)
        {
            if (!Alphabet.Contains(value[i]))
                return false;
        }

        return true;
    }

    public override string ToString() => Value;
}
