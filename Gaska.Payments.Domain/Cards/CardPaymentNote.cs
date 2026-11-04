using System.Text.RegularExpressions;

namespace Gaska.Payments.Domain.Cards;

/// <summary>
/// The payment notes (<c>TrP_Notatki</c>) of a document paid by card, read for the terminal and
/// the transaction number they name.
/// </summary>
/// <remarks>
/// Two forms are in the system. The self-checkout and the Hydra add-ons of the shop terminals
/// write <c>TID 28526495 NR 5007 AUT B00582 VISA ************9485</c> - the terminal and the number
/// as Fiserv's report shows them, the number without leading zeros. Older documents carry the bare
/// number the terminal printed. Every terminal numbers its transactions on its own, so the bare
/// number may name a transaction of another terminal; it is still read until the documents that
/// carry it are settled.
/// </remarks>
public sealed partial record CardPaymentNote(string? Terminal, string Number)
{
    /// <summary>The note's terminal and number, or null when the note names no card transaction.</summary>
    public static CardPaymentNote? Parse(string? note)
    {
        if (string.IsNullOrWhiteSpace(note)) return null;

        var text = note.Trim();
        var current = Current().Match(text);
        if (current.Success) return new CardPaymentNote(current.Groups["tid"].Value, Normalize(current.Groups["nr"].Value));

        return Bare().IsMatch(text) ? new CardPaymentNote(null, Normalize(text)) : null;
    }

    /// <summary>
    /// Whether the note names this transaction of Fiserv's report: the same number, and the same
    /// terminal when the note names one.
    /// </summary>
    public bool Names(CardTransaction transaction) =>
        Number == Normalize(transaction.Number)
        && (Terminal is null || string.Equals(Terminal, transaction.Terminal.Trim(), StringComparison.Ordinal));

    /// <summary>A transaction number as the report shows it - without leading zeros.</summary>
    public static string Normalize(string number)
    {
        var digits = number.Trim().TrimStart('0');
        return digits.Length == 0 ? "0" : digits;
    }

    [GeneratedRegex(@"^TID\s+(?<tid>\d+)\s+NR\s+(?<nr>\d+)(?:\s|$)", RegexOptions.CultureInvariant)]
    private static partial Regex Current();

    [GeneratedRegex(@"^\d+$", RegexOptions.CultureInvariant)]
    private static partial Regex Bare();
}
