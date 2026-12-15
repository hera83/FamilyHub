namespace web.Services.RecipeBook.Interfaces;

public interface IRecipeBookConfigurationProvider
{
    Task<RecipeBookSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default);
}
