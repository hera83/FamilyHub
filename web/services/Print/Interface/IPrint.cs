using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using web.Services.Print.Dtos;

namespace web.Services.Print.Interface;

/// <summary>Alle HTTP-operationer i Print API.</summary>
public interface IPrint
{
    /// <summary>POST /api/Discovery/Start</summary>
    Task<StartDiscoveryResponseDto> StartDiscoveryAsync(StartDiscoveryRequestDto? requestDto = null, CancellationToken cancellationToken = default);

    /// <summary>GET /api/Discovery/GetById/{id}</summary>
    Task<GetByIdDiscoveryResponseDto> GetByIdDiscoveryAsync(GetByIdDiscoveryRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>GET /api/Health/Get</summary>
    Task<GetHealthResponseDto> GetHealthAsync(GetHealthRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>GET /api/Keys/GetAll</summary>
    Task<List<GetAllKeysResponseDto>> GetAllKeysAsync(GetAllKeysRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>GET /api/Keys/GetById/{id}</summary>
    Task<GetByIdKeysResponseDto> GetByIdKeysAsync(GetByIdKeysRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>POST /api/Keys/Create</summary>
    Task<CreateKeysResponseDto> CreateKeysAsync(CreateKeysRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>PUT /api/Keys/Update/{id}</summary>
    Task<UpdateKeysResponseDto> UpdateKeysAsync(UpdateKeysRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>DELETE /api/Keys/Delete/{id}</summary>
    Task<DeleteKeysResponseDto> DeleteKeysAsync(DeleteKeysRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>POST /api/Keys/Rollover/{id}</summary>
    Task<RolloverKeysResponseDto> RolloverKeysAsync(RolloverKeysRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>GET /api/Logs/Search</summary>
    Task<SearchLogsResponseDto> SearchLogsAsync(SearchLogsRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>GET /api/Printers/GetAll</summary>
    Task<List<GetAllPrintersResponseDto>> GetAllPrintersAsync(GetAllPrintersRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>GET /api/Printers/GetById/{id}</summary>
    Task<GetByIdPrintersResponseDto> GetByIdPrintersAsync(GetByIdPrintersRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>POST /api/Printers/Register</summary>
    Task<RegisterPrintersResponseDto> RegisterPrintersAsync(RegisterPrintersRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>PUT /api/Printers/Update/{id}</summary>
    Task<UpdatePrintersResponseDto> UpdatePrintersAsync(UpdatePrintersRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>POST /api/Printers/Refresh/{id}</summary>
    Task<RefreshPrintersResponseDto> RefreshPrintersAsync(RefreshPrintersRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>POST /api/Printers/PrintTestPage/{id}</summary>
    Task<PrintTestPagePrintersResponseDto> PrintTestPagePrintersAsync(PrintTestPagePrintersRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>DELETE /api/Printers/Delete/{id}</summary>
    Task<DeletePrintersResponseDto> DeletePrintersAsync(DeletePrintersRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>POST /api/PrintJobs/Submit</summary>
    Task<SubmitPrintJobsResponseDto> SubmitPrintJobsAsync(SubmitPrintJobsRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>GET /api/PrintJobs/GetById/{id}</summary>
    Task<GetByIdPrintJobsResponseDto> GetByIdPrintJobsAsync(GetByIdPrintJobsRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>GET /api/PrintJobs/GetAll</summary>
    Task<GetAllPrintJobsResponseDto> GetAllPrintJobsAsync(GetAllPrintJobsRequestDto requestDto, CancellationToken cancellationToken = default);

    /// <summary>POST /api/PrintJobs/Cancel/{id}</summary>
    Task<CancelPrintJobsResponseDto> CancelPrintJobsAsync(CancelPrintJobsRequestDto requestDto, CancellationToken cancellationToken = default);

}
