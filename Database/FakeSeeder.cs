using Npgsql;

namespace Insurance.AI.Api.Database;

/// <summary>Idempotent development fixtures. Never run in production.</summary>
public sealed class FakeSeeder
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<FakeSeeder> _logger;

    public FakeSeeder(NpgsqlDataSource dataSource, ILogger<FakeSeeder> logger)
    {
        _dataSource = dataSource;
        _logger = logger;
    }

    private static readonly Guid[] Users =
    [
        Guid.Parse("11111111-1111-4111-8111-111111111111"),
        Guid.Parse("22222222-2222-4222-8222-222222222222"),
        Guid.Parse("33333333-3333-4333-8333-333333333333")
    ];

    private static readonly (string Code, string Name, string Category, string Description)[] Products =
    [
        ("AUTO-TR", "Assurance automobile tous risques", "AUTO", "Couverture automobile tous risques."),
        ("SANTE-FAM", "Assurance santé famille", "HEALTH", "Hospitalisation et soins courants."),
        ("VIE-PREV", "Assurance vie prévoyance", "LIFE", "Protection financière des bénéficiaires."),
        ("VOYAGE", "Assurance voyage monde", "TRAVEL", "Assistance médicale et incidents de voyage.")
    ];

    private static readonly (int User, string Number, string Product, string Status, int MonthsAgo, decimal Amount)[] Contracts =
    [
        (0, "FAKE-2026-0001", "AUTO-TR", "ACTIVE", 3, 185000m),
        (0, "FAKE-2026-0002", "SANTE-FAM", "ACTIVE", 8, 420000m),
        (0, "FAKE-2026-0003", "VOYAGE", "EXPIRED", 18, 65000m),
        (1, "FAKE-2026-0004", "AUTO-TR", "ACTIVE", 1, 150000m),
        (1, "FAKE-2026-0005", "VIE-PREV", "ACTIVE", 5, 275000m),
        (1, "FAKE-2026-0006", "SANTE-FAM", "SUSPENDED", 10, 360000m),
        (2, "FAKE-2026-0007", "VOYAGE", "ACTIVE", 2, 90000m),
        (2, "FAKE-2026-0008", "AUTO-TR", "EXPIRED", 20, 125000m),
        (2, "FAKE-2026-0009", "VIE-PREV", "ACTIVE", 6, 300000m)
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var productIds = new Dictionary<string, Guid>();

        foreach (var product in Products)
        {
            const string sql = """
                INSERT INTO insurance_products(code,name,category,description)
                VALUES (@code,@name,@category,@description)
                ON CONFLICT(code) DO UPDATE SET name=EXCLUDED.name,
                    category=EXCLUDED.category, description=EXCLUDED.description
                RETURNING id;
                """;
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("code", product.Code);
            command.Parameters.AddWithValue("name", product.Name);
            command.Parameters.AddWithValue("category", product.Category);
            command.Parameters.AddWithValue("description", product.Description);
            productIds[product.Code] = (Guid)(await command.ExecuteScalarAsync(cancellationToken))!;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var item in Contracts)
        {
            var startDate = today.AddMonths(-item.MonthsAgo);
            var endDate = startDate.AddMonths(12);
            const string sql = """
                INSERT INTO insurance_contracts(
                    contract_number,policyholder_id,product_id,status,
                    start_date,end_date,renewal_date,renewal_amount,currency_code)
                VALUES (@number,@user,@product,@status,@start,@end,@renewal,@amount,'XOF')
                ON CONFLICT(contract_number) DO NOTHING;
                """;
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("number", item.Number);
            command.Parameters.AddWithValue("user", Users[item.User]);
            command.Parameters.AddWithValue("product", productIds[item.Product]);
            command.Parameters.AddWithValue("status", item.Status);
            command.Parameters.AddWithValue("start", startDate);
            command.Parameters.AddWithValue("end", endDate);
            command.Parameters.AddWithValue("renewal", endDate.AddDays(1));
            command.Parameters.AddWithValue("amount", item.Amount);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        _logger.LogInformation("Fake data seeded: {Products} products, {Contracts} contracts, {Users} sample users.",
            Products.Length, Contracts.Length, Users.Length);
    }
}
