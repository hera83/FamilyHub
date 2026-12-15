using Microsoft.AspNetCore.Components;

namespace web.Components.Layout;

/// <summary>
/// A small extra value on the screen saver, in a ring beside the clock (e.g. the glucose), see <see cref="AppMenu.ScreenSaverItems"/>.
/// The screen saver draws the ring and moves it; the component only draws what goes inside – quiet, in the
/// screen saver's dim colours (--hub-saver-text …), sized in em. It renders nothing when it has nothing to show,
/// and then the ring stays away too.
/// </summary>
public sealed record ScreenSaverItem
{
    public ScreenSaverItem(Type component)
    {
        ArgumentNullException.ThrowIfNull(component);
        if (!typeof(IComponent).IsAssignableFrom(component))
        {
            throw new ArgumentException($"{component.Name} er ikke en Blazor-komponent.", nameof(component));
        }

        Component = component;
    }

    public Type Component { get; }

    public static ScreenSaverItem For<TComponent>()
        where TComponent : IComponent => new(typeof(TComponent));
}
