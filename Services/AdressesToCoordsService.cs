using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Portail3R.Services;

public sealed class AdressesToCoordsService
{
	private static readonly SemaphoreSlim RequestGate = new(1, 1);
	private static DateTimeOffset nextAllowedRequest = DateTimeOffset.MinValue;

	private readonly HttpClient httpClient;

	public AdressesToCoordsService(HttpClient httpClient)
	{
		this.httpClient = httpClient;
	}

	public async Task<string?> GetCoordinatesAsync(
		string address,
		CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(address))
		{
			throw new ArgumentException("L'adresse est obligatoire.", nameof(address));
		}

		var query = new Dictionary<string, string>
		{
			["q"] = address,
			["format"] = "jsonv2",
			["limit"] = "1"
		};

		var queryString = string.Join(
			"&",
			query.Select(parameter =>
				$"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"));

		await RequestGate.WaitAsync(cancellationToken);
		try
		{
			for (var attempt = 1; attempt <= 3; attempt++)
			{
				var waitTime = nextAllowedRequest - DateTimeOffset.UtcNow;
				if (waitTime > TimeSpan.Zero)
				{
					await Task.Delay(waitTime, cancellationToken);
				}

				using var response = await httpClient.GetAsync($"search?{queryString}", cancellationToken);
				nextAllowedRequest = DateTimeOffset.UtcNow.AddSeconds(1.1);
				var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
				Console.WriteLine($"Réponse Nominatim ({(int)response.StatusCode}) pour '{address}': {responseBody}");

				if ((int)response.StatusCode == 429)
				{
					if (attempt == 3)
					{
						Console.Error.WriteLine($"Nominatim a refusé l'adresse après {attempt} tentatives: {address}");
						return null;
					}

					var retryAfter = response.Headers.RetryAfter?.Delta
						?? TimeSpan.FromSeconds(5 * attempt);
					await Task.Delay(retryAfter, cancellationToken);
					continue;
				}

				response.EnsureSuccessStatusCode();
				return ParseCoordinates(responseBody);
			}
		}
		finally
		{
			RequestGate.Release();
		}

		return null;
 	}

	private static string? ParseCoordinates(string responseBody)
	{
		var results = JsonSerializer.Deserialize<List<NominatimResult>>(responseBody);
		var result = results?.FirstOrDefault();
		if (result is null ||
			!decimal.TryParse(result.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude) ||
			!decimal.TryParse(result.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
		{
			return null;
		}

		return $"[{latitude.ToString(CultureInfo.InvariantCulture)}, {longitude.ToString(CultureInfo.InvariantCulture)}]";
	}

	private sealed class NominatimResult
	{
		[JsonPropertyName("lat")]
		public string? Latitude { get; set; }

		[JsonPropertyName("lon")]
		public string? Longitude { get; set; }
	}
}
