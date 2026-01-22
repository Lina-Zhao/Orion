using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Data.SqlClient;
using System.Data.Common;

namespace server.Data;

public class SqlConnectionInterceptor : DbConnectionInterceptor
{
    private readonly ISqlTokenProvider _tokenProvider;

    public SqlConnectionInterceptor(ISqlTokenProvider tokenProvider)
    {
        _tokenProvider = tokenProvider;
    }

    public override async ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection, ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
    {
        if (connection is SqlConnection sqlConnection)
        {
            try
            {
                var token = await _tokenProvider.GetAccessTokenAsync();
                sqlConnection.AccessToken = token;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to acquire token: {ex.Message}");
                throw;
            }
        }

        return await base.ConnectionOpeningAsync(connection, eventData, result, cancellationToken);
    }

    public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
    {
        if (connection is SqlConnection sqlConnection)
        {
            // For sync calls, we need to run async code synchronously (not ideal but necessary)
            try
            {
                var tokenTask = _tokenProvider.GetAccessTokenAsync();
                tokenTask.Wait();
                sqlConnection.AccessToken = tokenTask.Result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to acquire token: {ex.Message}");
                throw;
            }
        }

        return base.ConnectionOpening(connection, eventData, result);
    }
}
