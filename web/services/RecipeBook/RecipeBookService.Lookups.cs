using web.Services.RecipeBook.Dtos.Lookups;

namespace web.Services.RecipeBook;

// The lookups (GET /lookups).
public partial class RecipeBookService
{
    public Task<LookupsResponseDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<LookupsResponseDto>("lookups", cancellationToken);
}
