# 🌐 ServiceNow REST APIs

Master ServiceNow's Table API and REST architecture to build sophisticated ChatBot integrations that can access any ServiceNow data. This comprehensive guide covers everything from basic API calls to advanced query techniques.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Understand ServiceNow's REST API architecture and design principles
- ✅ Master the Table API for CRUD operations on ServiceNow records
- ✅ Build complex queries using ServiceNow query parameters
- ✅ Handle ServiceNow-specific data types and field references
- ✅ Implement efficient API usage patterns for ChatBot integration
- ✅ Design resilient error handling for production deployments

## ⏱️ Time Investment
**Estimated Time**: 75-90 minutes

---

## 🏗️ ServiceNow REST API Architecture

### **API Design Philosophy**
ServiceNow follows REST principles with a focus on **simplicity** and **consistency**:
- **Resource-based URLs**: Each table is a resource (`/api/now/table/incident`)
- **HTTP Methods**: Standard CRUD operations (GET, POST, PUT, PATCH, DELETE)
- **JSON Format**: All data exchanged in JSON format
- **Stateless**: Each request is independent and self-contained

### **Base API Structure**
```
https://{instance}.service-now.com/api/now/{api_type}/{resource}
```

**Examples**:
```
https://dev12345.service-now.com/api/now/table/incident
https://dev12345.service-now.com/api/now/table/sys_user
https://dev12345.service-now.com/api/now/table/kb_knowledge
```

### **API Types Available**
| API Type | Purpose | Use Cases |
|----------|---------|-----------|
| **table** | CRUD operations on any table | Primary API for ChatBot integration |
| **import** | Bulk data import | Large data synchronization |
| **attachment** | File operations | Document handling |
| **aggregate** | Statistical queries | Reporting and analytics |
| **batch** | Multiple operations | Bulk updates and efficiency |

---

## 📊 Table API - Core Operations

### **1. Reading Data (GET)**

#### **Get All Records**
```http
GET /api/now/table/incident
```

#### **Get Specific Record**
```http
GET /api/now/table/incident/{sys_id}
```

#### **Get Records with Query**
```http
GET /api/now/table/incident?sysparm_query=priority=1^state!=6
```

### **2. Creating Data (POST)**
```http
POST /api/now/table/incident
Content-Type: application/json

{
  "short_description": "User cannot access email",
  "priority": "3",
  "category": "Software",
  "caller_id": "5137153cc0a8016c00e723563df59c3d"
}
```

### **3. Updating Data (PUT/PATCH)**
```http
PATCH /api/now/table/incident/{sys_id}
Content-Type: application/json

{
  "state": "2",
  "assigned_to": "6816f79cc0a8016401c5a33be04be441"
}
```

### **4. Deleting Data (DELETE)**
```http
DELETE /api/now/table/incident/{sys_id}
```

---

## 🔍 ServiceNow Query Parameters

### **Essential Query Parameters**

#### **sysparm_query** - Data Filtering
ServiceNow's powerful query language for filtering records:

```http
# Single condition
?sysparm_query=priority=1

# Multiple conditions with AND
?sysparm_query=priority=1^state!=6

# Multiple conditions with OR
?sysparm_query=priority=1^ORpriority=2

# Complex nested conditions
?sysparm_query=priority=1^state!=6^caller_id.department=IT
```

#### **sysparm_fields** - Field Selection
Limit returned fields for performance:

```http
# Select specific fields
?sysparm_fields=number,short_description,priority,state

# Include related table fields
?sysparm_fields=number,short_description,caller_id.name,assigned_to.name
```

#### **sysparm_limit** - Pagination Control
```http
# Limit results
?sysparm_limit=50

# Combine with offset for pagination
?sysparm_limit=25&sysparm_offset=50
```

#### **sysparm_order_by** - Sorting
```http
# Sort ascending
?sysparm_order_by=sys_created_on

# Sort descending
?sysparm_order_by=^ORDERBYDESCsys_created_on

# Multiple sort fields
?sysparm_order_by=priority^ORDERBYDESCsys_created_on
```

### **Advanced Query Operators**

#### **Comparison Operators**
```http
# Equals
priority=1

# Not equals
state!=6

# Greater than / Less than
sys_created_on>javascript:gs.daysAgoEnd(7)

# Contains (case-insensitive)
short_descriptionCONTAINSemail

# Starts with
numberSTARTSWITHINC

# Is empty / Is not empty
assigned_toISEMPTY
caller_idISNOTEMPTY
```

#### **Date and Time Queries**
```http
# Records created today
sys_created_on>=javascript:gs.beginningOfToday()

# Records from last 7 days
sys_created_on>javascript:gs.daysAgoEnd(7)

# Records in date range
sys_created_on>=2025-01-01^sys_created_on<2025-02-01

# Relative date functions
sys_updated_on>javascript:gs.hoursAgo(24)
```

#### **Reference Field Queries**
```http
# Query by referenced table field
caller_id.department=IT

# Query by referenced table's referenced field
caller_id.manager.name=John Smith

# Multiple reference conditions
assigned_to.active=true^assigned_to.department=IT Support
```

---

## 🧩 ServiceNow Data Types and Field Handling

### **Common ServiceNow Field Types**

#### **Reference Fields**
Point to records in other tables:
```json
{
  "caller_id": {
    "link": "https://instance.service-now.com/api/now/table/sys_user/abc123",
    "value": "abc123"
  },
  "caller_id.name": "John Smith",
  "caller_id.email": "john.smith@company.com"
}
```

#### **Choice Fields**
Predefined options with display values:
```json
{
  "priority": {
    "value": "1",
    "display_value": "Critical"
  },
  "state": {
    "value": "2", 
    "display_value": "In Progress"
  }
}
```

#### **Date/Time Fields**
ISO 8601 format:
```json
{
  "sys_created_on": {
    "value": "2025-01-15 14:30:25",
    "display_value": "2025-01-15 14:30:25"
  }
}
```

### **Working with Display Values**
```http
# Get display values for choice/reference fields
?sysparm_display_value=all

# Get only display values
?sysparm_display_value=true

# Get both internal and display values
?sysparm_display_value=all
```

---

## 💼 ChatBot-Specific API Integration Patterns

### **ServiceNow API Client Implementation**
```csharp
public class ServiceNowApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _instanceUrl;
    private readonly ILogger<ServiceNowApiClient> _logger;

    public ServiceNowApiClient(string instanceUrl, string username, string password, ILogger<ServiceNowApiClient> logger)
    {
        _instanceUrl = instanceUrl.TrimEnd('/');
        _logger = logger;
        
        _httpClient = new HttpClient();
        
        // Basic Authentication
        var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{username}:{password}"));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<ServiceNowResponse<T>> GetRecordsAsync<T>(
        string tableName, 
        ServiceNowQuery query = null, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            var url = BuildApiUrl(tableName, query);
            _logger.LogDebug("ServiceNow GET request: {Url}", url);

            var response = await _httpClient.GetAsync(url, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var jsonContent = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<ServiceNowResponse<T>>(jsonContent, GetJsonOptions());
                
                _logger.LogInformation("ServiceNow query returned {Count} records from {Table}", 
                    result.Result?.Count ?? 0, tableName);
                
                return result;
            }
            
            await HandleErrorResponse(response);
            return new ServiceNowResponse<T> { Result = new List<T>() };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying ServiceNow table {Table}", tableName);
            throw new ServiceNowApiException($"Failed to query {tableName}: {ex.Message}", ex);
        }
    }

    public async Task<T> GetRecordAsync<T>(string tableName, string sysId, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"{_instanceUrl}/api/now/table/{tableName}/{sysId}";
            _logger.LogDebug("ServiceNow GET record request: {Url}", url);

            var response = await _httpClient.GetAsync(url, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var jsonContent = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<ServiceNowSingleResponse<T>>(jsonContent, GetJsonOptions());
                
                _logger.LogInformation("ServiceNow record retrieved: {SysId} from {Table}", sysId, tableName);
                return result.Result;
            }
            
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("ServiceNow record not found: {SysId} in {Table}", sysId, tableName);
                return default(T);
            }
            
            await HandleErrorResponse(response);
            return default(T);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving ServiceNow record {SysId} from {Table}", sysId, tableName);
            throw new ServiceNowApiException($"Failed to retrieve record {sysId}: {ex.Message}", ex);
        }
    }

    private string BuildApiUrl(string tableName, ServiceNowQuery query)
    {
        var urlBuilder = new StringBuilder($"{_instanceUrl}/api/now/table/{tableName}");
        
        if (query != null)
        {
            var queryParams = new List<string>();
            
            if (!string.IsNullOrEmpty(query.Query))
                queryParams.Add($"sysparm_query={Uri.EscapeDataString(query.Query)}");
            
            if (query.Fields?.Any() == true)
                queryParams.Add($"sysparm_fields={string.Join(",", query.Fields)}");
            
            if (query.Limit > 0)
                queryParams.Add($"sysparm_limit={query.Limit}");
            
            if (query.Offset > 0)
                queryParams.Add($"sysparm_offset={query.Offset}");
            
            if (!string.IsNullOrEmpty(query.OrderBy))
                queryParams.Add($"sysparm_order_by={Uri.EscapeDataString(query.OrderBy)}");
            
            if (query.DisplayValue != ServiceNowDisplayValue.Default)
                queryParams.Add($"sysparm_display_value={query.DisplayValue.ToString().ToLower()}");
            
            if (queryParams.Any())
                urlBuilder.Append($"?{string.Join("&", queryParams)}");
        }
        
        return urlBuilder.ToString();
    }

    private async Task HandleErrorResponse(HttpResponseMessage response)
    {
        var errorContent = await response.Content.ReadAsStringAsync();
        _logger.LogError("ServiceNow API error {StatusCode}: {Error}", response.StatusCode, errorContent);
        
        try
        {
            var errorResponse = JsonSerializer.Deserialize<ServiceNowErrorResponse>(errorContent);
            throw new ServiceNowApiException(
                $"ServiceNow API error: {errorResponse.Error?.Message ?? response.ReasonPhrase}");
        }
        catch (JsonException)
        {
            throw new ServiceNowApiException(
                $"ServiceNow API error {response.StatusCode}: {response.ReasonPhrase}");
        }
    }

    private JsonSerializerOptions GetJsonOptions()
    {
        return new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
```

### **Query Builder for Natural Language Integration**
```csharp
public class ServiceNowQueryBuilder
{
    private string _query = "";
    private readonly List<string> _fields = new();
    private int _limit = 0;
    private int _offset = 0;
    private string _orderBy = "";
    private ServiceNowDisplayValue _displayValue = ServiceNowDisplayValue.Default;

    public ServiceNowQueryBuilder WhereEquals(string field, string value)
    {
        AddCondition($"{field}={EscapeValue(value)}");
        return this;
    }

    public ServiceNowQueryBuilder WhereNotEquals(string field, string value)
    {
        AddCondition($"{field}!={EscapeValue(value)}");
        return this;
    }

    public ServiceNowQueryBuilder WhereContains(string field, string value)
    {
        AddCondition($"{field}CONTAINS{EscapeValue(value)}");
        return this;
    }

    public ServiceNowQueryBuilder WhereIn(string field, params string[] values)
    {
        var escapedValues = values.Select(EscapeValue);
        AddCondition($"{field}IN{string.Join(",", escapedValues)}");
        return this;
    }

    public ServiceNowQueryBuilder WhereAssignedTo(string userName)
    {
        if (!string.IsNullOrEmpty(userName))
        {
            // Handle both display name and sys_id
            if (userName.Contains("@"))
            {
                AddCondition($"assigned_to.email={EscapeValue(userName)}");
            }
            else
            {
                AddCondition($"assigned_to.nameCONTAINS{EscapeValue(userName)}");
            }
        }
        return this;
    }

    public ServiceNowQueryBuilder WherePriority(int priority)
    {
        AddCondition($"priority={priority}");
        return this;
    }

    public ServiceNowQueryBuilder WherePriorityAtMost(int maxPriority)
    {
        AddCondition($"priority<={maxPriority}");
        return this;
    }

    public ServiceNowQueryBuilder WhereState(params string[] states)
    {
        if (states.Any())
        {
            var stateConditions = states.Select(s => $"state={EscapeValue(s)}");
            AddCondition($"({string.Join("^OR", stateConditions)})");
        }
        return this;
    }

    public ServiceNowQueryBuilder WhereCreatedInLastDays(int days)
    {
        AddCondition($"sys_created_on>javascript:gs.daysAgoEnd({days})");
        return this;
    }

    public ServiceNowQueryBuilder WhereNotEmpty(string field)
    {
        AddCondition($"{field}ISNOTEMPTY");
        return this;
    }

    public ServiceNowQueryBuilder WhereEmpty(string field)
    {
        AddCondition($"{field}ISEMPTY");
        return this;
    }

    public ServiceNowQueryBuilder SelectFields(params string[] fields)
    {
        _fields.AddRange(fields);
        return this;
    }

    public ServiceNowQueryBuilder Limit(int limit)
    {
        _limit = limit;
        return this;
    }

    public ServiceNowQueryBuilder Offset(int offset)
    {
        _offset = offset;
        return this;
    }

    public ServiceNowQueryBuilder OrderBy(string field, bool descending = false)
    {
        _orderBy = descending ? $"^ORDERBYDESC{field}" : field;
        return this;
    }

    public ServiceNowQueryBuilder DisplayValues(ServiceNowDisplayValue displayValue)
    {
        _displayValue = displayValue;
        return this;
    }

    public ServiceNowQuery Build()
    {
        return new ServiceNowQuery
        {
            Query = _query,
            Fields = _fields.Any() ? _fields.ToArray() : null,
            Limit = _limit,
            Offset = _offset,
            OrderBy = _orderBy,
            DisplayValue = _displayValue
        };
    }

    private void AddCondition(string condition)
    {
        if (!string.IsNullOrEmpty(_query))
        {
            _query += "^";
        }
        _query += condition;
    }

    private string EscapeValue(string value)
    {
        // ServiceNow query value escaping
        return value?.Replace("^", "%5E")
                   ?.Replace("=", "%3D")
                   ?.Replace("!", "%21") ?? "";
    }
}
```

### **Data Models for ServiceNow Integration**
```csharp
public class ServiceNowQuery
{
    public string Query { get; set; } = "";
    public string[] Fields { get; set; }
    public int Limit { get; set; } = 0;
    public int Offset { get; set; } = 0;
    public string OrderBy { get; set; } = "";
    public ServiceNowDisplayValue DisplayValue { get; set; } = ServiceNowDisplayValue.Default;
}

public enum ServiceNowDisplayValue
{
    Default,
    True,
    False,
    All
}

public class ServiceNowResponse<T>
{
    public List<T> Result { get; set; } = new();
}

public class ServiceNowSingleResponse<T>
{
    public T Result { get; set; }
}

public class ServiceNowIncident
{
    [JsonPropertyName("sys_id")]
    public string SysId { get; set; } = "";
    
    [JsonPropertyName("number")]
    public string Number { get; set; } = "";
    
    [JsonPropertyName("short_description")]
    public string ShortDescription { get; set; } = "";
    
    [JsonPropertyName("description")]
    public string Description { get; set; } = "";
    
    [JsonPropertyName("priority")]
    public ServiceNowChoiceField Priority { get; set; } = new();
    
    [JsonPropertyName("state")]
    public ServiceNowChoiceField State { get; set; } = new();
    
    [JsonPropertyName("assigned_to")]
    public ServiceNowReferenceField AssignedTo { get; set; } = new();
    
    [JsonPropertyName("caller_id")]
    public ServiceNowReferenceField CallerId { get; set; } = new();
    
    [JsonPropertyName("category")]
    public string Category { get; set; } = "";
    
    [JsonPropertyName("subcategory")]
    public string Subcategory { get; set; } = "";
    
    [JsonPropertyName("sys_created_on")]
    public ServiceNowDateTimeField CreatedOn { get; set; } = new();
    
    [JsonPropertyName("sys_updated_on")]
    public ServiceNowDateTimeField UpdatedOn { get; set; } = new();
    
    [JsonPropertyName("due_date")]
    public ServiceNowDateTimeField DueDate { get; set; } = new();
}

public class ServiceNowChoiceField
{
    [JsonPropertyName("value")]
    public string Value { get; set; } = "";
    
    [JsonPropertyName("display_value")]
    public string DisplayValue { get; set; } = "";
}

public class ServiceNowReferenceField
{
    [JsonPropertyName("value")]
    public string Value { get; set; } = "";
    
    [JsonPropertyName("display_value")]
    public string DisplayValue { get; set; } = "";
    
    [JsonPropertyName("link")]
    public string Link { get; set; } = "";
}

public class ServiceNowDateTimeField
{
    [JsonPropertyName("value")]
    public string Value { get; set; } = "";
    
    [JsonPropertyName("display_value")]
    public string DisplayValue { get; set; } = "";
    
    public DateTime? ToDateTime()
    {
        if (DateTime.TryParse(Value, out var result))
            return result;
        return null;
    }
}

public class ServiceNowErrorResponse
{
    public ServiceNowError Error { get; set; }
}

public class ServiceNowError
{
    public string Message { get; set; }
    public string Detail { get; set; }
}

public class ServiceNowApiException : Exception
{
    public ServiceNowApiException(string message) : base(message) { }
    public ServiceNowApiException(string message, Exception innerException) : base(message, innerException) { }
}
```

---

## 🧪 API Testing and Validation

### **Testing ServiceNow API Connectivity**
```csharp
public class ServiceNowApiTester
{
    private readonly ServiceNowApiClient _client;
    private readonly ILogger<ServiceNowApiTester> _logger;

    public async Task<ApiValidationReport> ValidateApiAccess()
    {
        var report = new ApiValidationReport();

        // Test 1: Basic connectivity
        await TestBasicConnectivity(report);
        
        // Test 2: Incident table access
        await TestIncidentAccess(report);
        
        // Test 3: User table access  
        await TestUserAccess(report);
        
        // Test 4: Query functionality
        await TestQueryFunctionality(report);

        return report;
    }

    private async Task TestBasicConnectivity(ApiValidationReport report)
    {
        var test = new ApiTestResult { Name = "Basic Connectivity", Timestamp = DateTime.UtcNow };
        
        try
        {
            // Test with a simple table list request
            var response = await _client.GetRecordsAsync<Dictionary<string, object>>(
                "sys_db_object", 
                new ServiceNowQueryBuilder().Limit(1).Build());
            
            test.Passed = response?.Result?.Any() == true;
            test.Message = test.Passed ? "Successfully connected to ServiceNow" : "No response from ServiceNow";
        }
        catch (Exception ex)
        {
            test.Passed = false;
            test.Message = $"Connection failed: {ex.Message}";
        }
        
        report.Tests.Add(test);
    }

    private async Task TestIncidentAccess(ApiValidationReport report)
    {
        var test = new ApiTestResult { Name = "Incident Table Access", Timestamp = DateTime.UtcNow };
        
        try
        {
            var query = new ServiceNowQueryBuilder()
                .Limit(1)
                .SelectFields("sys_id", "number", "short_description")
                .Build();
                
            var response = await _client.GetRecordsAsync<ServiceNowIncident>("incident", query);
            
            test.Passed = response != null;
            test.Message = test.Passed 
                ? $"Successfully accessed incident table. Found {response.Result?.Count ?? 0} records"
                : "Could not access incident table";
        }
        catch (Exception ex)
        {
            test.Passed = false;
            test.Message = $"Incident access failed: {ex.Message}";
        }
        
        report.Tests.Add(test);
    }

    private async Task TestQueryFunctionality(ApiValidationReport report)
    {
        var test = new ApiTestResult { Name = "Query Functionality", Timestamp = DateTime.UtcNow };
        
        try
        {
            var query = new ServiceNowQueryBuilder()
                .WherePriority(1)
                .WhereState("1", "2")  // New, In Progress
                .Limit(5)
                .DisplayValues(ServiceNowDisplayValue.All)
                .Build();
                
            var response = await _client.GetRecordsAsync<ServiceNowIncident>("incident", query);
            
            test.Passed = response != null;
            test.Message = test.Passed 
                ? $"Query executed successfully. Found {response.Result?.Count ?? 0} high priority incidents"
                : "Query execution failed";
        }
        catch (Exception ex)
        {
            test.Passed = false;
            test.Message = $"Query test failed: {ex.Message}";
        }
        
        report.Tests.Add(test);
    }
}
```

---

## 🎯 Performance Optimization

### **Efficient Field Selection**
```csharp
// ❌ Bad: Retrieves all fields (slow, large response)
var allFieldsQuery = new ServiceNowQueryBuilder().Build();

// ✅ Good: Only retrieve needed fields
var efficientQuery = new ServiceNowQueryBuilder()
    .SelectFields("sys_id", "number", "short_description", "priority", "state")
    .Build();
```

### **Smart Pagination**
```csharp
public async Task<List<ServiceNowIncident>> GetAllIncidentsAsync(string query, int batchSize = 100)
{
    var allIncidents = new List<ServiceNowIncident>();
    int offset = 0;
    bool hasMore = true;

    while (hasMore)
    {
        var batchQuery = new ServiceNowQueryBuilder()
            .WhereContains("short_description", query)
            .Limit(batchSize)
            .Offset(offset)
            .SelectFields("sys_id", "number", "short_description", "priority", "state")
            .Build();

        var response = await _client.GetRecordsAsync<ServiceNowIncident>("incident", batchQuery);
        
        if (response?.Result?.Any() == true)
        {
            allIncidents.AddRange(response.Result);
            offset += batchSize;
            hasMore = response.Result.Count == batchSize;
        }
        else
        {
            hasMore = false;
        }
    }

    return allIncidents;
}
```

### **Response Caching Strategy**
```csharp
public class CachedServiceNowClient
{
    private readonly ServiceNowApiClient _client;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _defaultCacheDuration = TimeSpan.FromMinutes(5);

    public async Task<ServiceNowResponse<T>> GetRecordsWithCacheAsync<T>(
        string tableName, 
        ServiceNowQuery query, 
        TimeSpan? cacheDuration = null)
    {
        var cacheKey = $"servicenow_{tableName}_{query.GetHashCode()}";
        
        if (_cache.TryGetValue(cacheKey, out ServiceNowResponse<T> cachedResult))
        {
            return cachedResult;
        }

        var result = await _client.GetRecordsAsync<T>(tableName, query);
        
        _cache.Set(cacheKey, result, cacheDuration ?? _defaultCacheDuration);
        
        return result;
    }
}
```

---

## 🎯 Next Steps

### **What You've Learned**
- ✅ ServiceNow REST API architecture and Table API operations
- ✅ Advanced query building with sysparm parameters
- ✅ ServiceNow data types and field handling
- ✅ Production-ready API client implementation
- ✅ Performance optimization techniques
- ✅ Error handling and testing strategies

### **Ready for Integration**
You're now prepared to:
1. **Build ServiceNow Plugins**: Create Semantic Kernel plugins that query ServiceNow
2. **Handle Complex Queries**: Translate natural language to ServiceNow API calls
3. **Format Responses**: Present ServiceNow data in conversational, user-friendly formats
4. **Implement Caching**: Add performance optimization for ChatBot responsiveness
5. **Handle Errors**: Provide graceful error handling and user feedback

**Next Step**: [Common Integration Patterns](./common-patterns.md) →
