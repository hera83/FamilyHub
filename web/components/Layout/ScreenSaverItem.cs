using Microsoft.AspNetCore.Components;

namespace web.Components.Layout;

/// <summary>
/// Small extra values on the screen saver, in rings beside the clock (e.g. the glucose of each family member), see
/// <see cref="AppMenu.ScreenSaverItems"/>. The screen saver places the column of rings and moves it; the component draws
/// its own rings – one element with the class <c>hub-saver__ring</c> per value, styled by the screen saver – quiet, in the
/// screen saver's dim colours (--hub-saver-text …), sized in em. With more rings than fit, it shrinks each ring with
/// <see cref="ScreenSaverLayout.RingStyle"/>. It renders nothing when it has nothing to show.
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
