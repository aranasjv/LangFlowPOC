using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using LangflowGitLabReview.Api.Configuration;
using LangflowGitLabReview.Api.Models;
using Microsoft.Extensions.Options;

namespace LangflowGitLabReview.Api.Services;

public sealed class LangflowFlowAdminClient(
    HttpClient httpClient,
    IOptionsMonitor<LangflowOptions> options)
{
    public async Task<IReadOnlyList<FlowSummary>> ListFlowsAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/flows/?get_all=true");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        AttachApiKey(request);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Langflow list flows failed with {(int)response.StatusCode}: {body}");
        }

        using var json = JsonDocument.Parse(body);
        return ParseFlowList(json.RootElement);
    }

    public async Task<FlowOperationResult> CreateFlowAsync(CreateFlowInput input, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            return new FlowOperationResult(false, "Flow name is required.", null);
        }

        var payload = new
        {
            name = input.Name.Trim(),
            description = input.Description?.Trim()
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/flows/");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        AttachApiKey(request);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return new FlowOperationResult(false, $"Langflow create flow failed with {(int)response.StatusCode}: {body}", null);
        }

        using var json = JsonDocument.Parse(body);
        var flow = ParseSingleFlow(json.RootElement);
        return new FlowOperationResult(true, "Flow created successfully.", flow);
    }

    public async Task<FlowOperationResult> CreateFromTemplateAsync(
        CreateFlowFromTemplateInput input,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(input.TemplateFlowId))
        {
            return new FlowOperationResult(false, "Template flow ID is required.", null);
        }

        var readTemplate = await ReadTemplateJsonAsync(input.TemplateFlowId, cancellationToken);
        if (!readTemplate.Success || string.IsNullOrWhiteSpace(readTemplate.TemplateJson))
        {
            return new FlowOperationResult(false, readTemplate.Error ?? "Template read failed.", null);
        }

        using var templateJson = JsonDocument.Parse(readTemplate.TemplateJson);
        var root = templateJson.RootElement;
        var templateName = ReadString(root, "name") ?? "Template";

        object? dataObject = null;
        if (root.TryGetProperty("data", out var dataElement))
        {
            dataObject = JsonSerializer.Deserialize<object>(dataElement.GetRawText());
        }

        var payload = new Dictionary<string, object?>
        {
            ["name"] = string.IsNullOrWhiteSpace(input.Name)
                ? $"{templateName} Copy {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss}"
                : input.Name.Trim(),
            ["description"] = string.IsNullOrWhiteSpace(input.Description)
                ? ReadString(root, "description")
                : input.Description.Trim(),
            ["data"] = dataObject
        };

        var folderId = ReadString(root, "folder_id") ?? ReadString(root, "folderId");
        if (!string.IsNullOrWhiteSpace(folderId))
        {
            payload["folder_id"] = folderId;
        }

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "api/v1/flows/");
        createRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        AttachApiKey(createRequest);
        createRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var createResponse = await httpClient.SendAsync(createRequest, cancellationToken);
        var createBody = await createResponse.Content.ReadAsStringAsync(cancellationToken);

        if (!createResponse.IsSuccessStatusCode)
        {
            return new FlowOperationResult(
                false,
                $"Template clone failed with {(int)createResponse.StatusCode}: {createBody}",
                null);
        }

        using var createdJson = JsonDocument.Parse(createBody);
        var createdFlow = ParseSingleFlow(createdJson.RootElement);
        return new FlowOperationResult(true, "Flow created from template.", createdFlow);
    }

    private async Task<(bool Success, string? TemplateJson, string? Error)> ReadTemplateJsonAsync(
        string templateFlowId,
        CancellationToken cancellationToken)
    {
        var templateByIdRoute = $"api/v1/flows/{Uri.EscapeDataString(templateFlowId)}";
        var directRead = await SendGetAsync(templateByIdRoute, cancellationToken);

        if (directRead.IsSuccessStatusCode)
        {
            return (true, directRead.Body, null);
        }

        if (directRead.StatusCode != 404)
        {
            return (false, null, $"Template read failed with {directRead.StatusCode}: {directRead.Body}");
        }

        var examplesRead = await SendGetAsync("api/v1/flows/basic_examples/", cancellationToken);
        if (!examplesRead.IsSuccessStatusCode)
        {
            return (
                false,
                null,
                $"Template read failed with {directRead.StatusCode}: {directRead.Body}. " +
                $"Fallback basic_examples failed with {examplesRead.StatusCode}: {examplesRead.Body}");
        }

        using var examplesJson = JsonDocument.Parse(examplesRead.Body);
        if (examplesJson.RootElement.ValueKind != JsonValueKind.Array)
        {
            return (false, null, "Template fallback failed: Langflow basic_examples response was not an array.");
        }

        foreach (var item in examplesJson.RootElement.EnumerateArray())
        {
            var id = ReadString(item, "id") ?? ReadString(item, "flow_id");
            if (string.Equals(id, templateFlowId, StringComparison.OrdinalIgnoreCase))
            {
                return (true, item.GetRawText(), null);
            }
        }

        return (false, null, $"Template not found in standard flows or basic examples. ID: {templateFlowId}");
    }

    private async Task<(bool IsSuccessStatusCode, int StatusCode, string Body)> SendGetAsync(
        string route,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        AttachApiKey(request);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return (response.IsSuccessStatusCode, (int)response.StatusCode, body);
    }

    private void AttachApiKey(HttpRequestMessage request)
    {
        var apiKey = options.CurrentValue.ApiKey;
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.TryAddWithoutValidation("x-api-key", apiKey);
        }
    }

    private static IReadOnlyList<FlowSummary> ParseFlowList(JsonElement root)
    {
        var result = new List<FlowSummary>();

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
            {
                var flow = ParseSingleFlow(item);
                if (flow is not null)
                {
                    result.Add(flow);
                }
            }

            return result;
        }

        if (root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty("items", out var itemsElement) &&
            itemsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in itemsElement.EnumerateArray())
            {
                var flow = ParseSingleFlow(item);
                if (flow is not null)
                {
                    result.Add(flow);
                }
            }
        }

        return result;
    }

    private static FlowSummary? ParseSingleFlow(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var id = ReadString(element, "id") ?? ReadString(element, "flow_id");
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var name = ReadString(element, "name") ?? "Untitled Flow";
        var description = ReadString(element, "description");
        var updatedAt = ReadString(element, "updated_at") ?? ReadString(element, "updatedAt");
        var folderId = ReadString(element, "folder_id") ?? ReadString(element, "folderId");

        return new FlowSummary(id, name, description, updatedAt, folderId, false);
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }
}
