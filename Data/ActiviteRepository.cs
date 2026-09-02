using MySqlConnector;

namespace Portail3R.Data;

public sealed class ActiviteRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("La chaîne de connexion DefaultConnection est absente.");

    public async Task AjouterAsync(
        string nom,
        string description,
        DateTime dateHeureDebut,
        DateTime dateHeureFin,
        string lieu,
        int nombrePlaces)
    {
        const string sql = """
            INSERT INTO `a2026_420517ri_gr2-eq1`.activite
                (nom, description, date_heure_debut, date_heure_fin, lieu,
                 nombre_places, id_administrateur)
            VALUES
                (@nom, @description, @dateHeureDebut, @dateHeureFin, @lieu,
                 @nombrePlaces, 1);
            """;

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);

        command.Parameters.AddWithValue("@nom", nom);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@dateHeureDebut", dateHeureDebut);
        command.Parameters.AddWithValue("@dateHeureFin", dateHeureFin);
        command.Parameters.AddWithValue("@lieu", lieu);
        command.Parameters.AddWithValue("@nombrePlaces", nombrePlaces);

        await command.ExecuteNonQueryAsync();
    }
}
