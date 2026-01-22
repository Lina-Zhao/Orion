using Azure.Core;
using Azure.Identity;
using Microsoft.Data.SqlClient;

namespace server.Data;

public interface ISqlTokenProvider
{
    Task<string> GetAccessTokenAsync();
}

public class SqlTokenProvider : ISqlTokenProvider
{
    private readonly DefaultAzureCredential _credential;

    public SqlTokenProvider()
    {
        _credential = new DefaultAzureCredential();
    }

    public async Task<string> GetAccessTokenAsync()
    {
        const string scope = "https://database.windows.net/.default";
        var token = await _credential.GetTokenAsync(new TokenRequestContext(new[] { scope }));
        return token.Token;
    }
}
