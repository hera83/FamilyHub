namespace web.Components.MealPlan;

/// <summary>A day's dinner (all its dishes) dragged to another day.</summary>
public readonly record struct DinnerMove(DateOnly From, DateOnly To);
