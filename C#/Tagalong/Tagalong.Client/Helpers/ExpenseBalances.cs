using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Helpers;

/// <summary>
/// Splits a trip's expenses the way the Budget page shows them: payments you made only for
/// yourself, and the balance between you and each other person.
/// </summary>
public static class ExpenseBalances
{
    /// <summary>One expense in a person's balance row.</summary>
    /// <param name="PaidByYou">true: you paid and they owe you their share. false: they paid and you owe your share.</param>
    /// <param name="Share">The part of the expense that moves between the two of you. Always 0 or more.</param>
    public record Line(ExpenseResponse Expense, bool PaidByYou, decimal Share);

    /// <param name="Balance">Above 0: they owe you. Below 0: you owe them. 0: settled.</param>
    public record PersonBalance(long Id, string Name, decimal Balance, IReadOnlyList<Line> Lines);

    /// <summary>Expenses you paid where you are the only one sharing the cost.</summary>
    public static List<ExpenseResponse> PersonalPayments(IEnumerable<ExpenseResponse> expenses, long me) =>
        expenses
            .Where(expense => expense.PaidBy.Id == me
                              && expense.Shares.Count > 0
                              && expense.Shares.All(share => share.Participant.Id == me))
            .ToList();

    /// <summary>
    /// The balance between you and each other person: every trip member, plus anyone who appears
    /// in an expense but has left the trip. Only expenses between the two of you count. An expense
    /// a third person paid does not change what you and this person owe each other.
    /// </summary>
    public static List<PersonBalance> WithOthers(IEnumerable<ExpenseResponse> expenses,
        IEnumerable<UserSummaryDto> members, long me)
    {
        var names = new Dictionary<long, string>();
        var lines = new Dictionary<long, List<Line>>();

        foreach (var member in members.Where(member => member.Id != me))
        {
            names[member.Id] = member.Name;
        }

        void Add(long personId, string name, Line line)
        {
            names.TryAdd(personId, name);
            if (!lines.TryGetValue(personId, out var personLines))
            {
                lines[personId] = personLines = new List<Line>();
            }
            personLines.Add(line);
        }

        foreach (var expense in expenses)
        {
            if (expense.PaidBy.Id == me)
            {
                // You paid: everyone else owes you their share.
                foreach (var share in expense.Shares.Where(share => share.Participant.Id != me))
                {
                    Add(share.Participant.Id, share.Participant.Name, new Line(expense, true, share.Share));
                }
            }
            else if (expense.Shares.FirstOrDefault(share => share.Participant.Id == me) is { } mine)
            {
                // Someone else paid and you are part of it: you owe them your share.
                Add(expense.PaidBy.Id, expense.PaidBy.Name, new Line(expense, false, mine.Share));
            }
        }

        return names
            .Select(person =>
            {
                var personLines = lines.GetValueOrDefault(person.Key) ?? new List<Line>();
                var balance = personLines.Sum(line => line.PaidByYou ? line.Share : -line.Share);
                return new PersonBalance(person.Key, person.Value, balance, personLines);
            })
            .OrderBy(person => person.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Whether the user may edit the expense.</summary>
    public static bool CanEdit(ExpenseResponse expense, long me) => EditRules.CanEditExpense(
        me, expense.CreatedBy, expense.CreatedByDeleted,
        expense.Shares.Any(share => share.Participant.Id == expense.CreatedBy),
        expense.PaidBy.Id, expense.PaidBy.IsDeleted);
}
