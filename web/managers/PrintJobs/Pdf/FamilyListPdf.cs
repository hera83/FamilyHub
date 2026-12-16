using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using web.Data.Models;
using web.Extensions;
using web.Managers.FamilyLists.Rules;
using web.Repositories.FamilyLists.Dtos;
using web.Repositories.Households.Dtos;

namespace web.Managers.PrintJobs.Pdf;

/// <summary>
/// One of the family's lists as an A4 PDF: every section with its summary, the items in the screen's order and the sums.
/// Checklist items have a box – filled when ticked off, so the list works on paper. Guests show their answer and how many
/// they are, gifts their status and recipient, wishes their price. Black and white. Pure function – unit-tested.
/// </summary>
public static class FamilyListPdf
{
    // Paper, not screen: these are print colours and point sizes, not design tokens.
    private const string Accent = "#A4462A";
    private const string Text = "#1F1D1A";
    private const string Muted = "#6B655D";
    private const string Line = "#DDD6CC";

    static FamilyListPdf()
    {
        // Free for individuals and small companies – a family's kitchen screen qualifies.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Create(FamilyListDto list, IReadOnlyList<FamilyMemberDto> members, DateOnly printedOn) =>
        Compose(list, members, printedOn).GeneratePdf();

    /// <summary>The document before it becomes a PDF – tests render it to images.</summary>
    internal static IDocument Compose(FamilyListDto list, IReadOnlyList<FamilyMemberDto> members, DateOnly printedOn)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(members);
        var sections = list.Sections.Where(s => s.Items.Count > 0).ToList();
        return Document.Create(document => document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginHorizontal(46);
                page.MarginVertical(40);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style.FontSize(11.5f).FontColor(Text).LineHeight(1.3f));

                page.Header().PaddingBottom(16).Element(c => ComposeHeader(c, list, printedOn));

                page.Content().Element(c =>
                {
                    if (sections.Count == 0)
                    {
                        c.Text("Der er ikke noget på listen endnu.").FontColor(Muted).Italic();
                        return;
                    }

                    c.Column(content =>
                    {
                        content.Item().MultiColumn(columns =>
                        {
                            columns.Columns(2);
                            columns.Spacing(28);
                            columns.BalanceHeight();
                            columns.Content().Column(column =>
                            {
                                column.Spacing(16);
                                foreach (var section in sections)
                                {
                                    // A short section stays together; a long one may go on in the next column, but its heading
                                    // never stands alone at the bottom of a column.
                                    column.Item().PreventPageBreak().EnsureSpace(70).Element(s => ComposeSection(s, section, members));
                                }
                            });
                        });

                        // As on the screen: the whole list's sum when more than one section has amounts.
                        if (sections.Count(s => FamilyListRules.Sum(s.Items) is not null) > 1 && FamilyListRules.Sum(list) is { } total)
                        {
                            content.Item().PaddingTop(16).BorderTop(1.5f).BorderColor(Accent).PaddingTop(6).AlignRight()
                                .Text(text =>
                                {
                                    text.Span("Hele listen i alt  ");
                                    text.Span(DanishFormatHelper.Kroner(total)).Bold();
                                });
                        }
                    });
                });

                page.Footer().PaddingTop(10).BorderTop(0.75f).BorderColor(Line).PaddingTop(6).Row(row =>
                {
                    row.RelativeItem().Text($"Udskrevet {printedOn.ToString("d. MMMM yyyy", DanishFormatHelper.Culture)}").FontSize(8.5f).FontColor(Muted);
                    row.AutoItem().Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(8.5f).FontColor(Muted));
                        text.Span("Side ");
                        text.CurrentPageNumber();
                        text.Span(" af ");
                        text.TotalPages();
                    });
                });
            }))
            .WithMetadata(new DocumentMetadata { Title = list.Name, Creator = "Family Hub" });
    }

    /// <summary>The list's name and its date ("Lørdag 19. december 2026").</summary>
    private static void ComposeHeader(IContainer container, FamilyListDto list, DateOnly printedOn) => container.Column(column =>
    {
        column.Spacing(3);
        column.Item().Text(list.Name).FontSize(26).Bold().LineHeight(1.1f);
        if (list.Date is { } date)
        {
            column.Item().Text(date.Year == printedOn.Year ? DanishFormatHelper.LongDate(date) : DanishFormatHelper.LongDateWithYear(date))
                .FontSize(11).FontColor(Muted);
        }

        column.Item().PaddingTop(8).LineHorizontal(1.5f).LineColor(Accent);
    });

    private static void ComposeSection(IContainer container, ListSectionDto section, IReadOnlyList<FamilyMemberDto> members) => container.Column(column =>
    {
        column.Spacing(5);
        column.Item().PaddingBottom(2).Column(heading =>
        {
            heading.Item().Text(section.Name.ToUpper(DanishFormatHelper.Culture)).FontSize(9).SemiBold().LetterSpacing(0.08f).FontColor(Accent);
            heading.Item().Text(ListTexts.SectionSummary(section)).FontSize(8.5f).FontColor(Muted);
        });

        foreach (var item in FamilyListRules.Ordered(section))
        {
            column.Item().Element(c => ComposeItem(c, section.Kind, item, members));
        }

        if (FamilyListRules.Sum(section.Items) is { } sum)
        {
            column.Item().PaddingTop(4).BorderTop(0.75f).BorderColor(Line).PaddingTop(4).Column(sums =>
            {
                sums.Spacing(2);
                foreach (var recipient in FamilyListRules.SumsByRecipient(section, members))
                {
                    sums.Item().Row(row =>
                    {
                        row.RelativeItem().Text(recipient.Name).FontSize(9.5f).FontColor(Muted);
                        row.AutoItem().Text(DanishFormatHelper.Kroner(recipient.Sum)).FontSize(9.5f).FontColor(Muted);
                    });
                }

                sums.Item().Row(row =>
                {
                    row.RelativeItem().Text(section.Kind == ListSectionKind.Wishes ? "Cirka i alt" : "I alt").SemiBold();
                    row.AutoItem().Text(DanishFormatHelper.Kroner(sum)).Bold();
                });
            });
        }
    });

    private static void ComposeItem(IContainer container, ListSectionKind kind, ListItemDto item, IReadOnlyList<FamilyMemberDto> members) => container.Row(row =>
    {
        row.Spacing(8);
        var done = kind.IsDone(item.Status);
        var declined = kind == ListSectionKind.Guests && kind.StatusFor(item.Status) == ListItemStatus.NotComing;

        if (kind == ListSectionKind.Checklist)
        {
            // An empty box to tick on paper, or a filled one for what is already done.
            var box = row.ConstantItem(10).PaddingTop(3).Height(10).Border(0.9f).BorderColor(Muted);
            if (done)
            {
                box.Background(Muted);
            }
        }

        row.RelativeItem().Column(text =>
        {
            text.Spacing(1);
            var title = text.Item().Text(item.Text);
            if (done || declined)
            {
                title.FontColor(Muted).Strikethrough();
            }

            if (Details(kind, item, members) is { Length: > 0 } details)
            {
                text.Item().Text(details).FontSize(9).FontColor(Muted);
            }

            if (item.Note.Length > 0)
            {
                text.Item().Text(item.Note).FontSize(9).FontColor(Muted).Italic();
            }
        });

        if (item.Amount is { } amount)
        {
            row.AutoItem().Text(ListTexts.AmountText(kind, amount)).FontColor(done ? Muted : Text);
        }
    });

    /// <summary>
    /// The small line under an item: "Kommer · 4 personer", "Til Emma · Købt", "Emma" (a wish or a checklist item's person).
    /// </summary>
    internal static string Details(ListSectionKind kind, ListItemDto item, IReadOnlyList<FamilyMemberDto> members)
    {
        var person = ListTexts.PersonName(item, members);
        return kind switch
        {
            ListSectionKind.Guests => ListTexts.Join(
                kind.StatusFor(item.Status).Label,
                item.Count > 1 ? ListTexts.Count(item.Count, "person", "personer") : null),
            ListSectionKind.Gifts => ListTexts.Join(person.Length > 0 ? $"Til {person}" : null, kind.StatusFor(item.Status).Label),
            _ => person,
        };
    }
}
