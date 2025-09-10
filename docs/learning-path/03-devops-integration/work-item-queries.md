# 🔍 Work Item Queries with WIQL

Master the Work Item Query Language (WIQL) to build sophisticated ChatBot queries that can retrieve exactly the DevOps data your users need. Learn to transform natural language requests into precise database queries.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Master WIQL syntax and query construction
- ✅ Build dynamic queries from user input
- ✅ Handle complex filtering and sorting scenarios
- ✅ Optimize query performance for ChatBot responsiveness
- ✅ Implement error handling for malformed queries
- ✅ Create reusable query builders for common scenarios

## ⏱️ Time Investment
**Estimated Time**: 60-75 minutes

---

## 📚 WIQL Fundamentals

### **What is WIQL?**
**Work Item Query Language (WIQL)** is a SQL-like language specifically designed for querying Azure DevOps work items. It provides powerful filtering, sorting, and data retrieval capabilities.

### **Basic WIQL Structure**
```sql
SELECT [field1], [field2], [field3]
FROM WorkItems
WHERE [condition1] AND [condition2]
ORDER BY [sort_field] [ASC|DESC]
```

### **Key Differences from SQL**
- **Field Names**: Use square brackets with full field references
- **String Matching**: Case-insensitive by default  
- **Date Handling**: Special functions for date operations
- **Hierarchical Data**: Support for area paths and iteration paths
- **Limited Joins**: No complex table joins (work items are self-contained)

---

## 🏗️ Field Reference System

### **System Fields (Always Available)**
```sql
[System.Id]              -- Work item ID (1234)
[System.Title]           -- Work item title  
[System.WorkItemType]    -- Type (Bug, User Story, Task, etc.)
[System.State]           -- Current state (New, Active, Resolved, Closed)
[System.AssignedTo]      -- Person assigned to item
[System.CreatedBy]       -- Person who created item
[System.CreatedDate]     -- When item was created
[System.ChangedDate]     -- When item was last modified
[System.AreaPath]        -- Project area hierarchy
[System.IterationPath]   -- Sprint/iteration assignment
[System.Tags]            -- Tags associated with item
```

### **Common Process-Specific Fields**
```sql
-- Priority and Severity (Agile/Basic/CMMI)
[Microsoft.VSTS.Common.Priority]     -- 1, 2, 3, 4 (1=highest)
[Microsoft.VSTS.Common.Severity]     -- 1 - Critical, 2 - High, etc.

-- Effort and Estimation
[Microsoft.VSTS.Scheduling.Effort]   -- Story points or effort estimate
[Microsoft.VSTS.Scheduling.OriginalEstimate] -- Original time estimate
[Microsoft.VSTS.Scheduling.CompletedWork]    -- Time spent
[Microsoft.VSTS.Scheduling.RemainingWork]    -- Time remaining

-- Bug-Specific Fields
[Microsoft.VSTS.TCM.ReproSteps]      -- Steps to reproduce
[System.Description]                 -- Bug description
[Microsoft.VSTS.Common.ResolvedReason] -- How bug was resolved

-- User Story Fields  
[Microsoft.VSTS.Common.AcceptanceCriteria] -- Acceptance criteria
[Microsoft.VSTS.Scheduling.StoryPoints]    -- Story point estimate
```

### **Custom Fields**
```sql
-- Custom fields follow organization naming
[Custom.TeamName]           -- Example custom field
[MyCompany.Component]       -- Another custom field
[System.Custom.Priority]    -- Custom priority field
```

---

## 🔍 Building WIQL Queries

### **Simple Queries**

#### **Get All Bugs**
```sql
SELECT [System.Id], [System.Title], [System.State]
FROM WorkItems  
WHERE [System.WorkItemType] = 'Bug'
```

#### **Get Work Items by Assignee**
```sql
SELECT [System.Id], [System.Title], [System.WorkItemType]
FROM WorkItems
WHERE [System.AssignedTo] = 'Steve Johnson <steve@company.com>'
```

#### **Get High Priority Items**
```sql  
SELECT [System.Id], [System.Title], [Microsoft.VSTS.Common.Priority]
FROM WorkItems
WHERE [Microsoft.VSTS.Common.Priority] <= 2
  AND [System.State] <> 'Closed'
ORDER BY [Microsoft.VSTS.Common.Priority]
```

### **Complex Queries**

#### **Sprint Backlog Query**
```sql
SELECT [System.Id], [System.Title], [System.WorkItemType], [System.State]
FROM WorkItems  
WHERE [System.IterationPath] = 'MyProject\Sprint 15'
  AND [System.WorkItemType] IN ('User Story', 'Bug', 'Task')
  AND [System.State] <> 'Removed'
ORDER BY [Microsoft.VSTS.Common.Priority], [System.WorkItemType], [System.CreatedDate]
```

#### **Team Workload Analysis**
```sql
SELECT [System.Id], [System.Title], [System.AssignedTo], [Microsoft.VSTS.Common.Priority]
FROM WorkItems
WHERE [System.AreaPath] UNDER 'MyProject\Frontend Team'
  AND [System.State] IN ('New', 'Active', 'Committed')
  AND [System.WorkItemType] <> 'Task'
ORDER BY [System.AssignedTo], [Microsoft.VSTS.Common.Priority]
```

#### **Recent Bug Analysis**  
```sql
SELECT [System.Id], [System.Title], [System.CreatedBy], [Microsoft.VSTS.Common.Severity]
FROM WorkItems
WHERE [System.WorkItemType] = 'Bug'
  AND [System.CreatedDate] >= @Today - 7
  AND [Microsoft.VSTS.Common.Priority] <= 2
ORDER BY [System.CreatedDate] DESC
```

---

## 🎯 Dynamic Query Building

### **Query Builder for ChatBot Integration**
```csharp
public class WIQLQueryBuilder
{
    private readonly List<string> _selectFields = new();
    private readonly List<string> _whereConditions = new();
    private readonly List<string> _orderByFields = new();
    private string _fromClause = "WorkItems";

    public WIQLQueryBuilder Select(params string[] fields)
    {
        _selectFields.AddRange(fields);
        return this;
    }

    public WIQLQueryBuilder WhereAssignedTo(string assigneeName)
    {
        if (!string.IsNullOrEmpty(assigneeName))
        {
            _whereConditions.Add($"[System.AssignedTo] CONTAINS '{EscapeWiqlString(assigneeName)}'");
        }
        return this;
    }

    public WIQLQueryBuilder WhereWorkItemType(string workItemType)
    {
        if (!string.IsNullOrEmpty(workItemType))
        {
            _whereConditions.Add($"[System.WorkItemType] = '{EscapeWiqlString(workItemType)}'");
        }
        return this;
    }

    public WIQLQueryBuilder WherePriority(int maxPriority)
    {
        _whereConditions.Add($"[Microsoft.VSTS.Common.Priority] <= {maxPriority}");
        return this;
    }

    public WIQLQueryBuilder WhereState(params string[] states)
    {
        if (states.Any())
        {
            var stateList = string.Join("', '", states.Select(EscapeWiqlString));
            _whereConditions.Add($"[System.State] IN ('{stateList}')");
        }
        return this;
    }

    public WIQLQueryBuilder WhereCreatedInLastDays(int days)
    {
        _whereConditions.Add($"[System.CreatedDate] >= @Today - {days}");
        return this;
    }

    public WIQLQueryBuilder WhereAreaPath(string areaPath, bool includeSubAreas = true)
    {
        if (!string.IsNullOrEmpty(areaPath))
        {
            var op = includeSubAreas ? "UNDER" : "=";
            _whereConditions.Add($"[System.AreaPath] {op} '{EscapeWiqlString(areaPath)}'");
        }
        return this;
    }

    public WIQLQueryBuilder OrderBy(string field, bool descending = false)
    {
        var direction = descending ? "DESC" : "ASC";
        _orderByFields.Add($"[{field}] {direction}");
        return this;
    }

    public string Build()
    {
        var query = new StringBuilder();

        // SELECT clause
        if (!_selectFields.Any())
        {
            _selectFields.AddRange(new[] { "System.Id", "System.Title", "System.State" });
        }
        query.AppendLine($"SELECT [{string.Join("], [", _selectFields)}]");

        // FROM clause
        query.AppendLine($"FROM {_fromClause}");

        // WHERE clause
        if (_whereConditions.Any())
        {
            query.AppendLine($"WHERE {string.Join(" AND ", _whereConditions)}");
        }

        // ORDER BY clause
        if (_orderByFields.Any())
        {
            query.AppendLine($"ORDER BY {string.Join(", ", _orderByFields)}");
        }

        return query.ToString();
    }

    private string EscapeWiqlString(string input)
    {
        // Escape single quotes to prevent WIQL injection
        return input.Replace("'", "''");
    }
}
```

### **Using the Query Builder**
```csharp
public class DevOpsQueryService
{
    public async Task<List<WorkItem>> GetWorkItemsForChatBot(ChatBotQuery query)
    {
        var wiqlBuilder = new WIQLQueryBuilder()
            .Select("System.Id", "System.Title", "System.State", "System.AssignedTo", "Microsoft.VSTS.Common.Priority");

        // Apply filters based on user request
        if (!string.IsNullOrEmpty(query.AssigneeName))
        {
            wiqlBuilder.WhereAssignedTo(query.AssigneeName);
        }

        if (!string.IsNullOrEmpty(query.WorkItemType))
        {
            wiqlBuilder.WhereWorkItemType(query.WorkItemType);
        }

        if (query.MaxPriority.HasValue)
        {
            wiqlBuilder.WherePriority(query.MaxPriority.Value);
        }

        if (query.DaysBack.HasValue)
        {
            wiqlBuilder.WhereCreatedInLastDays(query.DaysBack.Value);
        }

        // Default ordering
        wiqlBuilder.OrderBy("Microsoft.VSTS.Common.Priority")
                  .OrderBy("System.CreatedDate", descending: true);

        var wiqlQuery = wiqlBuilder.Build();
        return await ExecuteWIQLQuery(wiqlQuery);
    }
}

public class ChatBotQuery
{
    public string? AssigneeName { get; set; }
    public string? WorkItemType { get; set; }
    public int? MaxPriority { get; set; }
    public int? DaysBack { get; set; }
    public List<string> States { get; set; } = new();
    public string? AreaPath { get; set; }
}
```

---

## 🧠 Natural Language to WIQL Translation

### **Pattern Recognition for ChatBot Queries**
```csharp
public class NaturalLanguageQueryTranslator
{
    private readonly Dictionary<string, string> _assigneePatterns = new()
    {
        [@"\bmy\b"] = "@Me",
        [@"\bsteve'?s?\b"] = "Steve",
        [@"\bassigned to (\w+)"] = "$1",
        [@"\b(\w+)'s (bugs|tasks|items)"] = "$1"
    };

    private readonly Dictionary<string, string> _priorityPatterns = new()
    {
        [@"\bcritical\b|\bp1\b|\bhigh priority\b"] = "1",
        [@"\bhigh\b|\bp2\b"] = "2", 
        [@"\bmedium\b|\bp3\b"] = "3",
        [@"\blow\b|\bp4\b"] = "4"
    };

    private readonly Dictionary<string, string> _typePatterns = new()
    {
        [@"\bbug(s)?\b"] = "Bug",
        [@"\bstory\b|\bstories\b|\buser story\b"] = "User Story", 
        [@"\btask(s)?\b"] = "Task",
        [@"\bfeature(s)?\b"] = "Feature"
    };

    public ChatBotQuery TranslateToQuery(string naturalLanguageInput)
    {
        var query = new ChatBotQuery();
        var input = naturalLanguageInput.ToLowerInvariant();

        // Extract assignee
        query.AssigneeName = ExtractAssignee(input);
        
        // Extract work item type
        query.WorkItemType = ExtractWorkItemType(input);
        
        // Extract priority
        query.MaxPriority = ExtractPriority(input);
        
        // Extract time range
        query.DaysBack = ExtractTimeRange(input);
        
        // Extract states
        query.States = ExtractStates(input);

        return query;
    }

    private string? ExtractAssignee(string input)
    {
        foreach (var (pattern, replacement) in _assigneePatterns)
        {
            var match = Regex.Match(input, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return match.Groups.Count > 1 ? match.Groups[1].Value : replacement;
            }
        }
        return null;
    }

    private string? ExtractWorkItemType(string input)
    {
        foreach (var (pattern, workItemType) in _typePatterns)
        {
            if (Regex.IsMatch(input, pattern, RegexOptions.IgnoreCase))
            {
                return workItemType;
            }
        }
        return null;
    }

    private int? ExtractPriority(string input)
    {
        foreach (var (pattern, priority) in _priorityPatterns)
        {
            if (Regex.IsMatch(input, pattern, RegexOptions.IgnoreCase))
            {
                return int.Parse(priority);
            }
        }
        return null;
    }

    private int? ExtractTimeRange(string input)
    {
        var timePatterns = new Dictionary<string, int>
        {
            [@"\btoday\b"] = 1,
            [@"\byesterday\b"] = 1,
            [@"\bthis week\b|\bweek\b"] = 7,
            [@"\blast week\b"] = 7,
            [@"\bthis month\b|\bmonth\b"] = 30,
            [@"\bthis sprint\b|\bsprint\b"] = 14
        };

        foreach (var (pattern, days) in timePatterns)
        {
            if (Regex.IsMatch(input, pattern, RegexOptions.IgnoreCase))
            {
                return days;
            }
        }

        // Look for explicit number of days
        var dayMatch = Regex.Match(input, @"\blast (\d+) days?\b", RegexOptions.IgnoreCase);
        if (dayMatch.Success && int.TryParse(dayMatch.Groups[1].Value, out var dayCount))
        {
            return dayCount;
        }

        return null;
    }

    private List<string> ExtractStates(string input)
    {
        var statePatterns = new Dictionary<string, string>
        {
            [@"\bopen\b|\bactive\b"] = "Active",
            [@"\bnew\b"] = "New",
            [@"\bresolved\b"] = "Resolved",
            [@"\bclosed\b|\bcomplete\b"] = "Closed",
            [@"\bin progress\b|\bcommitted\b"] = "Committed"
        };

        var states = new List<string>();
        foreach (var (pattern, state) in statePatterns)
        {
            if (Regex.IsMatch(input, pattern, RegexOptions.IgnoreCase))
            {
                states.Add(state);
            }
        }

        // Default to active states if none specified
        if (!states.Any())
        {
            states.AddRange(new[] { "New", "Active", "Committed" });
        }

        return states;
    }
}
```

---

## 📊 Advanced WIQL Patterns

### **Hierarchical Queries**

#### **Area Path Hierarchy**
```sql
-- Get items from specific area (exact match)
WHERE [System.AreaPath] = 'MyProject\Frontend\Authentication'

-- Get items from area and all sub-areas (hierarchy)
WHERE [System.AreaPath] UNDER 'MyProject\Frontend'

-- Get items from multiple specific areas
WHERE [System.AreaPath] IN ('MyProject\Frontend', 'MyProject\Backend')
```

#### **Iteration Path Queries**
```sql
-- Current sprint items
WHERE [System.IterationPath] = 'MyProject\Sprint 15'

-- Items from current and next sprint
WHERE [System.IterationPath] IN ('MyProject\Sprint 15', 'MyProject\Sprint 16')

-- All items in current release
WHERE [System.IterationPath] UNDER 'MyProject\Release 3.0'
```

### **Date and Time Queries**

#### **Relative Date Functions**
```sql
-- Items created today
WHERE [System.CreatedDate] = @Today

-- Items modified in the last 7 days
WHERE [System.ChangedDate] >= @Today - 7

-- Items created this month
WHERE [System.CreatedDate] >= @Today - 30
```

#### **Absolute Date Queries**
```sql
-- Items created after specific date
WHERE [System.CreatedDate] >= '2025-01-01'

-- Items in date range
WHERE [System.CreatedDate] >= '2025-01-01' 
  AND [System.CreatedDate] < '2025-02-01'
```

### **Text Search and Matching**

#### **Contains Searches**
```sql
-- Assignee contains partial name
WHERE [System.AssignedTo] CONTAINS 'Steve'

-- Title contains specific keywords
WHERE [System.Title] CONTAINS 'login'

-- Tags contain specific values
WHERE [System.Tags] CONTAINS 'security'
```

#### **Exact Match vs Partial Match**
```sql
-- Exact match (case-insensitive)
WHERE [System.AssignedTo] = 'Steve Johnson <steve@company.com>'

-- Partial match (case-insensitive)
WHERE [System.AssignedTo] CONTAINS 'Steve'

-- Multiple keyword search
WHERE [System.Title] CONTAINS 'login' 
  AND [System.Title] CONTAINS 'error'
```

#### **Advanced Text Search**
```sql
-- Multiple values with OR
WHERE [System.AssignedTo] CONTAINS 'Steve' 
   OR [System.AssignedTo] CONTAINS 'Sarah'

-- Text exclusion
WHERE [System.Title] CONTAINS 'authentication' 
  AND NOT [System.Title] CONTAINS 'test'

-- Description search
WHERE [System.Description] CONTAINS 'database connection'
  AND [System.WorkItemType] = 'Bug'
```

---

## 🚀 Query Performance Optimization

### **Field Selection Best Practices**

#### **Select Only Needed Fields**
```sql
-- ❌ Inefficient - retrieves all fields
SELECT *
FROM WorkItems
WHERE [System.AssignedTo] CONTAINS 'Steve'

-- ✅ Efficient - select specific fields
SELECT [System.Id], [System.Title], [System.State]
FROM WorkItems  
WHERE [System.AssignedTo] CONTAINS 'Steve'
```

#### **Essential Fields for ChatBot Responses**
```sql
-- Minimal set for basic responses
SELECT [System.Id], [System.Title], [System.WorkItemType], [System.State]
FROM WorkItems
WHERE [conditions]

-- Extended set for detailed responses  
SELECT [System.Id], [System.Title], [System.WorkItemType], [System.State],
       [System.AssignedTo], [Microsoft.VSTS.Common.Priority], 
       [System.CreatedDate], [System.ChangedDate]
FROM WorkItems
WHERE [conditions]
```

### **Result Limiting and Paging**

#### **Limit Results for Performance**
```csharp
public class PerformantWIQLBuilder : WIQLQueryBuilder
{
    public WIQLQueryBuilder WithResultLimit(int maxResults = 100)
    {
        // Azure DevOps automatically limits results, but explicit limiting helps
        // Note: WIQL doesn't support TOP clause, so limit in code after query
        _maxResults = maxResults;
        return this;
    }

    public async Task<List<WorkItemSummary>> ExecuteWithLimits(WorkItemTrackingHttpClient client)
    {
        var query = Build();
        var queryResult = await client.QueryByWiqlAsync(new Wiql { Query = query });
        
        // Limit work item IDs before retrieving details
        var limitedIds = queryResult.WorkItems?.Take(_maxResults).Select(wi => wi.Id).ToArray() ?? Array.Empty<int>();
        
        if (!limitedIds.Any()) return new List<WorkItemSummary>();
        
        var workItems = await client.GetWorkItemsAsync(limitedIds, expand: WorkItemExpand.Fields);
```

### **Indexing and Query Optimization**

#### **Use Indexed Fields When Possible**
```sql
-- ✅ Efficient - System fields are indexed
WHERE [System.AssignedTo] = 'user'
WHERE [System.State] = 'Active'
WHERE [System.WorkItemType] = 'Bug'
WHERE [System.CreatedDate] >= @Today - 7

-- ⚠️ Less efficient - Custom fields may not be indexed
WHERE [Custom.TeamName] = 'Frontend'
WHERE [Custom.Component] = 'Authentication'
```

#### **Optimize Date Queries**
```sql
-- ✅ Efficient - Use relative dates when possible
WHERE [System.CreatedDate] >= @Today - 30

-- ✅ Efficient - Specific date ranges
WHERE [System.CreatedDate] >= '2024-01-01' 
  AND [System.CreatedDate] < '2024-02-01'

-- ❌ Inefficient - Avoid complex date calculations
WHERE DATEDIFF(day, [System.CreatedDate], GETDATE()) <= 30
```

### **Caching Strategies**

#### **Query Result Caching**
```csharp
public class CachedQueryService
{
    private readonly IMemoryCache _cache;
    private readonly DevOpsQueryService _queryService;

    public async Task<List<WorkItemSummary>> GetWorkItemsWithCaching(
        ChatBotQuery query, 
        TimeSpan? cacheExpiration = null)
    {
        var cacheKey = GenerateCacheKey(query);
        var expiration = cacheExpiration ?? TimeSpan.FromMinutes(5);

        if (_cache.TryGetValue(cacheKey, out List<WorkItemSummary> cachedResults))
        {
            return cachedResults;
        }

        var results = await _queryService.GetWorkItemsForChatBot(query);
        
        _cache.Set(cacheKey, results, expiration);
        return results;
    }

    private string GenerateCacheKey(ChatBotQuery query)
    {
        var keyComponents = new[]
        {
            query.AssigneeName ?? "null",
            query.WorkItemType ?? "null",
            query.MaxPriority?.ToString() ?? "null",
            query.DaysBack?.ToString() ?? "null",
            string.Join(",", query.States.OrderBy(s => s))
        };
        
        return $"wiql_query_{string.Join("_", keyComponents).GetHashCode()}";
    }
}
```

---

## 🛡️ Error Handling and Validation

### **Common WIQL Errors and Solutions**

#### **Field Name Validation**
```csharp
public class WIQLValidator
{
    private readonly HashSet<string> _validSystemFields = new()
    {
        "System.Id", "System.Title", "System.WorkItemType", "System.State",
        "System.AssignedTo", "System.CreatedBy", "System.CreatedDate",
        "System.ChangedDate", "System.AreaPath", "System.IterationPath",
        "Microsoft.VSTS.Common.Priority", "Microsoft.VSTS.Common.Severity"
    };

    public ValidationResult ValidateQuery(string wiqlQuery)
    {
        var errors = new List<string>();
        
        // Check for SQL injection patterns
        if (ContainsDangerousPatterns(wiqlQuery))
        {
            errors.Add("Query contains potentially dangerous patterns");
        }
        
        // Validate field references
        var fieldReferences = ExtractFieldReferences(wiqlQuery);
        foreach (var field in fieldReferences)
        {
            if (!IsValidField(field))
            {
                errors.Add($"Unknown field reference: [{field}]");
            }
        }
        
        // Check query length
        if (wiqlQuery.Length > 4000)
        {
            errors.Add("Query is too long. Maximum length is 4000 characters.");
        }
        
        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors
        };
    }

    private bool ContainsDangerousPatterns(string query)
    {
        var dangerousPatterns = new[] { "--", "/*", "*/", ";", "DROP", "DELETE", "INSERT", "UPDATE" };
        return dangerousPatterns.Any(pattern => 
            query.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsValidField(string field)
    {
        return _validSystemFields.Contains(field) || 
               field.StartsWith("Custom.") || 
               field.StartsWith("Microsoft.VSTS.");
    }
}
```

### **Error Recovery Strategies**

#### **Graceful Degradation**
```csharp
public class RobustQueryService
{
    public async Task<QueryResult> ExecuteQueryWithFallbacks(ChatBotQuery query)
    {
        try
        {
            // Try the full query first
            return await ExecuteFullQuery(query);
        }
        catch (VssServiceException ex) when (IsFieldError(ex))
        {
            // Fallback: Remove custom fields and try again
            _logger.LogWarning("Custom field error, trying simplified query: {Error}", ex.Message);
            return await ExecuteSimplifiedQuery(query);
        }
        catch (VssServiceException ex) when (IsTimeoutError(ex))
        {
            // Fallback: Reduce result set and try again
            _logger.LogWarning("Query timeout, trying with limited results: {Error}", ex.Message);
            return await ExecuteLimitedQuery(query);
        }
        catch (Exception ex)
        {
            // Final fallback: Return error message
            _logger.LogError(ex, "All query attempts failed");
            return new QueryResult
            {
                Success = false,
                ErrorMessage = "Unable to retrieve work items. Please try a simpler query.",
                WorkItems = new List<WorkItemSummary>()
            };
        }
    }

    private async Task<QueryResult> ExecuteSimplifiedQuery(ChatBotQuery query)
    {
        // Use only basic system fields
        var builder = new WIQLQueryBuilder()
            .Select("System.Id", "System.Title", "System.State", "System.WorkItemType");
            
        ApplyBasicFilters(builder, query);
        return await ExecuteQuery(builder.Build());
    }
}
```

### **User Input Validation**

#### **Natural Language Input Sanitization**
```csharp
public class InputSanitizer
{
    public string SanitizeUserInput(string userInput)
    {
        if (string.IsNullOrWhiteSpace(userInput))
            return string.Empty;
            
        // Remove potential WIQL injection attempts
        var cleaned = userInput
            .Replace("'", "") // Remove single quotes
            .Replace(";", "") // Remove semicolons
            .Replace("--", "") // Remove SQL comments
            .Trim();
        
        // Limit length
        if (cleaned.Length > 200)
        {
            cleaned = cleaned.Substring(0, 200);
        }
        
        return cleaned;
    }
    
    public bool IsValidAssigneeName(string assigneeName)
    {
        if (string.IsNullOrWhiteSpace(assigneeName))
            return false;
            
        // Basic validation - alphanumeric characters, spaces, and common punctuation
        return Regex.IsMatch(assigneeName, @"^[a-zA-Z0-9\s\.\-_@]+$");
    }
}
```

---

## 💡 Best Practices and Tips

### **Security Best Practices**

#### **1. Input Validation and Sanitization**
```csharp
// Always validate and sanitize user input
public ChatBotQuery ValidateAndSanitizeQuery(string userInput)
{
    var sanitizer = new InputSanitizer();
    var translator = new NaturalLanguageQueryTranslator();
    
    var cleanInput = sanitizer.SanitizeUserInput(userInput);
    var query = translator.TranslateToQuery(cleanInput);
    
    // Apply security constraints
    query.MaxResults = Math.Min(query.MaxResults ?? 100, 200);
    
    return query;
}
```

#### **2. Principle of Least Privilege**
```csharp
// Only request necessary permissions for work item access
public class DevOpsPermissionManager
{
    public static readonly string[] RequiredScopes = new[]
    {
        "vso.work_read",           // Read work items
        "vso.project_read"         // Read project information
        // Avoid broader scopes like "vso.work_write" unless needed
    };
}
```

### **Performance Best Practices**

#### **1. Optimize Query Structure**
```sql
-- ✅ Good: Specific conditions first, less selective conditions last
WHERE [System.WorkItemType] = 'Bug'
  AND [System.AssignedTo] CONTAINS 'Steve'
  AND [System.CreatedDate] >= @Today - 30

-- ❌ Inefficient: Less selective conditions first
WHERE [System.CreatedDate] >= @Today - 30
  AND [System.AssignedTo] CONTAINS 'Steve'
  AND [System.WorkItemType] = 'Bug'
```

#### **2. Batch Operations**
```csharp
// Process multiple work items efficiently
public async Task<Dictionary<int, WorkItemSummary>> GetMultipleWorkItems(IEnumerable<int> ids)
{
    const int batchSize = 200; // Azure DevOps batch limit
    var results = new Dictionary<int, WorkItemSummary>();
    
    foreach (var batch in ids.Chunk(batchSize))
    {
        var workItems = await _witClient.GetWorkItemsAsync(batch);
        foreach (var item in workItems)
        {
            if (item.Id.HasValue)
            {
                results[item.Id.Value] = ParseWorkItem(item);
            }
        }
    }
    
    return results;
}
```

### **Maintainability Best Practices**

#### **1. Use Configuration for Common Values**
```json
// appsettings.json
{
  "WIQLSettings": {
    "DefaultMaxResults": 100,
    "CacheExpirationMinutes": 5,
    "DefaultFields": [
      "System.Id",
      "System.Title", 
      "System.State",
      "System.WorkItemType",
      "System.AssignedTo"
    ]
  }
}
```

#### **2. Create Reusable Query Templates**
```csharp
public static class QueryTemplates
{
    public static readonly Dictionary<string, string> CommonQueries = new()
    {
        ["my_active_items"] = """
            SELECT [System.Id], [System.Title], [System.State]
            FROM WorkItems
            WHERE [System.AssignedTo] = @Me
              AND [System.State] IN ('New', 'Active', 'Committed')
            ORDER BY [Microsoft.VSTS.Common.Priority]
            """,
            
        ["recent_bugs"] = """
            SELECT [System.Id], [System.Title], [System.CreatedBy]
            FROM WorkItems
            WHERE [System.WorkItemType] = 'Bug'
              AND [System.CreatedDate] >= @Today - {0}
            ORDER BY [System.CreatedDate] DESC
            """
    };
}
```

---

## 🎯 Common Query Patterns for ChatBots

### **Daily Standup Queries**

#### **"My Work for Today"**
```csharp
[KernelFunction]
[Description("Get work items assigned to the current user")]
public async Task<string> GetMyWorkItems()
{
    var query = new WIQLQueryBuilder()
        .Select("System.Id", "System.Title", "System.State", "Microsoft.VSTS.Common.Priority")
        .WhereAssignedTo("@Me")
        .WhereState("New", "Active", "Committed")
        .OrderBy("Microsoft.VSTS.Common.Priority")
        .Build();
    
    var results = await ExecuteQuery(query);
    return FormatWorkItemsForDisplay(results, "Your active work items");
}
```

#### **"Team Status Summary"**
```csharp
[KernelFunction]
[Description("Get summary of team's work item status")]
public async Task<string> GetTeamStatus(
    [Description("Team area path")] string teamAreaPath)
{
    var query = new WIQLQueryBuilder()
        .Select("System.Id", "System.Title", "System.AssignedTo", "System.State")
        .WhereAreaPath(teamAreaPath, includeSubAreas: true)
        .WhereState("New", "Active", "Committed")
        .OrderBy("System.AssignedTo")
        .Build();
    
    var results = await ExecuteQuery(query);
    return FormatTeamStatus(results);
}

private string FormatTeamStatus(List<WorkItemSummary> items)
{
    var groupedByPerson = items.GroupBy(wi => wi.AssignedTo ?? "Unassigned");
    var summary = new StringBuilder();
    
    summary.AppendLine("**Team Status Summary:**\n");
    
    foreach (var personGroup in groupedByPerson)
    {
        var personItems = personGroup.ToList();
        summary.AppendLine($"**{personGroup.Key}** ({personItems.Count} items):");
        
        foreach (var item in personItems.Take(3))
        {
            summary.AppendLine($"  • #{item.Id}: {item.Title} ({item.State})");
        }
        
        if (personItems.Count > 3)
        {
            summary.AppendLine($"  ... and {personItems.Count - 3} more items");
        }
        
        summary.AppendLine();
    }
    
    return summary.ToString();
}
```

### **Bug Triage Queries**

#### **"Critical Bugs Need Attention"**
```csharp
[KernelFunction]
[Description("Find critical bugs that need immediate attention")]
public async Task<string> GetCriticalBugs()
{
    var query = new WIQLQueryBuilder()
        .Select("System.Id", "System.Title", "System.CreatedDate", "System.AssignedTo")
        .WhereWorkItemType("Bug")
        .WherePriority(1) // P1 bugs only
        .WhereState("New", "Active")
        .OrderBy("System.CreatedDate", descending: false) // Oldest first
        .Build();
    
    var results = await ExecuteQuery(query);
    
    if (!results.Any())
    {
        return "🎉 No critical bugs found! Your team is doing great.";
    }
    
    var response = new StringBuilder();
    response.AppendLine($"⚠️ **{results.Count} Critical Bugs Need Attention:**\n");
    
    foreach (var bug in results)
    {
        var daysSinceCreated = (DateTime.Now - bug.CreatedDate).Days;
        var urgency = daysSinceCreated > 3 ? "🔴 URGENT" : 
                      daysSinceCreated > 1 ? "🟡 Aging" : "🟢 Recent";
        
        var assignee = string.IsNullOrEmpty(bug.AssignedTo) ? "**UNASSIGNED**" : bug.AssignedTo;
        
        response.AppendLine($"{urgency} #{bug.Id}: {bug.Title}");
        response.AppendLine($"   Assigned to: {assignee} | Created: {daysSinceCreated} days ago\n");
    }
    
    return response.ToString();
}
```

### **Sprint Planning Queries**

#### **"Sprint Capacity and Workload"**
```csharp
[KernelFunction]
[Description("Analyze sprint capacity and current workload")]
public async Task<string> GetSprintAnalysis(
    [Description("Sprint iteration path")] string sprintPath)
{
    var query = new WIQLQueryBuilder()
        .Select("System.Id", "System.Title", "System.AssignedTo", "System.State", 
                "Microsoft.VSTS.Scheduling.StoryPoints")
        .WhereIterationPath(sprintPath)
        .WhereWorkItemType("User Story", "Bug", "Task")
        .OrderBy("System.AssignedTo")
        .Build();
    
    var results = await ExecuteQuery(query);
    return AnalyzeSprintData(results, sprintPath);
}

private string AnalyzeSprintData(List<WorkItemSummary> items, string sprintPath)
{
    var analysis = new StringBuilder();
    analysis.AppendLine($"**Sprint Analysis: {sprintPath}**\n");
    
    // Overall metrics
    var totalItems = items.Count;
    var completedItems = items.Count(i => i.State == "Closed" || i.State == "Done");
    var totalStoryPoints = items.Sum(i => i.StoryPoints ?? 0);
    var completedStoryPoints = items.Where(i => i.State == "Closed" || i.State == "Done")
                                   .Sum(i => i.StoryPoints ?? 0);
    
    analysis.AppendLine($"📊 **Overall Progress:**");
    analysis.AppendLine($"   Items: {completedItems}/{totalItems} completed ({completedItems * 100 / Math.Max(totalItems, 1):F0}%)");
    analysis.AppendLine($"   Story Points: {completedStoryPoints}/{totalStoryPoints} completed ({completedStoryPoints * 100 / Math.Max(totalStoryPoints, 1):F0}%)\n");
    
    // By person
    var byAssignee = items.GroupBy(i => i.AssignedTo ?? "Unassigned");
    analysis.AppendLine($"👥 **By Team Member:**");
    
    foreach (var personGroup in byAssignee)
    {
        var personItems = personGroup.ToList();
        var personCompleted = personItems.Count(i => i.State == "Closed" || i.State == "Done");
        var personPoints = personItems.Sum(i => i.StoryPoints ?? 0);
        
        analysis.AppendLine($"   **{personGroup.Key}**: {personCompleted}/{personItems.Count} items, {personPoints} story points");
    }
    
    return analysis.ToString();
}
```

---

## 🧪 Testing and Validation

### **Query Testing Framework**

#### **Unit Tests for Query Builder**
```csharp
[TestClass]
public class WIQLQueryBuilderTests
{
    [TestMethod]
    public void BuildQuery_WithBasicConditions_GeneratesCorrectWIQL()
    {
        // Arrange
        var builder = new WIQLQueryBuilder();
        
        // Act
        var query = builder
            .Select("System.Id", "System.Title")
            .WhereAssignedTo("Steve")
            .WhereWorkItemType("Bug")
            .OrderBy("System.CreatedDate")
            .Build();
        
        // Assert
        var expected = """
            SELECT [System.Id], [System.Title]
            FROM WorkItems
            WHERE [System.AssignedTo] CONTAINS 'Steve' AND [System.WorkItemType] = 'Bug'
            ORDER BY [System.CreatedDate] ASC
            """;
            
        Assert.AreEqual(NormalizeWhitespace(expected), NormalizeWhitespace(query));
    }
    
    [TestMethod]
    public void WhereAssignedTo_WithSpecialCharacters_EscapesCorrectly()
    {
        // Arrange
        var builder = new WIQLQueryBuilder();
        
        // Act
        var query = builder
            .WhereAssignedTo("O'Connor")
            .Build();
        
        // Assert
        Assert.IsTrue(query.Contains("O''Connor"), "Single quotes should be escaped");
    }
    
    private string NormalizeWhitespace(string input) =>
        Regex.Replace(input.Trim(), @"\s+", " ");
}
```

### **Integration Testing**

#### **Test Against Live Azure DevOps**
```csharp
[TestClass]
public class DevOpsIntegrationTests
{
    private DevOpsQueryService _queryService;
    
    [TestInitialize]
    public void Setup()
    {
        var connectionString = Environment.GetEnvironmentVariable("AZDO_TEST_CONNECTION");
        var projectName = Environment.GetEnvironmentVariable("AZDO_TEST_PROJECT");
        
        if (string.IsNullOrEmpty(connectionString))
        {
            Assert.Inconclusive("Azure DevOps test connection not configured");
        }
        
        _queryService = new DevOpsQueryService(connectionString, projectName);
    }
    
    [TestMethod]
    public async Task GetWorkItems_WithValidQuery_ReturnsResults()
    {
        // Arrange
        var query = new ChatBotQuery
        {
            WorkItemType = "Bug",
            MaxPriority = 2,
            DaysBack = 30
        };
        
        // Act
        var results = await _queryService.GetWorkItemsForChatBot(query);
        
        // Assert
        Assert.IsNotNull(results);
        Assert.IsTrue(results.All(r => r.Type == "Bug"));
        Assert.IsTrue(results.All(r => r.Priority <= 2));
    }
}
```

### **Query Validation Tools**

#### **WIQL Syntax Validator**
```csharp
public class WIQLSyntaxValidator
{
    public ValidationResult ValidateWIQL(string wiqlQuery)
    {
        var errors = new List<string>();
        
        try
        {
            // Basic syntax validation
            if (!wiqlQuery.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("Query must start with SELECT");
            }
            
            if (!wiqlQuery.Contains("FROM WorkItems", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("Query must include 'FROM WorkItems'");
            }
            
            // Check for balanced brackets
            var openBrackets = wiqlQuery.Count(c => c == '[');
            var closeBrackets = wiqlQuery.Count(c => c == ']');
            if (openBrackets != closeBrackets)
            {
                errors.Add("Unbalanced field reference brackets");
            }
            
            // Validate field names
            var fieldPattern = @"\[([^\]]+)\]";
            var fields = Regex.Matches(wiqlQuery, fieldPattern)
                              .Cast<Match>()
                              .Select(m => m.Groups[1].Value)
                              .ToList();
                              
            foreach (var field in fields)
            {
                if (!IsValidFieldName(field))
                {
                    errors.Add($"Invalid field name: {field}");
                }
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Syntax validation error: {ex.Message}");
        }
        
        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors,
            Warnings = GenerateWarnings(wiqlQuery)
        };
    }
    
    private List<string> GenerateWarnings(string query)
    {
        var warnings = new List<string>();
        
        // Check for potential performance issues
        if (!query.Contains("WHERE", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("Query has no WHERE clause - may return large result set");
        }
        
        if (query.Contains("*"))
        {
            warnings.Add("SELECT * may impact performance - consider selecting specific fields");
        }
        
        return warnings;
    }
}
```

---

## 🔧 Troubleshooting Guide

### **Common Issues and Solutions**

#### **1. "Field does not exist" Error**
```
Error: TF401232: Field 'Custom.Priority' does not exist for work item type 'Bug'

Solution:
- Verify field names using Azure DevOps REST API
- Use process-specific field references
- Check if field is available in your work item type
```

```csharp
// Validate field availability
public async Task<bool> IsFieldAvailable(string fieldName, string workItemType)
{
    try
    {
        var witClient = _connection.GetClient<WorkItemTrackingHttpClient>();
        var workItemTypeDefinition = await witClient.GetWorkItemTypeAsync(_projectName, workItemType);
        
        return workItemTypeDefinition.Fields.Any(f => f.ReferenceName == fieldName);
    }
    catch
    {
        return false;
    }
}
```

#### **2. Authentication Errors**
```
Error: TF401356: Authentication token is invalid or expired

Solutions:
1. Regenerate Personal Access Token
2. Check token permissions and scopes
3. Verify organization URL format
```

#### **3. Query Timeout Errors**
```
Error: Query execution timed out

Solutions:
1. Add more specific WHERE conditions
2. Reduce the date range
3. Limit result set size
4. Use indexed fields in WHERE clauses
```

```csharp
// Timeout-resistant query execution
public async Task<List<WorkItemSummary>> ExecuteWithTimeout(
    string wiqlQuery, 
    TimeSpan timeout = default)
{
    if (timeout == default) timeout = TimeSpan.FromMinutes(2);
    
    using var cts = new CancellationTokenSource(timeout);
    
    try
    {
        var queryTask = ExecuteQuery(wiqlQuery);
        return await queryTask.WaitAsync(cts.Token);
    }
    catch (OperationCanceledException)
    {
        throw new TimeoutException($"Query execution timed out after {timeout.TotalSeconds} seconds");
    }
}
```

#### **4. Rate Limiting**
```
Error: TF429: Too many requests

Solution: Implement exponential backoff retry logic
```

```csharp
public class RateLimitHandler
{
    public async Task<T> ExecuteWithRetry<T>(Func<Task<T>> operation, int maxRetries = 3)
    {
        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (VssServiceException ex) when (ex.HttpStatusCode == HttpStatusCode.TooManyRequests)
            {
                if (attempt == maxRetries) throw;
                
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt) * 5); // Exponential backoff
                await Task.Delay(delay);
            }
        }
        
        throw new InvalidOperationException("Should not reach here");
    }
}
```

### **Debugging Tips**

#### **1. Log Generated Queries**
```csharp
public async Task<List<WorkItemSummary>> GetWorkItemsWithLogging(ChatBotQuery query)
{
    var wiqlQuery = _queryBuilder.BuildFrom(query);
    
    _logger.LogInformation("Executing WIQL Query: {Query}", wiqlQuery);
    
    try
    {
        var results = await ExecuteQuery(wiqlQuery);
        _logger.LogInformation("Query returned {Count} results", results.Count);
        return results;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Query execution failed for: {Query}", wiqlQuery);
        throw;
    }
}
```

#### **2. Test Queries Directly**
Use Azure DevOps REST API testing tools:
- **Postman Collection**: Azure DevOps REST API collection
- **REST Client**: VS Code extension for testing API calls
- **Azure DevOps CLI**: Command line interface for testing

---

## 📋 Summary and Next Steps

### **What You've Mastered**

By completing this section, you now have comprehensive knowledge of:

- ✅ **WIQL Fundamentals**: SQL-like syntax for Azure DevOps queries
- ✅ **Field Reference System**: System, process-specific, and custom fields
- ✅ **Query Builder Patterns**: Dynamic query construction from user input
- ✅ **Natural Language Translation**: Converting ChatBot requests to WIQL
- ✅ **Advanced Query Patterns**: Hierarchical, date, and text search queries
- ✅ **Performance Optimization**: Caching, indexing, and efficient field selection
- ✅ **Error Handling**: Validation, recovery strategies, and fallback mechanisms
- ✅ **Best Practices**: Security, maintainability, and performance guidelines
- ✅ **Common Patterns**: Real-world query examples for typical ChatBot scenarios
- ✅ **Testing & Validation**: Unit tests, integration tests, and debugging tools
- ✅ **Troubleshooting**: Common issues and their solutions

### **Real-World Application**

You can now build ChatBot functions that handle queries like:
- *"Show me Steve's P1 bugs from this week"*
- *"What's our team's sprint progress?"*
- *"Find all critical bugs that are unassigned"*
- *"How many story points are left in our current sprint?"*

### **Key Takeaways**

#### **🎯 For Performance**
- Select only needed fields
- Use indexed system fields when possible
- Implement result caching for repeated queries
- Limit result sets appropriately

#### **🛡️ For Security**
- Always validate and sanitize user input
- Use parameterized queries to prevent injection
- Apply principle of least privilege for API access
- Log queries for security monitoring

#### **🔧 For Maintainability**
- Create reusable query templates
- Implement comprehensive error handling
- Use configuration for common settings
- Write tests for query logic

### **Practice Exercises**

Before moving to the next section, try building:

1. **Personal Dashboard Query**: Get all work items assigned to current user
2. **Team Workload Query**: Summarize team's current sprint items
3. **Bug Triage Query**: Find unassigned high-priority bugs
4. **Historical Trend Query**: Compare current month vs previous month metrics

### **Integration Checklist**

- [ ] **Query Builder**: Implement dynamic WIQL generation
- [ ] **Natural Language Parser**: Convert user requests to structured queries  
- [ ] **Error Handling**: Add validation and fallback mechanisms
- [ ] **Performance**: Implement caching and result limiting
- [ ] **Testing**: Create unit and integration tests
- [ ] **Logging**: Add comprehensive query logging
- [ ] **Documentation**: Document your query patterns and APIs

---

## 🔗 Related Topics

- **[Azure DevOps API Overview](./api-overview.md)** - REST API architecture and endpoints
- **[Authentication Setup](./authentication.md)** - Secure API access configuration  
- **[Practical Examples](./practical-examples.md)** - Complete plugin implementations
- **[Performance Optimization](../05-advanced-systems/performance-optimization.md)** - Advanced optimization techniques
- **[Error Handling](../05-advanced-systems/error-handling.md)** - Comprehensive error management patterns

---

**🎉 Congratulations! You've mastered Work Item Query Language (WIQL) and are ready to build sophisticated DevOps integrations for your ChatBot.**

**Next Step**: [Practical Examples](./practical-examples.md) →
