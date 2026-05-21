// Program.cs — registro del HttpClient interno
// ─────────────────────────────────────────────
// Agrega esto en la sección de servicios antes de builder.Build()

builder.Services.AddHttpClient("laravel_internal", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["InternalApi:LaravelUrl"]
            ?? throw new InvalidOperationException("InternalApi:LaravelUrl no configurado")
    );
    client.DefaultRequestHeaders.Add(
        "X-Internal-Token",
        builder.Configuration["InternalApi:Secret"]
            ?? throw new InvalidOperationException("InternalApi:Secret no configurado")
    );
    client.Timeout = TimeSpan.FromSeconds(10);
});

// ─────────────────────────────────────────────
// Services/NotificationService.cs
// ─────────────────────────────────────────────

using System.Net.Http.Json;

namespace Andromeda.Services;

public interface INotificationService
{
    Task SendTicketConfirmationAsync(TicketConfirmationDto dto);
    Task SendEventUpdateAsync(EventUpdateDto dto);
    Task SendPqrsResponseAsync(PqrsResponseDto dto);
}

public class NotificationService : INotificationService
{
    private readonly HttpClient _http;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IHttpClientFactory factory,
        ILogger<NotificationService> logger)
    {
        _http   = factory.CreateClient("laravel_internal");
        _logger = logger;
    }

    public async Task SendTicketConfirmationAsync(TicketConfirmationDto dto)
    {
        await PostAsync("/mail/ticket-confirmation", dto);
    }

    public async Task SendEventUpdateAsync(EventUpdateDto dto)
    {
        await PostAsync("/mail/event-update", dto);
    }

    public async Task SendPqrsResponseAsync(PqrsResponseDto dto)
    {
        await PostAsync("/mail/pqrs-response", dto);
    }

    // ── Helper privado ────────────────────────────────────────────────────
    private async Task PostAsync<T>(string endpoint, T payload)
    {
        try
        {
            var response = await _http.PostAsJsonAsync(endpoint, payload);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Laravel respondió {Status} para {Endpoint}",
                    response.StatusCode, endpoint);
            }
        }
        catch (HttpRequestException ex)
        {
            // No relanzamos — una falla de email no debe revertir la transacción
            _logger.LogError(ex,
                "Error al llamar a Laravel en {Endpoint}", endpoint);
        }
    }
}

// ─────────────────────────────────────────────
// DTOs de ejemplo
// ─────────────────────────────────────────────

public record TicketConfirmationDto(
    string UserEmail,
    string UserName,
    string EventTitle,
    DateTime EventDate,
    string ZoneName,
    string SeatLabel,
    string QrCode         // token ya firmado por ASP.NET
);

public record EventUpdateDto(
    IEnumerable<string> UserEmails,
    string EventTitle,
    string ChangeDescription
);

public record PqrsResponseDto(
    string UserEmail,
    string UserName,
    string PqrsSubject,
    string ResponseMessage,
    string NewStatus
);
