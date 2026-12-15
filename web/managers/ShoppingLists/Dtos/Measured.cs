using web.Data.Models;

namespace web.Managers.ShoppingLists.Dtos;

/// <summary>
/// An amount in its base unit: millilitres, grams or pieces – or in its own unit for <see cref="Measure.Other"/>
/// (<see cref="Unit"/> is then the singular, e.g. "dåse").
/// </summary>
public readonly record struct Measured(double Value, Measure Measure, string Unit = "");
