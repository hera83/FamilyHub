namespace web.Data.Models;

/// <summary>The kind of school – decides the grade steps, the class name and what a row is called.</summary>
public enum SchoolLevel
{
    /// <summary>Folkeskole: 0.–10. klasse, "6.a", lessons ("1. time"). The default, also for older files.</summary>
    PrimarySchool,

    /// <summary>Gymnasium: 1.g–3.g, "2.g" or "2.b", modules ("1. modul").</summary>
    Gymnasium,

    /// <summary>Universitet: 1.–12. semester, modules – the courses are added by hand.</summary>
    University,
}
