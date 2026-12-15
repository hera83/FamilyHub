using Microsoft.AspNetCore.Components;

namespace web.Components.Layout;

/// <summary>How much room a widget takes on the home screen grid.</summary>
public enum WidgetSize
{
    /// <summary>One column – a number, a status, the next event.</summary>
    Small,

    /// <summary>One column, room for a short list (default).</summary>
    Medium,

    /// <summary>Two columns – e.g. the week's meal plan.</summary>
    Large,

    /// <summary>Full width.</summary>
    Full,
}

/// <summary>A card on the home screen (see <see cref="AppMenu.Widgets"/>).</summary>
public sealed record DashboardWidget
{
    public DashboardWidget(Type component, WidgetSize size = WidgetSize.Medium)
    {
        ArgumentNullException.ThrowIfNull(component);
        if (!typeof(IComponent).IsAssignableFrom(component))
        {
            throw new ArgumentException($"{component.Name} er ikke en Blazor-komponent.", nameof(component));
        }

        Component = component;
        Size = size;
    }

    public Type Component { get; }

    public WidgetSize Size { get; }

    public static DashboardWidget For<TComponent>(WidgetSize size = WidgetSize.Medium)
        where TComponent : IComponent => new(typeof(TComponent), size);
}
