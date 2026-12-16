namespace web.Managers.FamilyLists.Dtos;

/// <summary>What is spent on one recipient in a gift section (see <see cref="Rules.FamilyListRules.SumsByRecipient"/>).</summary>
public sealed record RecipientSum(string Name, decimal Sum);
