namespace web.Components.Lists;

/// <summary>What is spent on one recipient in a gift section (see <see cref="ListLook.SumsByRecipient"/>).</summary>
public sealed record RecipientSum(string Name, decimal Sum);
