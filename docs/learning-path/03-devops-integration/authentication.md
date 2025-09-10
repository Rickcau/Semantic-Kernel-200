# 🔐 Azure DevOps Authentication

Secure authentication is critical for accessing Azure DevOps APIs safely. This guide covers both development and production authentication methods, helping you choose the right approach for your ChatBot deployment.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Understand Personal Access Token (PAT) authentication for development
- ✅ Configure OAuth 2.0 authentication for production scenarios
- ✅ Implement secure credential storage and management
- ✅ Handle authentication errors and token expiration gracefully
- ✅ Apply security best practices for enterprise deployment
- ✅ Set up proper permission scopes for your ChatBot

## ⏱️ Time Investment
**Estimated Time**: 45-60 minutes

---

## 🗝️ Authentication Methods Overview

### **Personal Access Tokens (PAT)**
**Best for**: Development, testing, personal tools, small team deployments

**How it works**:
1. Generate token in Azure DevOps user settings
2. Token represents your user account and permissions
3. Include token in HTTP Authorization header
4. Token expires after configured period (default 90 days)

### **OAuth 2.0**
**Best for**: Production applications, enterprise deployment, multi-tenant scenarios

**How it works**:
1. Register application in Azure Active Directory
2. User grants permission through OAuth flow
3. Application receives access token
4. Token automatically refreshes when needed

### **Comparison Table**

| Feature | Personal Access Token | OAuth 2.0 |
|---------|----------------------|-----------|
| **Setup Complexity** | Low | Medium |
| **Security** | Good | Excellent |
| **User Management** | Manual | Automatic |
| **Token Refresh** | Manual | Automatic |
| **Enterprise Features** | Limited | Full |
| **Multi-user Support** | No | Yes |
| **Recommended For** | Development | Production |

---

## 🛠️ Personal Access Token Setup

### **Step 1: Generate PAT in Azure DevOps**

1. **Sign in** to your Azure DevOps organization
2. **Click your profile picture** (top right) → **Personal Access Tokens**
3. **Click "New Token"**
4. **Configure your token**:
   - **Name**: `ChatBot-Integration`
   - **Organization**: Select your organization
   - **Expiration**: 90 days (or custom)
   - **Scopes**: Custom defined

### **Step 2: Configure Required Scopes**

#### **Minimum Required Scopes**
```
✅ Work Items: Read
✅ Build: Read  
✅ Project and Team: Read
```

#### **Optional Enhanced Scopes**
```
🔧 Work Items: Read & Write (for creating/updating items)
📊 Analytics: Read (for advanced reporting)
🚀 Release: Read (for deployment status)
📝 Wiki: Read (for documentation queries)
```

#### **Security Note**
**Always use least privilege principle**: Only grant permissions your ChatBot actually needs.

### **Step 3: Secure Token Storage**

#### **Development Environment**
```bash
# Using .NET User Secrets (recommended for development)
dotnet user-secrets init
dotnet user-secrets set "DevOps:PersonalAccessToken" "your-token-here"
```

#### **Configuration in Code**
```csharp
// appsettings.json (no secrets here!)
{
  "DevOps": {
    "OrganizationUrl": "https://dev.azure.com/myorg",
    "ProjectName": "MyProject",
    "PersonalAccessToken": "" // Empty - use user secrets or environment variables
  }
}

// Loading configuration securely
var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .AddUserSecrets<Program>() // Loads secrets from secure store
    .AddEnvironmentVariables() // For production deployment
    .Build();
```

### **Step 4: Implement PAT Authentication**
```csharp
public class DevOpsAuthenticationService
{
    private readonly string _organizationUrl;
    private readonly string _personalAccessToken;
    private readonly ILogger<DevOpsAuthenticationService> _logger;

    public DevOpsAuthenticationService(IConfiguration configuration, ILogger<DevOpsAuthenticationService> logger)
    {
        _organizationUrl = configuration["DevOps:OrganizationUrl"] 
            ?? throw new ArgumentException("DevOps OrganizationUrl is required");
        _personalAccessToken = configuration["DevOps:PersonalAccessToken"] 
            ?? throw new ArgumentException("DevOps PersonalAccessToken is required");
        _logger = logger;
    }

    public VssConnection CreateConnection()
    {
        try
        {
            var credentials = new VssBasicCredential(string.Empty, _personalAccessToken);
            var connection = new VssConnection(new Uri(_organizationUrl), credentials);
            
            _logger.LogInformation("Created DevOps connection to {Organization}", _organizationUrl);
            return connection;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create DevOps connection");
            throw new AuthenticationException("Could not authenticate with Azure DevOps", ex);
        }
    }

    public async Task<bool> ValidateConnectionAsync()
    {
        try
        {
            using var connection = CreateConnection();
            var projectClient = connection.GetClient<ProjectHttpClient>();
            
            // Test connection by getting project info
            var projects = await projectClient.GetProjects();
            
            _logger.LogInformation("Successfully validated DevOps connection. Found {ProjectCount} projects", 
                projects.Count);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DevOps connection validation failed");
            return false;
        }
    }
}
```

---

## 🔄 OAuth 2.0 Authentication (Production)

### **Step 1: Register Application in Azure AD**

1. **Azure Portal** → **Azure Active Directory** → **App registrations**
2. **New registration**:
   - **Name**: `MyCompany-ChatBot`
   - **Supported account types**: Accounts in this organizational directory only
   - **Redirect URI**: `https://your-chatbot-domain.com/auth/callback`

3. **Configure API permissions**:
   - **Add permission** → **Azure DevOps**
   - **Select permissions**: `user_impersonation`

### **Step 2: Implement OAuth Flow**
```csharp
public class OAuthDevOpsService
{
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _tenantId;
    private readonly string _redirectUri;

    public OAuthDevOpsService(IConfiguration configuration)
    {
        _clientId = configuration["AzureAD:ClientId"]!;
        _clientSecret = configuration["AzureAD:ClientSecret"]!;
        _tenantId = configuration["AzureAD:TenantId"]!;
        _redirectUri = configuration["AzureAD:RedirectUri"]!;
    }

    public string GetAuthorizationUrl(string state)
    {
        var authUrl = $"https://login.microsoftonline.com/{_tenantId}/oauth2/v2.0/authorize" +
            $"?client_id={_clientId}" +
            $"&response_type=code" +
            $"&redirect_uri={Uri.EscapeDataString(_redirectUri)}" +
            $"&scope={Uri.EscapeDataString("https://app.vssps.visualstudio.com/user_impersonation")}" +
            $"&state={state}";
        
        return authUrl;
    }

    public async Task<OAuthTokenResponse> ExchangeCodeForTokenAsync(string authorizationCode)
    {
        using var httpClient = new HttpClient();
        
        var tokenRequest = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", _clientId),
            new KeyValuePair<string, string>("client_secret", _clientSecret),
            new KeyValuePair<string, string>("code", authorizationCode),
            new KeyValuePair<string, string>("redirect_uri", _redirectUri),
            new KeyValuePair<string, string>("grant_type", "authorization_code")
        });

        var response = await httpClient.PostAsync($"https://login.microsoftonline.com/{_tenantId}/oauth2/v2.0/token", tokenRequest);
        var responseContent = await response.Content.ReadAsStringAsync();
        
        if (response.IsSuccessStatusCode)
        {
            return JsonSerializer.Deserialize<OAuthTokenResponse>(responseContent)!;
        }
        
        throw new AuthenticationException($"Token exchange failed: {responseContent}");
    }

    public VssConnection CreateConnectionFromToken(string accessToken)
    {
        var credentials = new VssOAuthCredential(accessToken);
        return new VssConnection(new Uri("https://app.vssps.visualstudio.com"), credentials);
    }
}

public class OAuthTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = "";
    
    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = "";
    
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }
    
    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = "";
}
```

---

## 🔒 Secure Credential Management

### **Development Environment**

#### **Using .NET User Secrets**
```bash
# Initialize user secrets for your project
dotnet user-secrets init

# Store sensitive configuration
dotnet user-secrets set "DevOps:PersonalAccessToken" "your-actual-token"
dotnet user-secrets set "DevOps:OrganizationUrl" "https://dev.azure.com/yourorg"
dotnet user-secrets set "DevOps:ProjectName" "YourProject"
```

#### **Loading Secrets in Code**
```csharp
public class SecureConfigurationLoader
{
    public static IConfiguration LoadConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}.json", optional: true)
            .AddUserSecrets<Program>() // Loads user secrets
            .AddEnvironmentVariables(); // For production deployment

        return builder.Build();
    }
}
```

### **Production Environment**

#### **Azure Key Vault Integration**
```csharp
public class KeyVaultConfigurationService
{
    public static IConfiguration ConfigureKeyVault(IConfiguration configuration)
    {
        var keyVaultUrl = configuration["KeyVault:VaultUrl"];
        if (string.IsNullOrEmpty(keyVaultUrl))
        {
            return configuration; // Key Vault not configured, use other sources
        }

        var builder = new ConfigurationBuilder();
        
        // Add existing configuration
        foreach (var source in ((IConfigurationRoot)configuration).Sources)
        {
            builder.Sources.Add(source);
        }
        
        // Add Key Vault
        builder.AddAzureKeyVault(new Uri(keyVaultUrl), new DefaultAzureCredential());
        
        return builder.Build();
    }
}

// Usage in Program.cs
var configuration = SecureConfigurationLoader.LoadConfiguration();
configuration = KeyVaultConfigurationService.ConfigureKeyVault(configuration);
```

#### **Environment Variables (Docker/Kubernetes)**
```bash
# Environment variables for production
DEVOPS__ORGANIZATIONURL=https://dev.azure.com/myorg
DEVOPS__PROJECTNAME=MyProject
DEVOPS__PERSONALACCESSTOKEN=your-token-from-secret-manager

# Docker run example
docker run -e DEVOPS__PERSONALACCESSTOKEN=$SECRET_TOKEN my-chatbot
```

---

## 🧪 Testing Authentication

### **Authentication Test Suite**
```csharp
public class AuthenticationTests
{
    [Test]
    public async Task PAT_Authentication_Success()
    {
        // Arrange
        var config = LoadTestConfiguration();
        var authService = new DevOpsAuthenticationService(config, Mock.Of<ILogger<DevOpsAuthenticationService>>());

        // Act
        var isValid = await authService.ValidateConnectionAsync();

        // Assert
        Assert.IsTrue(isValid, "PAT authentication should succeed with valid token");
    }

    [Test]
    public async Task PAT_Authentication_InvalidToken_Fails()
    {
        // Arrange
        var config = CreateInvalidTokenConfiguration();
        var authService = new DevOpsAuthenticationService(config, Mock.Of<ILogger<DevOpsAuthenticationService>>());

        // Act & Assert
        var exception = await Assert.ThrowsAsync<AuthenticationException>(
            () => authService.ValidateConnectionAsync());
        
        Assert.Contains("authenticate", exception.Message.ToLower());
    }

    [Test]
    public async Task Connection_CanAccessWorkItems()
    {
        // Arrange
        var config = LoadTestConfiguration();
        var authService = new DevOpsAuthenticationService(config, Mock.Of<ILogger<DevOpsAuthenticationService>>());

        // Act
        using var connection = authService.CreateConnection();
        var witClient = connection.GetClient<WorkItemTrackingHttpClient>();
        
        // Try to get work item types (requires authentication)
        var workItemTypes = await witClient.GetWorkItemTypesAsync(config["DevOps:ProjectName"]);

        // Assert
        Assert.IsNotNull(workItemTypes);
        Assert.IsTrue(workItemTypes.Any(), "Should be able to retrieve work item types");
    }
}
```

### **Manual Authentication Testing**
```bash
# Test PAT authentication with curl
curl -X GET \
  "https://dev.azure.com/{yourorg}/_apis/projects?api-version=7.0" \
  -H "Authorization: Basic $(echo -n ':your-pat-token' | base64)"

# Expected: 200 OK with project list
# If 401: Check token validity and permissions
# If 403: Check token scopes
```

---

## 🔧 Implementing Authentication in Semantic Kernel

### **DevOps Plugin with Authentication**
```csharp
public class SecureDevOpsPlugin
{
    private readonly WorkItemTrackingHttpClient _witClient;
    private readonly BuildHttpClient _buildClient;
    private readonly ILogger<SecureDevOpsPlugin> _logger;

    public SecureDevOpsPlugin(IConfiguration configuration, ILogger<SecureDevOpsPlugin> logger)
    {
        _logger = logger;
        
        try
        {
            var authService = new DevOpsAuthenticationService(configuration, logger);
            var connection = authService.CreateConnection();
            
            _witClient = connection.GetClient<WorkItemTrackingHttpClient>();
            _buildClient = connection.GetClient<BuildHttpClient>();
            
            logger.LogInformation("DevOps plugin initialized successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to initialize DevOps plugin");
            throw;
        }
    }

    [KernelFunction("get_my_work_items")]
    [Description("Get work items assigned to the authenticated user")]
    public async Task<string> GetMyWorkItems(
        [Description("Optional work item type filter (Bug, User Story, Task)")] string? workItemType = null)
    {
        try
        {
            var currentUser = await GetCurrentUserAsync();
            return await GetWorkItemsForUser(currentUser.DisplayName, workItemType);
        }
        catch (VssUnauthorizedException ex)
        {
            _logger.LogError(ex, "Authentication failed while getting work items");
            return "I don't have permission to access your work items. Please check the authentication configuration.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving work items");
            return "I encountered an error while retrieving your work items. Please try again.";
        }
    }

    private async Task<IdentityRef> GetCurrentUserAsync()
    {
        // Get the authenticated user's identity
        var identityClient = _witClient.VssConnection.GetClient<IdentityHttpClient>();
        var identity = await identityClient.GetCurrentIdentityAsync();
        return identity;
    }
}
```

### **Dependency Injection Configuration**
```csharp
// Program.cs or Startup.cs
public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
{
    // Register configuration
    services.Configure<DevOpsConfiguration>(configuration.GetSection("DevOps"));
    
    // Register authentication service
    services.AddSingleton<DevOpsAuthenticationService>();
    
    // Register DevOps clients with authentication
    services.AddScoped(provider =>
    {
        var authService = provider.GetRequiredService<DevOpsAuthenticationService>();
        var connection = authService.CreateConnection();
        return connection.GetClient<WorkItemTrackingHttpClient>();
    });

    services.AddScoped(provider =>
    {
        var authService = provider.GetRequiredService<DevOpsAuthenticationService>();
        var connection = authService.CreateConnection();
        return connection.GetClient<BuildHttpClient>();
    });
    
    // Register the plugin
    services.AddScoped<SecureDevOpsPlugin>();
}
```

---

## 🔄 Token Refresh and Expiration Handling

### **PAT Token Expiration**
```csharp
public class TokenExpirationHandler
{
    private readonly ILogger<TokenExpirationHandler> _logger;
    private DateTime _lastTokenCheck = DateTime.MinValue;

    public async Task<bool> IsTokenValidAsync(VssConnection connection)
    {
        // Only check token validity every hour to avoid excessive API calls
        if (DateTime.UtcNow - _lastTokenCheck < TimeSpan.FromHours(1))
        {
            return true; // Assume valid if recently checked
        }

        try
        {
            var projectClient = connection.GetClient<ProjectHttpClient>();
            await projectClient.GetProjectAsync("dummy-project-check");
            
            _lastTokenCheck = DateTime.UtcNow;
            return true;
        }
        catch (VssUnauthorizedException)
        {
            _logger.LogWarning("DevOps token appears to be expired or invalid");
            return false;
        }
        catch (ProjectDoesNotExistWithNameException)
        {
            // Expected error - we're just testing auth, project doesn't need to exist
            _lastTokenCheck = DateTime.UtcNow;
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during token validation");
            return false;
        }
    }

    public async Task<string> HandleExpiredToken()
    {
        _logger.LogError("DevOps authentication token has expired");
        
        // In production, you might:
        // 1. Notify administrators
        // 2. Attempt to refresh OAuth tokens
        // 3. Disable DevOps features temporarily
        
        return "My access to Azure DevOps has expired. Please contact your administrator to renew the authentication token.";
    }
}
```

### **OAuth Token Refresh**
```csharp
public class OAuthTokenManager
{
    private readonly ITokenStorage _tokenStorage;
    private readonly ILogger<OAuthTokenManager> _logger;

    public async Task<string> GetValidAccessTokenAsync(string userId)
    {
        var tokenInfo = await _tokenStorage.GetTokenAsync(userId);
        
        if (tokenInfo == null)
        {
            throw new AuthenticationException("User not authenticated");
        }

        // Check if token is still valid (expires in next 5 minutes)
        if (tokenInfo.ExpiresAt <= DateTime.UtcNow.AddMinutes(5))
        {
            try
            {
                tokenInfo = await RefreshTokenAsync(tokenInfo.RefreshToken);
                await _tokenStorage.SaveTokenAsync(userId, tokenInfo);
                
                _logger.LogInformation("Successfully refreshed OAuth token for user {UserId}", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to refresh OAuth token for user {UserId}", userId);
                throw new AuthenticationException("Token refresh failed", ex);
            }
        }

        return tokenInfo.AccessToken;
    }

    private async Task<TokenInfo> RefreshTokenAsync(string refreshToken)
    {
        using var httpClient = new HttpClient();
        
        var refreshRequest = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", _clientId),
            new KeyValuePair<string, string>("client_secret", _clientSecret),
            new KeyValuePair<string, string>("grant_type", "refresh_token"),
            new KeyValuePair<string, string>("refresh_token", refreshToken)
        });

        var response = await httpClient.PostAsync($"https://login.microsoftonline.com/{_tenantId}/oauth2/v2.0/token", refreshRequest);
        var responseContent = await response.Content.ReadAsStringAsync();
        
        if (response.IsSuccessStatusCode)
        {
            var tokenResponse = JsonSerializer.Deserialize<OAuthTokenResponse>(responseContent)!;
            
            return new TokenInfo
            {
                AccessToken = tokenResponse.AccessToken,
                RefreshToken = tokenResponse.RefreshToken,
                ExpiresAt = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn)
            };
        }
        
        throw new AuthenticationException($"Token refresh failed: {responseContent}");
    }
}

public class TokenInfo
{
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
}
```

---

## 🛡️ Security Best Practices

### **Token Security**
```csharp
public class SecureTokenHandler
{
    // ✅ Good: Never log sensitive tokens
    public void LogAuthenticationEvent(string operation, bool success)
    {
        _logger.LogInformation("DevOps authentication {Operation}: {Success}. Token: [REDACTED]", 
            operation, success ? "SUCCESS" : "FAILED");
    }

    // ✅ Good: Validate token format before use
    public bool IsValidPATFormat(string token)
    {
        // Azure DevOps PAT tokens are typically 52 characters, base64-encoded
        return !string.IsNullOrWhiteSpace(token) && 
               token.Length >= 40 && 
               token.All(c => char.IsLetterOrDigit(c) || c == '+' || c == '/' || c == '=');
    }

    // ✅ Good: Clear tokens from memory when done
    public void ClearTokenFromMemory(ref string token)
    {
        if (!string.IsNullOrEmpty(token))
        {
            // Overwrite memory location
            unsafe
            {
                fixed (char* ptr = token)
                {
                    for (int i = 0; i < token.Length; i++)
                    {
                        ptr[i] = '*';
                    }
                }
            }
            token = null!;
        }
    }
}
```

### **Permission Validation**
```csharp
public class PermissionValidator
{
    private readonly WorkItemTrackingHttpClient _witClient;

    public async Task<PermissionCheckResult> ValidateRequiredPermissions()
    {
        var result = new PermissionCheckResult();

        // Test Work Items Read permission
        result.WorkItemRead = await TestWorkItemReadPermission();
        
        // Test Build Read permission  
        result.BuildRead = await TestBuildReadPermission();
        
        // Test Project Read permission
        result.ProjectRead = await TestProjectReadPermission();

        return result;
    }

    private async Task<bool> TestWorkItemReadPermission()
    {
        try
        {
            // Try to get work item types (requires work item read permission)
            await _witClient.GetWorkItemTypesAsync("dummy-project");
            return true;
        }
        catch (VssUnauthorizedException)
        {
            return false;
        }
        catch (ProjectDoesNotExistWithNameException)
        {
            return true; // Permission exists, project just doesn't exist
        }
    }
}

public class PermissionCheckResult
{
    public bool WorkItemRead { get; set; }
    public bool WorkItemWrite { get; set; }
    public bool BuildRead { get; set; }
    public bool ProjectRead { get; set; }
    
    public bool HasMinimumPermissions => WorkItemRead && BuildRead && ProjectRead;
    
    public List<string> GetMissingPermissions()
    {
        var missing = new List<string>();
        
        if (!WorkItemRead) missing.Add("Work Items (Read)");
        if (!BuildRead) missing.Add("Build (Read)");
        if (!ProjectRead) missing.Add("Project and Team (Read)");
        
        return missing;
    }
}
```

---

## 🚨 Error Handling and Recovery

### **Authentication Error Scenarios**
```csharp
public class AuthenticationErrorHandler
{
    public async Task<string> HandleDevOpsError(Exception ex, string operation)
    {
        return ex switch
        {
            VssUnauthorizedException => 
                "I don't have permission to access Azure DevOps. Please check the authentication configuration and ensure the token has the required permissions.",
            
            VssServiceException vssEx when vssEx.Message.Contains("VS402392") => 
                "The Azure DevOps Personal Access Token has expired. Please generate a new token and update the configuration.",
            
            VssServiceException vssEx when vssEx.Message.Contains("VS800075") =>
                "I couldn't find the specified Azure DevOps project. Please verify the project name in the configuration.",
            
            HttpRequestException httpEx when httpEx.Message.Contains("timeout") =>
                $"The request to Azure DevOps timed out while {operation}. Please try again.",
            
            JsonException =>
                $"I received an unexpected response from Azure DevOps while {operation}. This might be a temporary service issue.",
            
            ArgumentException argEx =>
                $"There was an issue with the request parameters while {operation}: {argEx.Message}",
            
            _ =>
                $"I encountered an unexpected error while {operation}. Please try again or contact support if this continues."
        };
    }
}
```

### **Circuit Breaker Pattern**
```csharp
public class DevOpsCircuitBreakerService
{
    private readonly ICircuitBreaker _circuitBreaker;
    private readonly DevOpsAuthenticationService _authService;
    private readonly ILogger<DevOpsCircuitBreakerService> _logger;

    public DevOpsCircuitBreakerService(DevOpsAuthenticationService authService, ILogger<DevOpsCircuitBreakerService> logger)
    {
        _authService = authService;
        _logger = logger;
        
        _circuitBreaker = CircuitBreaker.CreateForAsync(
            handledExceptionsStrategy: HandleAuthenticationExceptions,
            circuitBreakerStrategyOptions: new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5, // Open circuit if 50% of requests fail
                SamplingDuration = TimeSpan.FromSeconds(60), // Sample period
                MinimumThroughput = 5, // Minimum requests before considering failure ratio
                BreakDuration = TimeSpan.FromSeconds(30), // Keep circuit open for 30 seconds
                OnOpened = OnCircuitOpened,
                OnClosed = OnCircuitClosed,
                OnHalfOpened = OnCircuitHalfOpened
            }
        );
    }

    public async Task<T> ExecuteWithCircuitBreakerAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await _circuitBreaker.ExecuteAsync(operation);
        }
        catch (CircuitBreakerOpenException)
        {
            _logger.LogWarning("Azure DevOps circuit breaker is open - service may be unavailable");
            throw new ServiceUnavailableException("Azure DevOps is temporarily unavailable. Please try again in a few moments.");
        }
    }

    private static ValueTask<bool> HandleAuthenticationExceptions(Exception ex)
    {
        return ValueTask.FromResult(ex is VssUnauthorizedException || 
                                  ex is VssServiceException || 
                                  ex is HttpRequestException);
    }

    private ValueTask OnCircuitOpened()
    {
        _logger.LogWarning("Azure DevOps circuit breaker opened - multiple authentication failures detected");
        return ValueTask.CompletedTask;
    }

    private ValueTask OnCircuitClosed()
    {
        _logger.LogInformation("Azure DevOps circuit breaker closed - service is healthy");
        return ValueTask.CompletedTask;
    }

    private ValueTask OnCircuitHalfOpened()
    {
        _logger.LogInformation("Azure DevOps circuit breaker half-opened - testing service health");
        return ValueTask.CompletedTask;
    }
}

// Usage Example
public class ResilientDevOpsService
{
    private readonly DevOpsCircuitBreakerService _circuitBreaker;
    private readonly WorkItemTrackingHttpClient _witClient;

    public async Task<List<WorkItem>> GetWorkItemsAsync(string query)
    {
        return await _circuitBreaker.ExecuteWithCircuitBreakerAsync(async () =>
        {
            var wiql = new Wiql { Query = query };
            var result = await _witClient.QueryByWiqlAsync(wiql);
            
            if (result.WorkItems.Any())
            {
                var ids = result.WorkItems.Select(wi => wi.Id).ToList();
                return await _witClient.GetWorkItemsAsync(ids, expand: WorkItemExpand.All);
            }
            
            return new List<WorkItem>();
    }
}
```

---

## 📊 Authentication Monitoring and Logging

### **Structured Logging for Authentication Events**
```csharp
public class AuthenticationEventLogger
{
    private readonly ILogger<AuthenticationEventLogger> _logger;
    
    public void LogAuthenticationAttempt(string userId, string authMethod)
    {
        _logger.LogInformation("DevOps authentication attempt for user {UserId} using {AuthMethod}", 
            userId, authMethod);
    }
    
    public void LogAuthenticationSuccess(string userId, string authMethod, TimeSpan duration)
    {
        _logger.LogInformation("DevOps authentication successful for user {UserId} using {AuthMethod} in {Duration}ms", 
            userId, authMethod, duration.TotalMilliseconds);
    }
    
    public void LogAuthenticationFailure(string userId, string authMethod, Exception ex)
    {
        _logger.LogError(ex, "DevOps authentication failed for user {UserId} using {AuthMethod}: {ErrorMessage}", 
            userId, authMethod, ex.Message);
    }
    
    public void LogTokenExpiration(string userId, string tokenType, DateTime expiryTime)
    {
        _logger.LogWarning("DevOps {TokenType} token for user {UserId} expires at {ExpiryTime}", 
            tokenType, userId, expiryTime);
    }
    
    public void LogPermissionDenied(string userId, string operation, string resource)
    {
        _logger.LogWarning("DevOps permission denied for user {UserId} on operation {Operation} for resource {Resource}", 
            userId, operation, resource);
    }
}
```

### **Authentication Metrics Collection**
```csharp
public class AuthenticationMetrics
{
    private static readonly Counter<long> AuthenticationAttempts = 
        Meter.CreateCounter<long>("devops_auth_attempts_total", "Total authentication attempts");
    
    private static readonly Counter<long> AuthenticationFailures = 
        Meter.CreateCounter<long>("devops_auth_failures_total", "Total authentication failures");
    
    private static readonly Histogram<double> AuthenticationDuration = 
        Meter.CreateHistogram<double>("devops_auth_duration_seconds", "Authentication request duration");
    
    private static readonly Gauge<long> ActiveTokens = 
        Meter.CreateGauge<long>("devops_active_tokens", "Number of active authentication tokens");

    public void RecordAuthenticationAttempt(string method, bool success, double duration)
    {
        AuthenticationAttempts.Add(1, new("method", method), new("success", success.ToString()));
        
        if (!success)
        {
            AuthenticationFailures.Add(1, new("method", method));
        }
        
        AuthenticationDuration.Record(duration, new("method", method));
    }
    
    public void RecordActiveTokens(long count)
    {
        ActiveTokens.Record(count);
    }
}
```

### **Health Check Integration**
```csharp
public class DevOpsAuthenticationHealthCheck : IHealthCheck
{
    private readonly DevOpsAuthenticationService _authService;
    private readonly ILogger<DevOpsAuthenticationHealthCheck> _logger;

    public DevOpsAuthenticationHealthCheck(
        DevOpsAuthenticationService authService,
        ILogger<DevOpsAuthenticationHealthCheck> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var isConnected = await _authService.ValidateConnectionAsync();
            stopwatch.Stop();

            if (isConnected)
            {
                return HealthCheckResult.Healthy(
                    $"DevOps authentication successful in {stopwatch.ElapsedMilliseconds}ms");
            }

            return HealthCheckResult.Degraded(
                "DevOps authentication validation failed - check token expiration and permissions");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DevOps authentication health check failed");
            return HealthCheckResult.Unhealthy(
                "DevOps authentication is unavailable", ex);
        }
    }
}

// Register in Program.cs
services.AddHealthChecks()
    .AddCheck<DevOpsAuthenticationHealthCheck>("devops-auth");
```

---

## 🔧 Troubleshooting Common Authentication Issues

### **Issue 1: "401 Unauthorized" Errors**

**Symptoms:**
- API calls return HTTP 401
- Error message: "Access denied due to invalid or expired credentials"

**Common Causes & Solutions:**
```csharp
public class UnauthorizedTroubleshooter
{
    public async Task<DiagnosticResult> DiagnoseUnauthorizedError(string token, string organizationUrl)
    {
        var issues = new List<string>();
        var solutions = new List<string>();

        // Check 1: Token format validation
        if (string.IsNullOrWhiteSpace(token))
        {
            issues.Add("Personal Access Token is empty or null");
            solutions.Add("Ensure DevOps:PersonalAccessToken is set in configuration");
        }
        else if (token.Length < 40)
        {
            issues.Add("Token appears to be too short for a valid PAT");
            solutions.Add("Verify you copied the complete token from Azure DevOps");
        }

        // Check 2: Organization URL format
        if (!Uri.IsWellFormedUriString(organizationUrl, UriKind.Absolute))
        {
            issues.Add("Organization URL format is invalid");
            solutions.Add("Use format: https://dev.azure.com/yourorganization");
        }

        // Check 3: Token expiration test
        try
        {
            await TestTokenValidityAsync(token, organizationUrl);
        }
        catch (VssUnauthorizedException)
        {
            issues.Add("Token is expired or revoked");
            solutions.Add("Generate a new Personal Access Token in Azure DevOps user settings");
        }

        return new DiagnosticResult
        {
            Issues = issues,
            Solutions = solutions,
            IsResolved = !issues.Any()
        };
    }
}
```

### **Issue 2: "403 Forbidden" - Insufficient Permissions**

**Symptoms:**
- Authentication succeeds but specific operations fail
- Error message mentions missing permissions or scopes

**Diagnostic Steps:**
```csharp
public class PermissionTroubleshooter
{
    public async Task<PermissionDiagnostic> DiagnosePermissionIssues(VssConnection connection, string projectName)
    {
        var diagnostic = new PermissionDiagnostic();
        
        // Test Work Items permission
        try
        {
            var witClient = connection.GetClient<WorkItemTrackingHttpClient>();
            await witClient.GetWorkItemTypesAsync(projectName);
            diagnostic.WorkItemsRead = true;
        }
        catch (VssServiceException ex) when (ex.Message.Contains("403"))
        {
            diagnostic.WorkItemsRead = false;
            diagnostic.MissingPermissions.Add("Work Items (Read)");
        }

        // Test Builds permission
        try
        {
            var buildClient = connection.GetClient<BuildHttpClient>();
            await buildClient.GetDefinitionsAsync(projectName, top: 1);
            diagnostic.BuildsRead = true;
        }
        catch (VssServiceException ex) when (ex.Message.Contains("403"))
        {
            diagnostic.BuildsRead = false;
            diagnostic.MissingPermissions.Add("Build (Read)");
        }

        diagnostic.GenerateRecommendations();
        return diagnostic;
    }
}

public class PermissionDiagnostic
{
    public bool WorkItemsRead { get; set; }
    public bool BuildsRead { get; set; }
    public List<string> MissingPermissions { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    
    public void GenerateRecommendations()
    {
        if (MissingPermissions.Any())
        {
            Recommendations.Add("1. Go to Azure DevOps → User Settings → Personal Access Tokens");
            Recommendations.Add("2. Edit your token or create a new one");
            Recommendations.Add("3. Ensure these scopes are selected: " + string.Join(", ", MissingPermissions));
            Recommendations.Add("4. Update your application configuration with the new token");
        }
    }
}
```

### **Issue 3: Connection Timeout Issues**

**Symptoms:**
- Requests hang or timeout
- Intermittent connection failures

**Solutions:**
```csharp
public class ConnectionTroubleshooter
{
    public VssConnection CreateRobustConnection(string organizationUrl, string personalAccessToken)
    {
        var credentials = new VssBasicCredential(string.Empty, personalAccessToken);
        
        var settings = new VssClientHttpRequestSettings
        {
            // Reasonable timeouts
            SendTimeout = TimeSpan.FromSeconds(30),
            
            // Retry policy for transient failures
            MaxRetryRequest = 3,
            
            // Compression for better performance
            CompressionType = CompressionType.Gzip
        };

        var connection = new VssConnection(new Uri(organizationUrl), credentials, settings);
        
        // Test connection immediately
        connection.ConnectAsync().Wait(TimeSpan.FromSeconds(10));
        
        return connection;
    }
}
```

### **Issue 4: OAuth Token Refresh Failures**

**Symptoms:**
- OAuth tokens aren't refreshing automatically
- Users get logged out unexpectedly

**Diagnostic & Fix:**
```csharp
public class OAuthTroubleshooter
{
    public async Task<OAuthDiagnostic> DiagnoseOAuthIssues(string refreshToken, string clientId, string tenantId)
    {
        var diagnostic = new OAuthDiagnostic();
        
        try
        {
            // Test refresh token validity
            await TestRefreshTokenAsync(refreshToken, clientId, tenantId);
            diagnostic.RefreshTokenValid = true;
        }
        catch (Exception ex)
        {
            diagnostic.RefreshTokenValid = false;
            diagnostic.Issues.Add($"Refresh token test failed: {ex.Message}");
            
            if (ex.Message.Contains("invalid_grant"))
            {
                diagnostic.Solutions.Add("User needs to re-authenticate - refresh token has expired");
            }
            else if (ex.Message.Contains("invalid_client"))
            {
                diagnostic.Solutions.Add("Check Azure AD application client ID and secret configuration");
            }
        }
        
        return diagnostic;
    }
}
```

---

## 🎓 Authentication Best Practices Summary

### **Development Phase**
- ✅ Use .NET User Secrets for local development
- ✅ Never commit tokens to source control
- ✅ Use minimum required permissions (least privilege)
- ✅ Implement comprehensive error handling
- ✅ Test with expired/invalid tokens

### **Production Deployment**
- ✅ Use Azure Key Vault or equivalent secret management
- ✅ Implement OAuth 2.0 for multi-user scenarios
- ✅ Set up monitoring and alerting for authentication failures
- ✅ Implement circuit breaker pattern for resilience
- ✅ Enable structured logging for troubleshooting

### **Security Considerations**
- ✅ Rotate tokens regularly (every 90 days max)
- ✅ Monitor for suspicious authentication patterns
- ✅ Implement rate limiting on authentication endpoints
- ✅ Use HTTPS for all communications
- ✅ Validate all input parameters

### **Performance Optimization**
- ✅ Cache authentication results when appropriate
- ✅ Use connection pooling for multiple API calls
- ✅ Implement retry logic with exponential backoff
- ✅ Monitor and optimize API call patterns
- ✅ Use bulk operations when possible

---

## 📋 Authentication Checklist

Before moving to the next section, verify:

### **Setup Verification**
- [ ] Personal Access Token generated with correct scopes
- [ ] Configuration properly loads secrets (no hardcoded tokens)
- [ ] Authentication service successfully connects to Azure DevOps
- [ ] Basic API calls work (get projects, work item types)

### **Error Handling**
- [ ] Graceful handling of expired tokens
- [ ] User-friendly error messages for authentication failures
- [ ] Circuit breaker prevents cascade failures
- [ ] Logging captures authentication events for troubleshooting

### **Security**
- [ ] Tokens stored securely (User Secrets, Key Vault, or environment variables)
- [ ] No sensitive data in logs or error messages
- [ ] Minimum required permissions configured
- [ ] Regular token rotation plan in place

### **Production Readiness**
- [ ] Health checks validate authentication status
- [ ] Monitoring and alerting configured
- [ ] OAuth 2.0 configured for multi-user scenarios (if needed)
- [ ] Comprehensive error handling and user feedback

---

## 🎯 Next Steps

**Congratulations!** You've successfully set up secure, robust authentication for Azure DevOps integration.

### **What You've Accomplished**
✅ **Secure Authentication**: Personal Access Tokens and OAuth 2.0 implementation  
✅ **Error Resilience**: Circuit breakers and comprehensive error handling  
✅ **Production Ready**: Monitoring, logging, and security best practices  
✅ **Troubleshooting Skills**: Diagnostic tools and common issue resolution  

### **Continue Your Learning Journey**
1. **Next Module**: [Work Item Queries](./work-item-queries.md) - Learn to build sophisticated WIQL queries
2. **Then**: [Practical Examples](./practical-examples.md) - Complete plugin implementations
3. **Integration**: Apply authentication to real ChatBot scenarios

### **Quick Reference Links**
- 🔗 [Azure DevOps PAT Management](https://docs.microsoft.com/en-us/azure/devops/organizations/accounts/use-personal-access-tokens-to-authenticate)
- 🔗 [OAuth 2.0 with Azure DevOps](https://docs.microsoft.com/en-us/azure/devops/integrate/get-started/authentication/oauth)
- 🔗 [Azure DevOps .NET Client Libraries](https://docs.microsoft.com/en-us/azure/devops/integrate/concepts/dotnet-client-libraries)

### **Have Questions?**
- Check our [FAQ](../../FAQ.md) for common authentication questions
- Review [example queries](../../example-queries.md) to see authentication in action
- Consult the [troubleshooting guide](#-troubleshooting-common-authentication-issues) above

---

**🚀 Ready to query Azure DevOps data?** → [Work Item Queries](./work-item-queries.md)
