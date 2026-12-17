using System.Threading;
using System.Threading.Tasks;
using web.Services.Mambeno.Dtos;

namespace web.Services.Mambeno.Interface;

/// <summary>Alle offentlige operationer i Mambeno API.</summary>
public interface IMambeno
{
    Task<GetAllCategoriesResponseDto> GetAllCategoriesAsync(GetAllCategoriesRequestDto request, CancellationToken cancellationToken = default);
    Task<GetCategoryByIdResponseDto> GetCategoryByIdAsync(GetCategoryByIdRequestDto request, CancellationToken cancellationToken = default);
    Task<GetHealthResponseDto> GetHealthAsync(GetHealthRequestDto request, CancellationToken cancellationToken = default);
    Task<GetDefaultImageResponseDto> GetDefaultImageAsync(GetDefaultImageRequestDto request, CancellationToken cancellationToken = default);
    Task<SearchIngredientsResponseDto> SearchIngredientsAsync(SearchIngredientsRequestDto request, CancellationToken cancellationToken = default);
    Task<GetIngredientByIdResponseDto> GetIngredientByIdAsync(GetIngredientByIdRequestDto request, CancellationToken cancellationToken = default);
    Task<UpdateIngredientResponseDto> UpdateIngredientAsync(UpdateIngredientRequestDto request, CancellationToken cancellationToken = default);
    Task<GetAllKeysResponseDto> GetAllKeysAsync(GetAllKeysRequestDto request, CancellationToken cancellationToken = default);
    Task<GetKeyByIdResponseDto> GetKeyByIdAsync(GetKeyByIdRequestDto request, CancellationToken cancellationToken = default);
    Task<CreateKeyResponseDto> CreateKeyAsync(CreateKeyRequestDto request, CancellationToken cancellationToken = default);
    Task<UpdateKeyResponseDto> UpdateKeyAsync(UpdateKeyRequestDto request, CancellationToken cancellationToken = default);
    Task<DeleteKeyResponseDto> DeleteKeyAsync(DeleteKeyRequestDto request, CancellationToken cancellationToken = default);
    Task<RolloverKeyResponseDto> RolloverKeyAsync(RolloverKeyRequestDto request, CancellationToken cancellationToken = default);
    Task<SearchLogsResponseDto> SearchLogsAsync(SearchLogsRequestDto request, CancellationToken cancellationToken = default);
    Task<SearchRecipesResponseDto> SearchRecipesAsync(SearchRecipesRequestDto request, CancellationToken cancellationToken = default);
    Task<GetRecipeByIdResponseDto> GetRecipeByIdAsync(GetRecipeByIdRequestDto request, CancellationToken cancellationToken = default);
}
