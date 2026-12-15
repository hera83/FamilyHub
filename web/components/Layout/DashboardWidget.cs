using Microsoft.AspNetCore.Components;

namespace web.Components.Layout;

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
