using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace MultiAgentChatBot;

/// <summary>
/// Multi-Agent Coordinator that manages different specialized agents
/// </summary>
public class AgentCoordinator
{
    private readonly Kernel _devOpsKernel;
    private readonly Kernel _serviceNowKernel; 
    private readonly Kernel _coordinatorKernel;

    public AgentCoordinator(Kernel devOpsKernel, Kernel serviceNowKernel, Kernel coordinatorKernel)
    {
        _devOpsKernel = devOpsKernel;
        _serviceNowKernel = serviceNowKernel;
        _coordinatorKernel = coordinatorKernel;
    }

    [KernelFunction]
    [Description("Route DevOps-related queries to the DevOps specialist agent")]
    public async Task<string> QueryDevOpsAgent(
        [Description("DevOps query about work items, bugs, or projects")] string query)
    {
        try
        {
            Console.WriteLine("🔧 [DevOps Agent] Processing DevOps query...");
            
            var prompt = $"""
                You are a DevOps specialist agent with access to Azure DevOps systems.
                Answer this query using the available DevOps functions: {query}
                
                Be concise and provide specific data when possible.
                """;

            var response = await _devOpsKernel.InvokePromptAsync(prompt);
            return $"[DevOps Agent]: {response.GetValue<string>()}";
        }
        catch (Exception ex)
        {
            return $"[DevOps Agent Error]: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Route ServiceNow-related queries to the ServiceNow specialist agent")]
    public async Task<string> QueryServiceNowAgent(
        [Description("ServiceNow query about incidents, tickets, or ITSM processes")] string query)
    {
        try
        {
            Console.WriteLine("🎫 [ServiceNow Agent] Processing ITSM query...");
            
            var prompt = $"""
                You are a ServiceNow/ITSM specialist agent with access to ServiceNow systems.
                Answer this query using the available ServiceNow functions: {query}
                
                Be concise and provide specific data when possible.
                """;

            var response = await _serviceNowKernel.InvokePromptAsync(prompt);
            return $"[ServiceNow Agent]: {response.GetValue<string>()}";
        }
        catch (Exception ex)
        {
            return $"[ServiceNow Agent Error]: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Analyze system health by querying both DevOps and ServiceNow data")]
    public async Task<string> AnalyzeSystemHealth()
    {
        try
        {
            Console.WriteLine("📊 [Health Analyzer] Gathering system health data...");
            
            // Query both systems in parallel
            var devOpsTask = QueryDevOpsAgent("Get count of recent work items and bugs");
            var serviceNowTask = QueryServiceNowAgent("Get count of critical and high priority incidents");
            
            await Task.WhenAll(devOpsTask, serviceNowTask);
            
            var devOpsData = await devOpsTask;
            var serviceNowData = await serviceNowTask;
            
            var summary = $"""
                🏥 System Health Analysis:
                
                Development Status:
                {devOpsData}
                
                Operations Status:
                {serviceNowData}
                
                Overall Assessment: Multi-agent analysis complete. Review both development and operational metrics for comprehensive system health.
                """;

            return summary;
        }
        catch (Exception ex)
        {
            return $"[Health Analyzer Error]: {ex.Message}";
        }
    }

    [KernelFunction] 
    [Description("Find potential correlations between DevOps work items and ServiceNow incidents")]
    public async Task<string> CorrelateDevOpsAndServiceNow(
        [Description("Person name to analyze across both systems")] string personName)
    {
        try
        {
            Console.WriteLine("🔍 [Correlation Agent] Analyzing cross-system patterns...");
            
            var devOpsTask = QueryDevOpsAgent($"Get work items and bugs assigned to {personName}");
            var serviceNowTask = QueryServiceNowAgent($"Get incidents assigned to {personName}");
            
            await Task.WhenAll(devOpsTask, serviceNowTask);
            
            var devOpsData = await devOpsTask;
            var serviceNowData = await serviceNowTask;
            
            var analysis = $"""
                🔍 Cross-System Analysis for {personName}:
                
                DevOps Workload:
                {devOpsData}
                
                ServiceNow Workload:
                {serviceNowData}
                
                🧠 Analysis: This person appears in both development and operations systems. 
                Consider workload distribution and potential correlations between development issues and operational incidents.
                """;

            return analysis;
        }
        catch (Exception ex)
        {
            return $"[Correlation Agent Error]: {ex.Message}";
        }
    }
}