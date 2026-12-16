using web.Data.Models;
using web.Managers.FamilyLists.Dtos;
using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Rules;

/// <summary>What a new list starts with. Pure functions, unit-tested.</summary>
public static class ListTemplates
{
    /// <summary>The order they are offered in.</summary>
    public static IReadOnlyList<ListTemplate> All { get; } =
        [ListTemplate.Empty, ListTemplate.Party, ListTemplate.Gifts, ListTemplate.Wishes, ListTemplate.Project];

    extension(ListTemplate template)
    {
        /// <summary>"Tom liste", "Fest", "Julegaver", "Ønskeliste", "Projekt".</summary>
        public string Label => template switch
        {
            ListTemplate.Party => "Fest",
            ListTemplate.Gifts => "Julegaver",
            ListTemplate.Wishes => "Ønskeliste",
            ListTemplate.Project => "Projekt",
            _ => "Tom liste",
        };

        /// <summary>"Gæster, Menu og Indkøb" – the sections it starts with, for the choice.</summary>
        public string Detail => template switch
        {
            ListTemplate.Party => "Gæster, Menu og Indkøb",
            ListTemplate.Gifts => "Gaver med modtager, pris og status",
            ListTemplate.Wishes => "Ønsker med hvis ønske og cirkapris",
            ListTemplate.Project => "Opgaver og Materialer",
            _ => "En tjekliste",
        };

        /// <summary>New, empty sections with new ids.</summary>
        public IReadOnlyList<ListSectionDto> Sections => template switch
        {
            ListTemplate.Party =>
            [
                Section("Gæster", ListSectionKind.Guests),
                Section("Menu", ListSectionKind.Checklist),
                Section("Indkøb", ListSectionKind.Checklist),
            ],
            ListTemplate.Gifts => [Section("Gaver", ListSectionKind.Gifts)],
            ListTemplate.Wishes => [Section("Ønsker", ListSectionKind.Wishes)],
            ListTemplate.Project =>
            [
                Section("Opgaver", ListSectionKind.Checklist),
                Section("Materialer", ListSectionKind.Checklist),
            ],
            _ => [Section(ListSectionKind.Checklist.Label, ListSectionKind.Checklist)],
        };
    }

    private static ListSectionDto Section(string name, ListSectionKind kind) => new() { Name = name, Kind = kind };
}
