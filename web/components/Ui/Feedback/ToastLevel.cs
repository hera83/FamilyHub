namespace web.Components.Ui;

public enum ToastLevel
{
    /// <summary>Neutral information: "Kalenderen er opdateret".</summary>
    Info,

    /// <summary>Something the user did worked: "Gemt".</summary>
    Success,

    /// <summary>Worked, but with a caveat: "Gemt – men ikke synkroniseret endnu".</summary>
    Warning,

    /// <summary>Something failed. Stays until closed.</summary>
    Error,
}
