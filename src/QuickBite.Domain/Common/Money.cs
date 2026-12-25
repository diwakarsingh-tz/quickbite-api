namespace QuickBite.Domain.Common;

/// <summary>Rules shared by every INR amount: amounts are accurate to 2 decimal places.</summary>
public static class Money
{
    public const int Scale = 2;

    public static bool HasValidScale(decimal amount) => decimal.Round(amount, Scale) == amount;
}
