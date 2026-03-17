using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;

namespace OidcLogin.Services
{
    public class PkceService : IPkceService
    {
        private readonly IMemoryCache _cache;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private const int StateLength = 32;
        private const int CodeVerifierLength = 64;
        private const string AllowedChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~";
        public int CacheMiss { get; init; } = 10;

        public PkceService(IMemoryCache cache, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _cache = cache;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public PkceParameters GeneratePkceParameters()
        {
            var state = GenerateRandomString(StateLength);
            var codeVerifier = GenerateRandomString(CodeVerifierLength);
            var codeChallenge = GenerateCodeChallenge(codeVerifier);

            // Cache the code verifier for later verification (10 minutes expiry)
            _cache.Set($"code_verifier_{state}", codeVerifier, TimeSpan.FromMinutes(CacheMiss));

            return new PkceParameters
            {
                State = state,
                CodeChallenge = codeChallenge,
                CodeChallengeMethod = "S256"
            };
        }

        public string? GetCodeVerifier(string state)
        {
            _cache.TryGetValue($"code_verifier_{state}", out string? codeVerifier);
            return codeVerifier;
        }

        public void ClearCodeVerifier(string state)
        {
            _cache.Remove($"code_verifier_{state}");
        }

        public async Task<TokenResult> RequestTokenAsync(string code, string state)
        {
            var codeVerifier = GetCodeVerifier(state);
            if (codeVerifier is null)
                return new TokenResult
                {
                    Success = false,
                    Error = "Invalid or expired state parameter",
                    StatusCode = 400
                };

            var authority = _configuration["Oidc:Authority"];
            var clientId = _configuration["Oidc:ClientId"];
            var redirectUri = _configuration["Oidc:RedirectUri"];

            var tokenRequestBody = new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = clientId!,
                ["code"] = code,
                ["code_verifier"] = codeVerifier,
                ["redirect_uri"] = redirectUri!
            };

            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.PostAsync(
                $"https://{authority}/oauth/token",
                new FormUrlEncodedContent(tokenRequestBody)
            );

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return new TokenResult
                {
                    Success = false,
                    Error = errorContent,
                    StatusCode = (int)response.StatusCode
                };
            }

            ClearCodeVerifier(state);

            var tokenResponse = await response.Content.ReadAsStringAsync();
            return new TokenResult
            {
                Success = true,
                TokenResponse = tokenResponse,
                StatusCode = 200
            };
        }

        private string GenerateRandomString(int length)
        {
            var randomBytes = new byte[length];
            RandomNumberGenerator.Fill(randomBytes);

            var result = new StringBuilder(length);
            foreach (var b in randomBytes)
            {
                result.Append(AllowedChars[b % AllowedChars.Length]);
            }

            return result.ToString();
        }

        private string GenerateCodeChallenge(string codeVerifier)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(codeVerifier));
            return Base64UrlEncode(hash);
        }

        private string Base64UrlEncode(byte[] data)
        {
            var base64 = Convert.ToBase64String(data);
            return base64.Replace("+", "-").Replace("/", "_").Replace("=", "");
        }
    }
}
