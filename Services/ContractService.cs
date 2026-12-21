using Insurance.AI.Api.Contracts;
using Npgsql;

namespace Insurance.AI.Api.Services;

public sealed class ContractService : IContractService
{
    private readonly NpgsqlDataSource _dataSource;

    public ContractService(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task<IReadOnlyList<ContractDto>> GetActiveContractsAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT c.id, c.contract_number, p.name, c.status, c.end_date
            FROM insurance_contracts c
            JOIN insurance_products p ON p.id = c.product_id
            WHERE c.policyholder_id = @userId
              AND c.status = 'ACTIVE'
              AND c.end_date >= CURRENT_DATE
            ORDER BY c.end_date;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("userId", userId);

        var contracts = new List<ContractDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            contracts.Add(new ContractDto(
                reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetDateTime(4)));
        }
        return contracts;
    }

    public async Task<decimal> GetNextRenewalAmountAsync(
        Guid userId, string contractId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT renewal_amount
            FROM insurance_contracts
            WHERE policyholder_id = @userId
              AND (id::text = @contractId OR contract_number = @contractId)
              AND status = 'ACTIVE'
              AND end_date >= CURRENT_DATE;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("contractId", contractId.Trim());

        var result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null or DBNull)
            throw new KeyNotFoundException("Active contract not found for the authenticated user.");
        return (decimal)result;
    }
}
