using MySqlConnector;
using Portail3R.Services;

namespace Portail3R.Data;

public sealed class ActiviteRepository(
    IConfiguration configuration,
    AdressesToCoordsService adressesToCoords)
{
    private readonly string connectionString = configuration.GetConnectionString("EngagementCitoyen")
        ?? throw new InvalidOperationException("La chaîne de connexion EngagementCitoyen est absente.");

    public async Task AjouterAsync(
        string nom,
        string description,
        DateTime dateHeureDebut,
        DateTime dateHeureFin,
        string lieu,
        int nombrePlaces,
        string? urlImage)
    {
        var coordinates = await adressesToCoords.GetCoordinatesAsync(lieu)
            ?? throw new InvalidOperationException(
                $"Impossible de trouver les coordonnées GPS pour l'adresse: {lieu}");

        var coordonnees = coordinates.Trim('[', ']', ' ');

        const string sql = """
            INSERT INTO `a2026_420517ri_gr2-eq1`.activite
                (nom, description, date_heure_debut, date_heure_fin, lieu,
                 coordonnees, nombre_places, url_image, id_administrateur)
            VALUES
                (@nom, @description, @dateHeureDebut, @dateHeureFin, @lieu,
                 @coordonnees, @nombrePlaces, @urlImage, 1);
            """;

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);

        command.Parameters.AddWithValue("@nom", nom);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@dateHeureDebut", dateHeureDebut);
        command.Parameters.AddWithValue("@dateHeureFin", dateHeureFin);
        command.Parameters.AddWithValue("@lieu", lieu);
        command.Parameters.AddWithValue("@coordonnees", coordonnees);
        command.Parameters.AddWithValue("@nombrePlaces", nombrePlaces);
        command.Parameters.AddWithValue("@urlImage", string.IsNullOrWhiteSpace(urlImage) ? DBNull.Value : urlImage);

        await command.ExecuteNonQueryAsync();
    }
}