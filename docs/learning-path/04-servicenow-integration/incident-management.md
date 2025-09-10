# 🎫 ServiceNow Incident Management

Master ServiceNow incident workflows and build intelligent ChatBot integrations that can handle the complete incident lifecycle through natural language conversations. From reporting to resolution.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Understand ServiceNow incident data structures and workflows
- ✅ Build intelligent incident query and reporting capabilities
- ✅ Implement incident creation and updates through ChatBot
- ✅ Handle SLA monitoring and escalation scenarios
- ✅ Create conversational interfaces for incident management
- ✅ Design workflows that integrate with existing ITSM processes

## ⏱️ Time Investment
**Estimated Time**: 75-90 minutes

---

## 🔍 ServiceNow Incident Data Structure

### **Core Incident Fields**
Understanding the ServiceNow incident table structure is crucial for effective ChatBot integration:

```csharp
public class ServiceNowIncident
{
    // Primary Identification
    [JsonPropertyName("sys_id")]
    public string SysId { get; set; } = "";
    
    [JsonPropertyName("number")]
    public string Number { get; set; } = "";
    
    // Description Fields
    [JsonPropertyName("short_description")]
    public string ShortDescription { get; set; } = "";
    
    [JsonPropertyName("description")]
    public string Description { get; set; } = "";
    
    // Classification
    [JsonPropertyName("category")]
    public string Category { get; set; } = "";
    
    [JsonPropertyName("subcategory")]
    public string Subcategory { get; set; } = "";
    
    [JsonPropertyName("u_symptom")]
    public string Symptom { get; set; } = "";
    
    // Priority and Impact
    [JsonPropertyName("priority")]
    public ServiceNowChoiceField Priority { get; set; } = new();
    
    [JsonPropertyName("impact")]
    public ServiceNowChoiceField Impact { get; set; } = new();
    
    [JsonPropertyName("urgency")]
    public ServiceNowChoiceField Urgency { get; set; } = new();
    
    // State Management
    [JsonPropertyName("state")]
    public ServiceNowChoiceField State { get; set; } = new();
    
    [JsonPropertyName("incident_state")]
    public ServiceNowChoiceField IncidentState { get; set; } = new();
    
    // Assignment
    [JsonPropertyName("assigned_to")]
    public ServiceNowReferenceField AssignedTo { get; set; } = new();
    
    [JsonPropertyName("assignment_group")]
    public ServiceNowReferenceField AssignmentGroup { get; set; } = new();
    
    [JsonPropertyName("caller_id")]
    public ServiceNowReferenceField CallerId { get; set; } = new();
    
    // Timing
    [JsonPropertyName("sys_created_on")]
    public ServiceNowDateTimeField CreatedOn { get; set; } = new();
    
    [JsonPropertyName("sys_updated_on")]
    public ServiceNowDateTimeField UpdatedOn { get; set; } = new();
    
    [JsonPropertyName("opened_at")]
    public ServiceNowDateTimeField OpenedAt { get; set; } = new();
    
    [JsonPropertyName("resolved_at")]
    public ServiceNowDateTimeField ResolvedAt { get; set; } = new();
    
    [JsonPropertyName("closed_at")]
    public ServiceNowDateTimeField ClosedAt { get; set; } = new();
    
    // SLA Fields
    [JsonPropertyName("due_date")]
    public ServiceNowDateTimeField DueDate { get; set; } = new();
    
    [JsonPropertyName("sla_due")]
    public ServiceNowDateTimeField SlaDue { get; set; } = new();
    
    [JsonPropertyName("business_stc")]
    public string BusinessStc { get; set; } = "";
    
    // Resolution
    [JsonPropertyName("close_code")]
    public ServiceNowChoiceField CloseCode { get; set; } = new();
    
    [JsonPropertyName("resolution_notes")]
    public string ResolutionNotes { get; set; } = "";
    
    // Related Records
    [JsonPropertyName("cmdb_ci")]
    public ServiceNowReferenceField ConfigurationItem { get; set; } = new();
    
    [JsonPropertyName("problem_id")]
    public ServiceNowReferenceField ProblemId { get; set; } = new();
    
    [JsonPropertyName("rfc")]
    public ServiceNowReferenceField RelatedRfc { get; set; } = new();
}
```

### **Incident State Values**
```csharp
public static class IncidentStates
{
    public const string New = "1";
    public const string InProgress = "2";
    public const string OnHold = "3";
    public const string Resolved = "6";
    public const string Closed = "7";
    public const string Canceled = "8";
    
    public static readonly Dictionary<string, string> StateDisplayNames = new()
    {
        { New, "New" },
        { InProgress, "In Progress" },
        { OnHold, "On Hold" },
        { Resolved, "Resolved" },
        { Closed, "Closed" },
        { Canceled, "Canceled" }
    };
    
    public static string[] ActiveStates => new[] { New, InProgress, OnHold };
    public static string[] ClosedStates => new[] { Resolved, Closed, Canceled };
}

public static class IncidentPriorities
{
    public const string Critical = "1";
    public const string High = "2";
    public const string Moderate = "3";
    public const string Low = "4";
    public const string Planning = "5";
    
    public static readonly Dictionary<string, string> PriorityDisplayNames = new()
    {
        { Critical, "Critical" },
        { High, "High" },
        { Moderate, "Moderate" },
        { Low, "Low" },
        { Planning, "Planning" }
    };
}
```

---

## 🤖 Incident Management ChatBot Plugin

### **Core Incident Plugin Implementation**
```csharp
[Description("ServiceNow incident management plugin for querying, creating, and updating incidents")]
public class ServiceNowIncidentPlugin : ServiceNowPluginBase
{
    public ServiceNowIncidentPlugin(IServiceNowClient client, ILogger<ServiceNowIncidentPlugin> logger)
        : base(client, logger) { }

    [KernelFunction("get_incidents_by_assignee")]
    [Description("Get incidents assigned to a specific person")]
    public async Task<string> GetIncidentsByAssignee(
        [Description("Name or email of the assigned person")] string assigneeName,
        [Description("Include only open incidents (true) or all incidents (false)")] bool openOnly = true,
        [Description("Maximum priority level to include (1=Critical, 2=High, 3=Moderate, 4=Low)")] int? maxPriority = null)
    {
        var query = new ServiceNowQueryBuilder()
            .WhereAssignedTo(assigneeName)
            .SelectFields("sys_id", "number", "short_description", "priority", "state", 
                         "assigned_to", "caller_id", "sys_created_on", "due_date")
            .DisplayValues(ServiceNowDisplayValue.All)
            .OrderBy("priority")
            .OrderBy("sys_created_on", descending: true)
            .Limit(50);

        if (openOnly)
        {
            query.WhereState(IncidentStates.ActiveStates);
        }

        if (maxPriority.HasValue)
        {
            query.WherePriorityAtMost(maxPriority.Value);
        }

        return await ExecuteServiceNowQueryAsync<ServiceNowIncident>(
            "incident", 
            query.Build(), 
            incidents => FormatIncidentList(incidents, $"incidents assigned to {assigneeName}"),
            "GetIncidentsByAssignee");
    }

    [KernelFunction("get_incident_by_number")]
    [Description("Get detailed information about a specific incident by its number")]
    public async Task<string> GetIncidentByNumber(
        [Description("Incident number (e.g., INC0010001)")] string incidentNumber)
    {
        var query = new ServiceNowQueryBuilder()
            .WhereEquals("number", incidentNumber)
            .SelectFields("sys_id", "number", "short_description", "description", 
                         "priority", "state", "assigned_to", "assignment_group", 
                         "caller_id", "category", "subcategory", "sys_created_on", 
                         "sys_updated_on", "due_date", "resolution_notes", "close_code")
            .DisplayValues(ServiceNowDisplayValue.All)
            .Limit(1);

        return await ExecuteServiceNowQueryAsync<ServiceNowIncident>(
            "incident", 
            query.Build(), 
            incidents => incidents.Any() ? FormatIncidentDetails(incidents.First()) : $"Incident {incidentNumber} not found.",
            "GetIncidentByNumber");
    }

    [KernelFunction("get_critical_incidents")]
    [Description("Get all critical (P1) incidents that are currently open")]
    public async Task<string> GetCriticalIncidents(
        [Description("Number of days to look back for incidents")] int daysBack = 7)
    {
        var query = new ServiceNowQueryBuilder()
            .WherePriority(1) // Critical priority
            .WhereState(IncidentStates.ActiveStates)
            .WhereCreatedInLastDays(daysBack)
            .SelectFields("sys_id", "number", "short_description", "assigned_to", 
                         "assignment_group", "sys_created_on", "due_date")
            .DisplayValues(ServiceNowDisplayValue.All)
            .OrderBy("sys_created_on", descending: true)
            .Limit(25);

        return await ExecuteServiceNowQueryAsync<ServiceNowIncident>(
            "incident", 
            query.Build(), 
            incidents => FormatCriticalIncidentsList(incidents),
            "GetCriticalIncidents");
    }

    [KernelFunction("get_incidents_approaching_sla")]
    [Description("Get incidents that are approaching or have breached their SLA")]
    public async Task<string> GetIncidentsApproachingSla(
        [Description("Hours before SLA breach to consider as 'approaching' (default 4)")] int hoursBeforeBreach = 4)
    {
        var query = new ServiceNowQueryBuilder()
            .WhereState(IncidentStates.ActiveStates)
            .WhereNotEmpty("due_date")
            .SelectFields("sys_id", "number", "short_description", "priority", 
                         "assigned_to", "assignment_group", "due_date", "sys_created_on")
            .DisplayValues(ServiceNowDisplayValue.All)
            .OrderBy("due_date")
            .Limit(50);

        return await ExecuteServiceNowQueryAsync<ServiceNowIncident>(
            "incident", 
            query.Build(), 
            incidents => FormatSlaRiskIncidents(incidents, hoursBeforeBreach),
            "GetIncidentsApproachingSla");
    }

    [KernelFunction("create_incident")]
    [Description("Create a new incident in ServiceNow")]
    public async Task<string> CreateIncident(
        [Description("Brief description of the incident")] string shortDescription,
        [Description("Detailed description of the incident")] string description,
        [Description("Priority level (1=Critical, 2=High, 3=Moderate, 4=Low)")] int priority = 3,
        [Description("Category of the incident (e.g., Hardware, Software, Network)")] string category = "Software",
        [Description("Email or name of the person reporting the incident")] string callerInfo = "")
    {
        try
        {
            var incidentData = new Dictionary<string, object>
            {
                ["short_description"] = shortDescription,
                ["description"] = description,
                ["priority"] = priority.ToString(),
                ["category"] = category,
                ["state"] = IncidentStates.New
            };

            // Try to resolve caller if provided
            if (!string.IsNullOrEmpty(callerInfo))
            {
                var callerId = await ResolveUserId(callerInfo);
                if (!string.IsNullOrEmpty(callerId))
                {
                    incidentData["caller_id"] = callerId;
                }
            }

            var response = await _client.CreateRecordAsync<ServiceNowIncident>("incident", incidentData);

            if (response != null)
            {
                _logger.LogInformation("Created incident {Number} with sys_id {SysId}", 
                    response.Number, response.SysId);
                    
                return $"✅ Successfully created incident {response.Number}\n" +
                       $"📝 Description: {shortDescription}\n" +
                       $"⚡ Priority: {IncidentPriorities.PriorityDisplayNames[priority.ToString()]}\n" +
                       $"🏷️ Category: {category}\n" +
                       $"🆔 Incident ID: {response.Number}";
            }

            return "❌ Failed to create incident. Please try again or contact support.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create incident: {Description}", shortDescription);
            return $"❌ Error creating incident: {ex.Message}";
        }
    }

    [KernelFunction("update_incident")]
    [Description("Update an existing incident")]
    public async Task<string> UpdateIncident(
        [Description("Incident number to update")] string incidentNumber,
        [Description("New state (New, In Progress, On Hold, Resolved, Closed)")] string newState = null,
        [Description("Person to assign the incident to")] string assignTo = null,
        [Description("Additional notes to add")] string notes = null)
    {
        try
        {
            // First, get the incident to update
            var existingIncident = await GetIncidentBySysId(incidentNumber);
            if (existingIncident == null)
            {
                return $"❌ Incident {incidentNumber} not found.";
            }

            var updateData = new Dictionary<string, object>();
            var changes = new List<string>();

            // Update state
            if (!string.IsNullOrEmpty(newState))
            {
                var stateValue = ConvertStateNameToValue(newState);
                if (!string.IsNullOrEmpty(stateValue))
                {
                    updateData["state"] = stateValue;
                    changes.Add($"State → {newState}");
                }
            }

            // Update assignment
            if (!string.IsNullOrEmpty(assignTo))
            {
                var assigneeId = await ResolveUserId(assignTo);
                if (!string.IsNullOrEmpty(assigneeId))
                {
                    updateData["assigned_to"] = assigneeId;
                    changes.Add($"Assigned to → {assignTo}");
                }
            }

            // Add notes
            if (!string.IsNullOrEmpty(notes))
            {
                var currentNotes = existingIncident.Description ?? "";
                var timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
                var updatedNotes = $"{currentNotes}\n\n--- Update {timestamp} ---\n{notes}";
                updateData["description"] = updatedNotes;
                changes.Add("Added notes");
            }

            if (!updateData.Any())
            {
                return "ℹ️ No changes specified for the incident.";
            }

            var response = await _client.UpdateRecordAsync<ServiceNowIncident>(
                "incident", existingIncident.SysId, updateData);

            if (response != null)
            {
                _logger.LogInformation("Updated incident {Number}: {Changes}", 
                    incidentNumber, string.Join(", ", changes));
                    
                return $"✅ Successfully updated incident {incidentNumber}\n" +
                       $"📝 Changes made: {string.Join(", ", changes)}";
            }

            return $"❌ Failed to update incident {incidentNumber}. Please try again.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update incident {Number}", incidentNumber);
            return $"❌ Error updating incident: {ex.Message}";
        }
    }

    [KernelFunction("get_incident_statistics")]
    [Description("Get statistics about incidents for a specific time period")]
    public async Task<string> GetIncidentStatistics(
        [Description("Number of days to analyze")] int daysBack = 30,
        [Description("Specific assignment group to analyze")] string assignmentGroup = null)
    {
        try
        {
            var query = new ServiceNowQueryBuilder()
                .WhereCreatedInLastDays(daysBack)
                .SelectFields("sys_id", "priority", "state", "assigned_to", "assignment_group", 
                             "sys_created_on", "resolved_at", "closed_at")
                .DisplayValues(ServiceNowDisplayValue.All)
                .Limit(1000);

            if (!string.IsNullOrEmpty(assignmentGroup))
            {
                query.WhereContains("assignment_group", assignmentGroup);
            }

            var incidents = await _client.GetRecordsAsync<ServiceNowIncident>("incident", query.Build());

            if (incidents?.Result?.Any() != true)
            {
                return $"No incidents found in the last {daysBack} days.";
            }

            return FormatIncidentStatistics(incidents.Result, daysBack, assignmentGroup);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get incident statistics");
            return "❌ Error retrieving incident statistics. Please try again.";
        }
    }

    // Helper methods for formatting and data processing
    private string FormatIncidentList(List<ServiceNowIncident> incidents, string context)
    {
        if (!incidents.Any())
        {
            return $"No {context} found.";
        }

        var result = new StringBuilder();
        result.AppendLine($"📊 Found {incidents.Count} {context}:\n");

        foreach (var incident in incidents.Take(10)) // Limit display to 10 items
        {
            var priority = incident.Priority?.DisplayValue ?? "Unknown";
            var state = incident.State?.DisplayValue ?? "Unknown";
            var assignee = incident.AssignedTo?.DisplayValue ?? "Unassigned";
            var createdDate = incident.CreatedOn?.ToDateTime()?.ToString("MMM dd, yyyy") ?? "Unknown";

            result.AppendLine($"🎫 **{incident.Number}** - {priority} Priority");
            result.AppendLine($"   📝 {incident.ShortDescription}");
            result.AppendLine($"   👤 Assigned to: {assignee}");
            result.AppendLine($"   📅 Created: {createdDate} | Status: {state}");
            
            if (incident.DueDate?.ToDateTime() != null)
            {
                var dueDate = incident.DueDate.ToDateTime().Value;
                var timeUntilDue = dueDate - DateTime.UtcNow;
                
                if (timeUntilDue.TotalHours < 0)
                {
                    result.AppendLine($"   ⚠️ **OVERDUE** by {Math.Abs(timeUntilDue.TotalHours):F1} hours");
                }
                else if (timeUntilDue.TotalHours < 24)
                {
                    result.AppendLine($"   ⏰ Due in {timeUntilDue.TotalHours:F1} hours");
                }
            }
            
            result.AppendLine();
        }

        if (incidents.Count > 10)
        {
            result.AppendLine($"... and {incidents.Count - 10} more incidents.");
        }

        return result.ToString();
    }

    private string FormatIncidentDetails(ServiceNowIncident incident)
    {
        var result = new StringBuilder();
        
        result.AppendLine($"🎫 **Incident {incident.Number}** - {incident.Priority?.DisplayValue ?? "Unknown"} Priority");
        result.AppendLine($"📝 **Description:** {incident.ShortDescription}");
        
        if (!string.IsNullOrEmpty(incident.Description) && incident.Description != incident.ShortDescription)
        {
            result.AppendLine($"\n💬 **Details:** {incident.Description}");
        }
        
        result.AppendLine($"\n📊 **Status Information:**");
        result.AppendLine($"   🔹 State: {incident.State?.DisplayValue ?? "Unknown"}");
        result.AppendLine($"   🔹 Priority: {incident.Priority?.DisplayValue ?? "Unknown"}");
        result.AppendLine($"   🔹 Category: {incident.Category ?? "Not specified"}");
        
        if (!string.IsNullOrEmpty(incident.Subcategory))
        {
            result.AppendLine($"   🔹 Subcategory: {incident.Subcategory}");
        }

        result.AppendLine($"\n👥 **Assignment Information:**");
        result.AppendLine($"   🔹 Assigned to: {incident.AssignedTo?.DisplayValue ?? "Unassigned"}");
        result.AppendLine($"   🔹 Assignment Group: {incident.AssignmentGroup?.DisplayValue ?? "Not assigned"}");
        result.AppendLine($"   🔹 Caller: {incident.CallerId?.DisplayValue ?? "Unknown"}");

        result.AppendLine($"\n📅 **Timeline:**");
        result.AppendLine($"   🔹 Created: {incident.CreatedOn?.DisplayValue ?? "Unknown"}");
        result.AppendLine($"   🔹 Last Updated: {incident.UpdatedOn?.DisplayValue ?? "Unknown"}");
        
        if (incident.DueDate?.ToDateTime() != null)
        {
            var dueDate = incident.DueDate.ToDateTime().Value;
            var timeUntilDue = dueDate - DateTime.UtcNow;
            
            result.AppendLine($"   🔹 Due Date: {incident.DueDate.DisplayValue}");
            
            if (timeUntilDue.TotalHours < 0)
            {
                result.AppendLine($"   ⚠️ **OVERDUE** by {Math.Abs(timeUntilDue.TotalHours):F1} hours");
            }
            else if (timeUntilDue.TotalHours < 24)
            {
                result.AppendLine($"   ⏰ Due in {timeUntilDue.TotalHours:F1} hours");
            }
        }

        if (incident.State?.Value == IncidentStates.Resolved || incident.State?.Value == IncidentStates.Closed)
        {
            result.AppendLine($"\n✅ **Resolution Information:**");
            if (incident.ResolvedAt?.ToDateTime() != null)
            {
                result.AppendLine($"   🔹 Resolved: {incident.ResolvedAt.DisplayValue}");
            }
            if (!string.IsNullOrEmpty(incident.ResolutionNotes))
            {
                result.AppendLine($"   🔹 Resolution Notes: {incident.ResolutionNotes}");
            }
            if (!string.IsNullOrEmpty(incident.CloseCode?.DisplayValue))
            {
                result.AppendLine($"   🔹 Close Code: {incident.CloseCode.DisplayValue}");
            }
        }

        return result.ToString();
    }

    private string FormatCriticalIncidentsList(List<ServiceNowIncident> incidents)
    {
        if (!incidents.Any())
        {
            return "✅ No critical incidents found. Great job!";
        }

        var result = new StringBuilder();
        result.AppendLine($"🚨 **CRITICAL INCIDENTS** ({incidents.Count} found):\n");

        foreach (var incident in incidents)
        {
            var assignee = incident.AssignedTo?.DisplayValue ?? "⚠️ UNASSIGNED";
            var group = incident.AssignmentGroup?.DisplayValue ?? "No group";
            var createdHours = (DateTime.UtcNow - (incident.CreatedOn?.ToDateTime() ?? DateTime.UtcNow)).TotalHours;

            result.AppendLine($"🎫 **{incident.Number}**");
            result.AppendLine($"   📝 {incident.ShortDescription}");
            result.AppendLine($"   👤 {assignee} ({group})");
            result.AppendLine($"   ⏰ Created {createdHours:F1} hours ago");
            
            if (incident.DueDate?.ToDateTime() != null)
            {
                var timeUntilDue = incident.DueDate.ToDateTime().Value - DateTime.UtcNow;
                if (timeUntilDue.TotalHours < 0)
                {
                    result.AppendLine($"   🔥 **OVERDUE** by {Math.Abs(timeUntilDue.TotalHours):F1} hours");
                }
                else
                {
                    result.AppendLine($"   ⏰ Due in {timeUntilDue.TotalHours:F1} hours");
                }
            }
            
            result.AppendLine();
        }

        return result.ToString();
    }

    private string FormatSlaRiskIncidents(List<ServiceNowIncident> incidents, int hoursBeforeBreach)
    {
        var now = DateTime.UtcNow;
        var riskThreshold = now.AddHours(hoursBeforeBreach);
        
        var atRiskIncidents = incidents
            .Where(i => i.DueDate?.ToDateTime() != null && 
                       i.DueDate.ToDateTime().Value <= riskThreshold)
            .OrderBy(i => i.DueDate?.ToDateTime())
            .ToList();

        if (!atRiskIncidents.Any())
        {
            return $"✅ No incidents are approaching SLA breach within the next {hoursBeforeBreach} hours.";
        }

        var result = new StringBuilder();
        result.AppendLine($"⚠️ **SLA RISK INCIDENTS** ({atRiskIncidents.Count} within {hoursBeforeBreach} hours):\n");

        foreach (var incident in atRiskIncidents)
        {
            var dueDate = incident.DueDate.ToDateTime().Value;
            var timeUntilDue = dueDate - now;
            var priority = incident.Priority?.DisplayValue ?? "Unknown";
            var assignee = incident.AssignedTo?.DisplayValue ?? "Unassigned";

            string urgencyIndicator;
            if (timeUntilDue.TotalHours < 0)
                urgencyIndicator = "🔥 **BREACHED**";
            else if (timeUntilDue.TotalHours < 2)
                urgencyIndicator = "🚨 **URGENT**";
            else if (timeUntilDue.TotalHours < 4)
                urgencyIndicator = "⚠️ **WARNING**";
            else
                urgencyIndicator = "⏰ **WATCH**";

            result.AppendLine($"🎫 **{incident.Number}** - {priority} Priority");
            result.AppendLine($"   📝 {incident.ShortDescription}");
            result.AppendLine($"   👤 {assignee}");
            
            if (timeUntilDue.TotalHours < 0)
            {
                result.AppendLine($"   {urgencyIndicator} - Overdue by {Math.Abs(timeUntilDue.TotalHours):F1} hours");
            }
            else
            {
                result.AppendLine($"   {urgencyIndicator} - Due in {timeUntilDue.TotalHours:F1} hours");
            }
            
            result.AppendLine();
        }

        return result.ToString();
    }

    private string FormatIncidentStatistics(List<ServiceNowIncident> incidents, int daysBack, string assignmentGroup)
    {
        var result = new StringBuilder();
        var groupFilter = !string.IsNullOrEmpty(assignmentGroup) ? $" for {assignmentGroup}" : "";
        
        result.AppendLine($"📊 **Incident Statistics - Last {daysBack} Days{groupFilter}**\n");

        // Overall counts
        var totalIncidents = incidents.Count;
        var openIncidents = incidents.Count(i => IncidentStates.ActiveStates.Contains(i.State?.Value ?? ""));
        var closedIncidents = incidents.Count(i => IncidentStates.ClosedStates.Contains(i.State?.Value ?? ""));

        result.AppendLine($"📈 **Overall Statistics:**");
        result.AppendLine($"   🎫 Total Incidents: {totalIncidents}");
        result.AppendLine($"   🟢 Open: {openIncidents} ({(openIncidents * 100.0 / totalIncidents):F1}%)");
        result.AppendLine($"   🔴 Closed: {closedIncidents} ({(closedIncidents * 100.0 / totalIncidents):F1}%)");

        // Priority breakdown
        result.AppendLine($"\n⚡ **Priority Breakdown:**");
        foreach (var priority in new[] { "1", "2", "3", "4", "5" })
        {
            var count = incidents.Count(i => i.Priority?.Value == priority);
            var displayName = IncidentPriorities.PriorityDisplayNames.GetValueOrDefault(priority, $"P{priority}");
            if (count > 0)
            {
                result.AppendLine($"   {displayName}: {count} ({(count * 100.0 / totalIncidents):F1}%)");
            }
        }

        // Resolution metrics
        var resolvedIncidents = incidents
            .Where(i => i.ResolvedAt?.ToDateTime() != null && i.CreatedOn?.ToDateTime() != null)
            .ToList();

        if (resolvedIncidents.Any())
        {
            var resolutionTimes = resolvedIncidents
                .Select(i => (i.ResolvedAt.ToDateTime().Value - i.CreatedOn.ToDateTime().Value).TotalHours)
                .ToList();

            result.AppendLine($"\n⏱️ **Resolution Metrics:**");
            result.AppendLine($"   🎯 Resolved Incidents: {resolvedIncidents.Count}");
            result.AppendLine($"   ⚡ Average Resolution Time: {resolutionTimes.Average():F1} hours");
            result.AppendLine($"   🏃 Fastest Resolution: {resolutionTimes.Min():F1} hours");
            result.AppendLine($"   🐌 Slowest Resolution: {resolutionTimes.Max():F1} hours");
        }

        // Top assignees
        var assigneeCounts = incidents
            .Where(i => !string.IsNullOrEmpty(i.AssignedTo?.DisplayValue))
            .GroupBy(i => i.AssignedTo.DisplayValue)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .ToList();

        if (assigneeCounts.Any())
        {
            result.AppendLine($"\n👥 **Top Assignees:**");
            foreach (var assigneeGroup in assigneeCounts)
            {
                result.AppendLine($"   {assigneeGroup.Key}: {assigneeGroup.Count()} incidents");
            }
        }

        return result.ToString();
    }

    // Helper methods
    private async Task<ServiceNowIncident> GetIncidentBySysId(string incidentNumber)
    {
        var query = new ServiceNowQueryBuilder()
            .WhereEquals("number", incidentNumber)
            .DisplayValues(ServiceNowDisplayValue.All)
            .Limit(1);

        var response = await _client.GetRecordsAsync<ServiceNowIncident>("incident", query.Build());
        return response?.Result?.FirstOrDefault();
    }

    private async Task<string> ResolveUserId(string userInfo)
    {
        var query = new ServiceNowQueryBuilder();
        
        if (userInfo.Contains("@"))
        {
            query.WhereEquals("email", userInfo);
        }
        else
        {
            query.WhereContains("name", userInfo);
        }

        query.SelectFields("sys_id", "name", "email").Limit(1);

        var response = await _client.GetRecordsAsync<Dictionary<string, object>>("sys_user", query.Build());
        var user = response?.Result?.FirstOrDefault();
        
        return user?.GetValueOrDefault("sys_id")?.ToString();
    }

    private string ConvertStateNameToValue(string stateName)
    {
        return stateName.ToLowerInvariant() switch
        {
            "new" => IncidentStates.New,
            "in progress" or "inprogress" or "active" => IncidentStates.InProgress,
            "on hold" or "onhold" or "hold" => IncidentStates.OnHold,
            "resolved" => IncidentStates.Resolved,
            "closed" => IncidentStates.Closed,
            "canceled" or "cancelled" => IncidentStates.Canceled,
            _ => null
        };
    }
}
```

---

## 🎯 Next Steps

### **What You've Learned**
- ✅ ServiceNow incident data structure and field relationships
- ✅ Complete incident management plugin implementation
- ✅ Advanced incident querying and filtering techniques
- ✅ Incident creation and update workflows
- ✅ SLA monitoring and risk assessment capabilities
- ✅ Statistical analysis and reporting features
- ✅ Conversational formatting for complex incident data

### **Ready for Advanced Features**
You now have the foundation to:
1. **Handle Complex Workflows**: Implement escalation and approval processes
2. **Integrate with Other Tables**: Connect incidents to problems, changes, and CIs
3. **Build Custom Analytics**: Create sophisticated reporting and trending
4. **Automate Processes**: Trigger workflows based on incident states
5. **Enhance User Experience**: Build more intuitive conversational interfaces

**Next Step**: [Data Transformation](./data-transformation.md) →
