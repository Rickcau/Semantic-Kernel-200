# 🔐 ServiceNow Integration Patterns

Master essential integration patterns, authentication methods, and best practices for building secure, scalable ServiceNow ChatBot integrations. This guide covers everything from development setup to production deployment.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Configure secure ServiceNow authentication for ChatBot integration
- ✅ Implement robust error handling and retry patterns
- ✅ Design efficient caching and rate limiting strategies
- ✅ Build resilient integration patterns for production use
- ✅ Apply ServiceNow security best practices
- ✅ Monitor and troubleshoot ServiceNow integrations effectively

## ⏱️ Time Investment
**Estimated Time**: 60-75 minutes

---

## 🔑 ServiceNow Authentication Patterns

### **Basic Authentication (Development)**
**Best for**: Development, testing, personal instances, proof of concepts

```csharp
public class BasicAuthServiceNowClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BasicAuthServiceNowClient> _logger;

    public BasicAuthServiceNowClient(string instanceUrl, string username, string password, ILogger<BasicAuthServiceNowClient> logger)
    {
        _logger = logger;
        _httpClient = new HttpClient();
        
        // Basic Authentication header
        var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{username}:{password}"));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _httpClient.BaseAddress = new Uri(instanceUrl);
        
        _logger.LogInformation("ServiceNow client configured with Basic Authentication for {Instance}", instanceUrl);
    }

    // Implementation methods...
}
```

### **OAuth 2.0 Authentication (Production)**
**Best for**: Production applications, enterprise deployment, multi-tenant scenarios

```csharp
public class OAuthServiceNowClient
{
    private readonly HttpClient _httpClient;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _instanceUrl;
    private readonly ITokenStorage _tokenStorage;
    private readonly ILogger<OAuthServiceNowClient> _logger;

    public OAuthServiceNowClient(
        string instanceUrl,
        string clientId, 
        string clientSecret,
        ITokenStorage tokenStorage,
        ILogger<OAuthServiceNowClient> logger)
    {
        _instanceUrl = instanceUrl.TrimEnd('/');
        _clientId = clientId;
        _clientSecret = clientSecret;
        _tokenStorage = tokenStorage;
        _logger = logger;
        
        _httpClient = new HttpClient();
        _httpClient.BaseAddress = new Uri(_instanceUrl);
    }

    public async Task<string> GetAccessTokenAsync()
    {
        var tokenInfo = await _tokenStorage.GetTokenAsync("servicenow");
        
        if (tokenInfo != null && tokenInfo.ExpiresAt > DateTime.UtcNow.AddMinutes(5))
        {
            return tokenInfo.AccessToken;
        }

        // Token expired or doesn't exist, get new one
        var newToken = await RequestAccessTokenAsync();
        await _tokenStorage.SaveTokenAsync("servicenow", newToken);
        
        return newToken.AccessToken;
    }

    private async Task<TokenInfo> RequestAccessTokenAsync()
    {
        var tokenRequest = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("grant_type", "client_credentials"),
            new KeyValuePair<string, string>("client_id", _clientId),
            new KeyValuePair<string, string>("client_secret", _clientSecret)
        });

        var response = await _httpClient.PostAsync("/oauth_token.do", tokenRequest);
        
        if (response.IsSuccessStatusCode)
        {
            var responseContent = await response.Content.ReadAsStringAsync();
            var tokenResponse = JsonSerializer.Deserialize<OAuthTokenResponse>(responseContent);
            
            return new TokenInfo
            {
                AccessToken = tokenResponse.AccessToken,
                RefreshToken = tokenResponse.RefreshToken,
                ExpiresAt = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn)
            };
        }
        
        var error = await response.Content.ReadAsStringAsync();
        throw new ServiceNowAuthenticationException($"Failed to obtain access token: {error}");
    }

    public async Task<T> ExecuteAuthenticatedRequestAsync<T>(Func<HttpClient, Task<T>> request)
    {
        var accessToken = await GetAccessTokenAsync();
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        
        try
        {
            return await request(_httpClient);
        }
        catch (HttpRequestException ex) when (ex.Message.Contains("401"))
        {
            // Token might be invalid, clear cache and retry once
            await _tokenStorage.ClearTokenAsync("servicenow");
            
            var newAccessToken = await GetAccessTokenAsync();
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newAccessToken);
            
            return await request(_httpClient);
        }
    }
}

public class OAuthTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = "";
    
    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = "";
    
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }
}

public class TokenInfo
{
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
}
```

### **Secure Configuration Management**

#### **Development Environment**
```csharp
// Using .NET User Secrets
public class ServiceNowConfiguration
{
    public string InstanceUrl { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public bool UseOAuth { get; set; } = false;
}

// Configuration setup
public void ConfigureServices(IServiceCollection services)
{
    services.Configure<ServiceNowConfiguration>(Configuration.GetSection("ServiceNow"));
    
    services.AddSingleton<IServiceNowClient>(provider =>
    {
        var config = provider.GetRequiredService<IOptions<ServiceNowConfiguration>>().Value;
        var logger = provider.GetRequiredService<ILogger<IServiceNowClient>>();
        
        if (config.UseOAuth)
        {
            var tokenStorage = provider.GetRequiredService<ITokenStorage>();
            return new OAuthServiceNowClient(config.InstanceUrl, config.ClientId, config.ClientSecret, tokenStorage, logger);
        }
        else
        {
            return new BasicAuthServiceNowClient(config.InstanceUrl, config.Username, config.Password, logger);
        }
    });
}
```

#### **Production Environment - Azure Key Vault**
```csharp
public class SecureServiceNowClientFactory
{
    public static IServiceNowClient CreateClient(IConfiguration configuration, IServiceProvider services)
    {
        var keyVaultUrl = configuration["KeyVault:VaultUrl"];
        var logger = services.GetRequiredService<ILogger<IServiceNowClient>>();
        
        if (!string.IsNullOrEmpty(keyVaultUrl))
        {
            var keyVaultConfig = new ConfigurationBuilder()
                .AddAzureKeyVault(new Uri(keyVaultUrl), new DefaultAzureCredential())
                .Build();
                
            var instanceUrl = keyVaultConfig["ServiceNow-InstanceUrl"];
            var clientId = keyVaultConfig["ServiceNow-ClientId"];
            var clientSecret = keyVaultConfig["ServiceNow-ClientSecret"];
            
            var tokenStorage = services.GetRequiredService<ITokenStorage>();
            return new OAuthServiceNowClient(instanceUrl, clientId, clientSecret, tokenStorage, logger);
        }
        
        // Fallback to environment variables
        var envInstanceUrl = Environment.GetEnvironmentVariable("SERVICENOW_INSTANCE_URL");
        var envUsername = Environment.GetEnvironmentVariable("SERVICENOW_USERNAME");
        var envPassword = Environment.GetEnvironmentVariable("SERVICENOW_PASSWORD");
        
        return new BasicAuthServiceNowClient(envInstanceUrl, envUsername, envPassword, logger);
    }
}
```

---

## 🛡️ Error Handling and Resilience Patterns

### **Comprehensive Error Handling**
```csharp
public class ResilientServiceNowClient
{
    private readonly IServiceNowClient _client;
    private readonly ILogger<ResilientServiceNowClient> _logger;
    private readonly ICircuitBreaker _circuitBreaker;

    public async Task<ServiceNowResponse<T>> GetRecordsWithResilienceAsync<T>(
        string tableName, 
        ServiceNowQuery query, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _circuitBreaker.ExecuteAsync(async () =>
            {
                return await RetryPolicyAsync(() => 
                    _client.GetRecordsAsync<T>(tableName, query, cancellationToken));
            });
        }
        catch (ServiceNowApiException ex)
        {
            return HandleServiceNowError<T>(ex, tableName);
        }
        catch (CircuitBreakerOpenException)
        {
            _logger.LogWarning("ServiceNow circuit breaker is open - service may be unavailable");
            return new ServiceNowResponse<T> 
            { 
                Result = new List<T>(),
                Error = "ServiceNow is temporarily unavailable. Please try again in a few moments."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error querying ServiceNow table {Table}", tableName);
            return new ServiceNowResponse<T>
            {
                Result = new List<T>(),
                Error = "An unexpected error occurred. Please try again."
            };
        }
    }

    private async Task<T> RetryPolicyAsync<T>(Func<Task<T>> operation)
    {
        var retryDelays = new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(5) };
        
        for (int attempt = 0; attempt <= retryDelays.Length; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (HttpRequestException ex) when (IsRetriableError(ex) && attempt < retryDelays.Length)
            {
                _logger.LogWarning("ServiceNow request failed (attempt {Attempt}), retrying in {Delay}ms: {Error}", 
                    attempt + 1, retryDelays[attempt].TotalMilliseconds, ex.Message);
                    
                await Task.Delay(retryDelays[attempt]);
            }
            catch (TaskCanceledException ex) when (attempt < retryDelays.Length)
            {
                _logger.LogWarning("ServiceNow request timeout (attempt {Attempt}), retrying in {Delay}ms", 
                    attempt + 1, retryDelays[attempt].TotalMilliseconds);
                    
                await Task.Delay(retryDelays[attempt]);
            }
        }
        
        // If we get here, all retries have failed
        throw new ServiceNowApiException("ServiceNow request failed after all retry attempts");
    }

    private bool IsRetriableError(HttpRequestException ex)
    {
        return ex.Message.Contains("timeout") || 
               ex.Message.Contains("502") || 
               ex.Message.Contains("503") || 
               ex.Message.Contains("504");
    }

    private ServiceNowResponse<T> HandleServiceNowError<T>(ServiceNowApiException ex, string tableName)
    {
        var userFriendlyMessage = ex.Message switch
        {
            var msg when msg.Contains("401") => "I don't have permission to access ServiceNow. Please check the authentication configuration.",
            var msg when msg.Contains("403") => "Access to the requested ServiceNow data is forbidden. Please verify permissions.",
            var msg when msg.Contains("404") => $"The requested {tableName} record was not found in ServiceNow.",
            var msg when msg.Contains("429") => "ServiceNow is busy. Please try again in a moment.",
            var msg when msg.Contains("500") => "ServiceNow is experiencing technical difficulties. Please try again later.",
            _ => "I encountered an error while accessing ServiceNow. Please try again."
        };

        _logger.LogError(ex, "ServiceNow API error for table {Table}: {Error}", tableName, ex.Message);
        
        return new ServiceNowResponse<T>
        {
            Result = new List<T>(),
            Error = userFriendlyMessage
        };
    }
}
```

### **Circuit Breaker Implementation**
```csharp
public class ServiceNowCircuitBreaker : ICircuitBreaker
{
    private readonly object _lock = new object();
    private CircuitBreakerState _state = CircuitBreakerState.Closed;
    private int _failureCount = 0;
    private DateTime _lastFailureTime = DateTime.MinValue;
    private readonly int _failureThreshold;
    private readonly TimeSpan _timeout;
    private readonly ILogger<ServiceNowCircuitBreaker> _logger;

    public ServiceNowCircuitBreaker(int failureThreshold = 5, TimeSpan? timeout = null, ILogger<ServiceNowCircuitBreaker> logger = null)
    {
        _failureThreshold = failureThreshold;
        _timeout = timeout ?? TimeSpan.FromMinutes(1);
        _logger = logger ?? NullLogger<ServiceNowCircuitBreaker>.Instance;
    }

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        if (_state == CircuitBreakerState.Open)
        {
            if (DateTime.UtcNow - _lastFailureTime >= _timeout)
            {
                _logger.LogInformation("Circuit breaker transitioning to half-open state");
                _state = CircuitBreakerState.HalfOpen;
            }
            else
            {
                throw new CircuitBreakerOpenException("ServiceNow circuit breaker is open");
            }
        }

        try
        {
            var result = await operation();
            
            OnSuccess();
            return result;
        }
        catch (Exception ex)
        {
            OnFailure(ex);
            throw;
        }
    }

    private void OnSuccess()
    {
        lock (_lock)
        {
            _failureCount = 0;
            _state = CircuitBreakerState.Closed;
            _logger.LogDebug("Circuit breaker reset to closed state");
        }
    }

    private void OnFailure(Exception ex)
    {
        lock (_lock)
        {
            _failureCount++;
            _lastFailureTime = DateTime.UtcNow;

            if (_failureCount >= _failureThreshold)
            {
                _state = CircuitBreakerState.Open;
                _logger.LogWarning("Circuit breaker opened after {FailureCount} failures. Last error: {Error}", 
                    _failureCount, ex.Message);
            }
        }
    }
}

public enum CircuitBreakerState
{
    Closed,
    Open,
    HalfOpen
}

public class CircuitBreakerOpenException : Exception
{
    public CircuitBreakerOpenException(string message) : base(message) { }
}
```

---

## 📦 Caching and Performance Patterns

### **Multi-Level Caching Strategy**
```csharp
public class CachedServiceNowService
{
    private readonly IServiceNowClient _client;
    private readonly IMemoryCache _memoryCache;
    private readonly IDistributedCache _distributedCache;
    private readonly ILogger<CachedServiceNowService> _logger;

    // Cache durations for different data types
    private readonly Dictionary<string, TimeSpan> _cacheDurations = new()
    {
        ["incident"] = TimeSpan.FromMinutes(2),      // Incidents change frequently
        ["sc_request"] = TimeSpan.FromMinutes(5),    // Requests change less frequently  
        ["sys_user"] = TimeSpan.FromHours(1),        // User data is relatively stable
        ["kb_knowledge"] = TimeSpan.FromHours(4),    // Knowledge articles are very stable
        ["cmdb_ci"] = TimeSpan.FromHours(2)          // CI data changes moderately
    };

    public async Task<ServiceNowResponse<T>> GetRecordsWithCacheAsync<T>(
        string tableName,
        ServiceNowQuery query,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = GenerateCacheKey(tableName, query);
        
        // Try memory cache first (fastest)
        if (_memoryCache.TryGetValue(cacheKey, out ServiceNowResponse<T> cachedResult))
        {
            _logger.LogDebug("Cache hit (memory) for ServiceNow query: {CacheKey}", cacheKey);
            return cachedResult;
        }

        // Try distributed cache second
        var distributedCachedData = await _distributedCache.GetStringAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrEmpty(distributedCachedData))
        {
            var distributedResult = JsonSerializer.Deserialize<ServiceNowResponse<T>>(distributedCachedData);
            
            // Store in memory cache for faster access
            _memoryCache.Set(cacheKey, distributedResult, TimeSpan.FromMinutes(1));
            
            _logger.LogDebug("Cache hit (distributed) for ServiceNow query: {CacheKey}", cacheKey);
            return distributedResult;
        }

        // Cache miss - fetch from ServiceNow
        _logger.LogDebug("Cache miss for ServiceNow query: {CacheKey}", cacheKey);
        
        var result = await _client.GetRecordsAsync<T>(tableName, query, cancellationToken);
        
        // Store in both caches
        var cacheDuration = _cacheDurations.GetValueOrDefault(tableName, TimeSpan.FromMinutes(5));
        
        _memoryCache.Set(cacheKey, result, TimeSpan.FromMinutes(1)); // Shorter duration in memory
        
        var serializedResult = JsonSerializer.Serialize(result);
        await _distributedCache.SetStringAsync(cacheKey, serializedResult, 
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = cacheDuration }, 
            cancellationToken);

        return result;
    }

    public async Task InvalidateCacheAsync(string tableName, string recordId = null)
    {
        // Invalidate specific patterns
        var patterns = new List<string>();
        
        if (string.IsNullOrEmpty(recordId))
        {
            patterns.Add($"sn_{tableName}_*");
        }
        else
        {
            patterns.Add($"sn_{tableName}_*{recordId}*");
        }

        foreach (var pattern in patterns)
        {
            await InvalidateCachePattern(pattern);
        }
        
        _logger.LogInformation("Invalidated cache for ServiceNow table {Table} record {RecordId}", 
            tableName, recordId ?? "all");
    }

    private string GenerateCacheKey(string tableName, ServiceNowQuery query)
    {
        var keyParts = new List<string> { "sn", tableName };
        
        if (!string.IsNullOrEmpty(query.Query))
            keyParts.Add(Convert.ToBase64String(Encoding.UTF8.GetBytes(query.Query)));
            
        if (query.Fields?.Any() == true)
            keyParts.Add(string.Join("-", query.Fields));
            
        if (query.Limit > 0)
            keyParts.Add($"limit{query.Limit}");
            
        if (query.Offset > 0)
            keyParts.Add($"offset{query.Offset}");

        return string.Join("_", keyParts);
    }

    private async Task InvalidateCachePattern(string pattern)
    {
        // Implementation depends on your distributed cache
        // This is a simplified example
        if (_distributedCache is IMemoryCache memCache)
        {
            // For IMemoryCache, you'd need to track keys or use a wrapper
            _logger.LogWarning("Pattern-based cache invalidation not fully supported with IMemoryCache");
        }
        // For Redis, you could use SCAN with pattern matching
    }
}
```

### **Rate Limiting Pattern**
```csharp
public class RateLimitedServiceNowClient
{
    private readonly IServiceNowClient _client;
    private readonly SemaphoreSlim _rateLimiter;
    private readonly ILogger<RateLimitedServiceNowClient> _logger;
    private readonly Dictionary<string, DateTime> _lastRequestTimes = new();
    private readonly TimeSpan _minimumRequestInterval = TimeSpan.FromMilliseconds(100); // 10 requests per second max

    public RateLimitedServiceNowClient(IServiceNowClient client, int maxConcurrentRequests = 5, ILogger<RateLimitedServiceNowClient> logger = null)
    {
        _client = client;
        _rateLimiter = new SemaphoreSlim(maxConcurrentRequests, maxConcurrentRequests);
        _logger = logger ?? NullLogger<RateLimitedServiceNowClient>.Instance;
    }

    public async Task<ServiceNowResponse<T>> GetRecordsAsync<T>(
        string tableName, 
        ServiceNowQuery query, 
        CancellationToken cancellationToken = default)
    {
        await _rateLimiter.WaitAsync(cancellationToken);
        
        try
        {
            await EnforceRateLimit(tableName);
            
            var stopwatch = Stopwatch.StartNew();
            var result = await _client.GetRecordsAsync<T>(tableName, query, cancellationToken);
            stopwatch.Stop();
            
            _logger.LogDebug("ServiceNow request to {Table} completed in {Duration}ms", 
                tableName, stopwatch.ElapsedMilliseconds);
                
            return result;
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    private async Task EnforceRateLimit(string tableName)
    {
        var key = $"table_{tableName}";
        
        if (_lastRequestTimes.TryGetValue(key, out var lastRequest))
        {
            var timeSinceLastRequest = DateTime.UtcNow - lastRequest;
            if (timeSinceLastRequest < _minimumRequestInterval)
            {
                var delayNeeded = _minimumRequestInterval - timeSinceLastRequest;
                _logger.LogDebug("Rate limiting: delaying request by {Delay}ms", delayNeeded.TotalMilliseconds);
                await Task.Delay(delayNeeded);
            }
        }
        
        _lastRequestTimes[key] = DateTime.UtcNow;
    }
}
```

---

## 📊 Monitoring and Observability Patterns

### **Structured Logging**
```csharp
public class ObservableServiceNowClient
{
    private readonly IServiceNowClient _client;
    private readonly ILogger<ObservableServiceNowClient> _logger;
    private readonly IMetrics _metrics;

    public async Task<ServiceNowResponse<T>> GetRecordsAsync<T>(
        string tableName, 
        ServiceNowQuery query, 
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var activityId = Activity.Current?.Id ?? Guid.NewGuid().ToString();
        
        _logger.LogInformation("Starting ServiceNow request for table {Table} with activity {ActivityId}", 
            tableName, activityId);

        try
        {
            var result = await _client.GetRecordsAsync<T>(tableName, query, cancellationToken);
            stopwatch.Stop();
            
            // Record success metrics
            _metrics.Counter("servicenow_requests_total")
                .WithTag("table", tableName)
                .WithTag("status", "success")
                .Increment();
                
            _metrics.Histogram("servicenow_request_duration_ms")
                .WithTag("table", tableName)
                .Record(stopwatch.ElapsedMilliseconds);

            _logger.LogInformation(
                "ServiceNow request completed successfully for table {Table} in {Duration}ms. " +
                "Returned {Count} records. ActivityId: {ActivityId}",
                tableName, stopwatch.ElapsedMilliseconds, result?.Result?.Count ?? 0, activityId);

            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            
            // Record failure metrics
            _metrics.Counter("servicenow_requests_total")
                .WithTag("table", tableName)
                .WithTag("status", "error")
                .WithTag("error_type", ex.GetType().Name)
                .Increment();

            _logger.LogError(ex,
                "ServiceNow request failed for table {Table} after {Duration}ms. " +
                "Error: {Error}. ActivityId: {ActivityId}",
                tableName, stopwatch.ElapsedMilliseconds, ex.Message, activityId);

            throw;
        }
    }
}
```

### **Health Checks**
```csharp
public class ServiceNowHealthCheck : IHealthCheck
{
    private readonly IServiceNowClient _client;
    private readonly ILogger<ServiceNowHealthCheck> _logger;

    public ServiceNowHealthCheck(IServiceNowClient client, ILogger<ServiceNowHealthCheck> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            
            // Simple connectivity test
            var query = new ServiceNowQueryBuilder()
                .Limit(1)
                .SelectFields("sys_id")
                .Build();
                
            var response = await _client.GetRecordsAsync<Dictionary<string, object>>(
                "sys_db_object", query, cancellationToken);
            
            stopwatch.Stop();

            if (response?.Result?.Any() == true)
            {
                var responseTime = stopwatch.ElapsedMilliseconds;
                var status = responseTime < 5000 ? HealthStatus.Healthy : HealthStatus.Degraded;
                
                return new HealthCheckResult(
                    status, 
                    $"ServiceNow is responsive (Response time: {responseTime}ms)",
                    data: new Dictionary<string, object>
                    {
                        ["response_time_ms"] = responseTime,
                        ["instance_accessible"] = true
                    });
            }

            return HealthCheckResult.Unhealthy("ServiceNow returned no data");
        }
        catch (ServiceNowAuthenticationException ex)
        {
            _logger.LogError(ex, "ServiceNow health check failed due to authentication");
            return HealthCheckResult.Unhealthy(
                "ServiceNow authentication failed", 
                ex,
                new Dictionary<string, object> { ["authentication"] = false });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ServiceNow health check failed");
            return HealthCheckResult.Unhealthy(
                "ServiceNow is not accessible", 
                ex,
                new Dictionary<string, object> { ["accessible"] = false });
        }
    }
}

// Registration in Startup.cs
services.AddHealthChecks()
    .AddCheck<ServiceNowHealthCheck>("servicenow");
```

---

## 🔧 Integration with Semantic Kernel

### **ServiceNow Plugin Base Class**
```csharp
public abstract class ServiceNowPluginBase
{
    protected readonly IServiceNowClient _client;
    protected readonly ILogger _logger;
    private readonly ServiceNowResponseFormatter _formatter;

    protected ServiceNowPluginBase(IServiceNowClient client, ILogger logger)
    {
        _client = client;
        _logger = logger;
        _formatter = new ServiceNowResponseFormatter();
    }

    protected async Task<string> ExecuteServiceNowQueryAsync<T>(
        string tableName,
        ServiceNowQuery query,
        Func<List<T>, string> formatter,
        string operationName)
    {
        try
        {
            _logger.LogInformation("Executing ServiceNow {Operation} on table {Table}", operationName, tableName);
            
            var response = await _client.GetRecordsAsync<T>(tableName, query);
            
            if (response?.Result?.Any() == true)
            {
                return formatter(response.Result);
            }
            
            return $"No {tableName.Replace("_", " ")} records found matching your criteria.";
        }
        catch (ServiceNowApiException ex)
        {
            _logger.LogError(ex, "ServiceNow {Operation} failed on table {Table}", operationName, tableName);
            return $"I encountered an error while retrieving {tableName.Replace("_", " ")} data: {ex.Message}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during ServiceNow {Operation} on table {Table}", operationName, tableName);
            return $"I encountered an unexpected error while retrieving {tableName.Replace("_", " ")} data. Please try again.";
        }
    }

    protected ServiceNowQuery BuildQueryFromNaturalLanguage(string naturalLanguageQuery)
    {
        // This would typically use more sophisticated NLP
        // For now, simple keyword matching
        var builder = new ServiceNowQueryBuilder();
        var query = naturalLanguageQuery.ToLowerInvariant();

        // Priority detection
        if (query.Contains("critical") || query.Contains("p1"))
            builder.WherePriority(1);
        else if (query.Contains("high") || query.Contains("p2"))
            builder.WherePriorityAtMost(2);

        // State detection
        if (query.Contains("open") || query.Contains("active"))
            builder.WhereState("1", "2"); // New, In Progress
        else if (query.Contains("closed"))
            builder.WhereState("6"); // Closed

        // Time-based filters
        if (query.Contains("today"))
            builder.WhereCreatedInLastDays(1);
        else if (query.Contains("week"))
            builder.WhereCreatedInLastDays(7);
        else if (query.Contains("month"))
            builder.WhereCreatedInLastDays(30);

        // Assignment
        var assignedMatch = Regex.Match(query, @"assigned to (\w+)");
        if (assignedMatch.Success)
            builder.WhereAssignedTo(assignedMatch.Groups[1].Value);

        return builder.DisplayValues(ServiceNowDisplayValue.All).Build();
    }
}
```

---

## 🎯 Next Steps

### **What You've Learned**
- ✅ ServiceNow authentication patterns for development and production
- ✅ Comprehensive error handling and resilience strategies
- ✅ Advanced caching and performance optimization techniques
- ✅ Monitoring, logging, and observability best practices
- ✅ Integration patterns with Semantic Kernel
- ✅ Security and configuration management

### **Ready for Implementation**
You're now equipped with:
1. **Secure Authentication**: Both basic auth for development and OAuth for production
2. **Resilient Operations**: Circuit breakers, retries, and graceful error handling
3. **High Performance**: Multi-level caching and rate limiting
4. **Production Monitoring**: Health checks, metrics, and structured logging
5. **Integration Patterns**: Base classes and natural language processing

**Next Step**: [Incident Management](./incident-management.md) →
