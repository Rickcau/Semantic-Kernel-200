# 🛠️ Development Environment Setup

Setting up your development environment correctly is crucial for a smooth AI development experience. This guide will walk you through installing and configuring everything you need to build your GenAI ChatBot.

## 🎯 Learning Objectives

By the end of this section, you will have:
- ✅ Installed all required development tools and SDKs
- ✅ Configured Azure OpenAI Service for AI capabilities
- ✅ Set up Azure DevOps API access for work item integration
- ✅ Configured ServiceNow instance for incident management
- ✅ Created and tested your first Semantic Kernel application
- ✅ Verified all integrations are working correctly

## ⏱️ Time Investment
**Estimated Time**: 60-90 minutes (depending on download speeds and account setup)

---

## 📋 Prerequisites Checklist

### **Required Accounts**
Before starting, ensure you have access to:
- [ ] **Microsoft Azure** subscription (free tier works)
- [ ] **Azure DevOps** organization (free for up to 5 users)
- [ ] **ServiceNow** developer instance (free)
- [ ] **GitHub** account (for code repository)

### **System Requirements**
- **Operating System**: Windows 10/11, macOS, or Linux
- **RAM**: 8GB minimum, 16GB recommended
- **Storage**: 10GB free space for development tools
- **Internet**: Stable connection for API calls and package downloads

---

## 💻 Core Development Tools

### **1. Install .NET 8.0 SDK or higher**

#### **Windows**
1. Download from [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download)
2. Run the installer with default settings
3. Restart your command prompt/terminal

#### **macOS**
```bash
# Using Homebrew (recommended)
brew install dotnet

# Or download installer from Microsoft
```

#### **Linux (Ubuntu/Debian)**
```bash
# Add Microsoft package repository
wget https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb

# Install .NET SDK
sudo apt-get update
sudo apt-get install -y dotnet-sdk-8.0
```

#### **Verify Installation**
```bash
dotnet --version
# Should output: 8.0.x or higher
```

### **2. Choose Your Code Editor**

#### **Option A: Visual Studio 2022 (Windows - Recommended)**
- **Download**: [Visual Studio Community](https://visualstudio.microsoft.com/vs/community/) (free)
- **Workloads to Install**:
  - ASP.NET and web development
  - .NET desktop development
  - Azure development
- **Extensions**: Install AI-related extensions from the marketplace

#### **Option B: Visual Studio Code (Cross-Platform)**
```bash
# Download from code.visualstudio.com
# Install these essential extensions:
```

**Required Extensions**:
- C# Dev Kit (Microsoft)
- .NET Extension Pack (Microsoft)
- Azure Account (Microsoft)
- REST Client (Huachao Mao) - for testing APIs
- GitHub Copilot (optional but recommended)

#### **Option C: JetBrains Rider**
- Professional IDE with excellent .NET support
- 30-day free trial, then paid subscription
- Built-in debugging and profiling tools

### **3. Install Git**

#### **Windows**
- Download from [git-scm.com](https://git-scm.com)
- Use default settings during installation

#### **macOS**
```bash
# Using Homebrew
brew install git

# Or use Xcode Command Line Tools
xcode-select --install
```

#### **Linux**
```bash
# Ubuntu/Debian
sudo apt-get install git

# CentOS/RHEL
sudo yum install git
```

#### **Configure Git**
```bash
git config --global user.name "Your Name"
git config --global user.email "your.email@example.com"
```

---

## ☁️ Cloud Services Setup

### **1. Azure OpenAI Service**

#### **Create Azure OpenAI Resource**
1. **Sign in** to [Azure Portal](https://portal.azure.com)
2. **Create Resource** → Search "OpenAI"
3. **Select** "Azure OpenAI"
4. **Configure**:
   - **Resource Group**: Create new or use existing
   - **Region**: Choose supported region (East US, West Europe, etc.)
   - **Name**: `your-project-openai`
   - **Pricing Tier**: Standard S0

#### **Deploy Models**
1. **Go to** Azure OpenAI Studio ([oai.azure.com](https://oai.azure.com))
2. **Navigate** to Deployments
3. **Create** new deployment:
   - **Model**: `gpt-4` (latest version)
   - **Deployment Name**: `gpt-4`
   - **Version**: Latest available
   - **Tokens per Minute Rate Limit**: 10K (adjust based on needs)

#### **Get Credentials**
1. **In Azure Portal** → Your OpenAI resource
2. **Keys and Endpoint** → Copy:
   - **Endpoint**: `https://your-resource.openai.azure.com/`
   - **Key 1**: Your API key (keep secure!)

### **2. Azure DevOps Setup**

#### **Create Organization (if needed)**
1. **Go to** [dev.azure.com](https://dev.azure.com)
2. **Sign in** with Microsoft account
3. **Create** new organization or use existing

#### **Create Project**
1. **New Project** → Name: `ChatBot-Demo`
2. **Visibility**: Private
3. **Work Item Process**: Agile

#### **Create Sample Work Items**
```
# Create some test bugs for your ChatBot to query
1. Bug: "Login page crashes on mobile"
   - Assigned to: Your name
   - Priority: High
   - State: Active

2. Bug: "Payment form validation error"  
   - Assigned to: Your name
   - Priority: Medium
   - State: New

3. User Story: "Add dark mode support"
   - Assigned to: Your name
   - Priority: Low
   - State: New
```

#### **Generate Personal Access Token (PAT)**
1. **User Settings** (top right) → **Personal Access Tokens**
2. **New Token**:
   - **Name**: `ChatBot-Integration`
   - **Expiration**: 90 days (or custom)
   - **Scopes**: 
     - Work Items: Read & Write
     - Build: Read
     - Release: Read
3. **Copy token** immediately (won't be shown again)

### **3. ServiceNow Developer Instance**

#### **Get Developer Instance**
1. **Go to** [developer.servicenow.com](https://developer.servicenow.com)
2. **Sign up** for free developer account
3. **Request Instance** → Wait for email (usually 1-2 minutes)
4. **Access Instance**: You'll get URL like `https://dev12345.service-now.com`

#### **Create Test Data**
1. **Log into** your ServiceNow instance
2. **Navigate** to Incident → Create New
3. **Create sample incidents**:
   ```
   Incident 1:
   - Short Description: "Email server not responding"
   - Priority: High
   - Assigned to: admin
   - State: In Progress

   Incident 2:
   - Short Description: "Printer offline in Building A"
   - Priority: Medium
   - Assigned to: admin  
   - State: New
   ```

#### **Get API Credentials**
1. **System Definition** → **Web Services** → **REST APIs**
2. **Use basic authentication** with your instance credentials:
   - **Username**: admin
   - **Password**: (your instance password from email)

---

## 🔧 Development Environment Configuration

### **1. Create Project Structure**

#### **Clone Repository Template**
```bash
# Create project directory
mkdir genai-chatbot-demo
cd genai-chatbot-demo

# Initialize git repository
git init
```

#### **Create Solution Structure**
```bash
# Create .NET solution
dotnet new sln -n GenAIChatBot

# Create console app for testing
dotnet new console -n GenAIChatBot.Console
dotnet sln add GenAIChatBot.Console

# Create class library for shared code
dotnet new classlib -n GenAIChatBot.Core
dotnet sln add GenAIChatBot.Core

# Add project references
dotnet add GenAIChatBot.Console reference GenAIChatBot.Core
```

### **2. Install NuGet Packages**

#### **Core Semantic Kernel Packages**
```bash
cd GenAIChatBot.Console

# Core Semantic Kernel
dotnet add package Microsoft.SemanticKernel --version 1.63.0

# Azure OpenAI integration
dotnet add package Microsoft.SemanticKernel.Connectors.AzureOpenAI --version 1.63.0

# Configuration management
dotnet add package Microsoft.Extensions.Configuration --version 8.0.0
dotnet add package Microsoft.Extensions.Configuration.Json --version 8.0.0
dotnet add package Microsoft.Extensions.Configuration.UserSecrets --version 8.0.0

# Logging
dotnet add package Microsoft.Extensions.Logging --version 8.0.0
dotnet add package Microsoft.Extensions.Logging.Console --version 8.0.0

# HTTP clients for API integration
dotnet add package Microsoft.Extensions.Http --version 8.0.0
dotnet add package System.Text.Json --version 8.0.0
```

#### **Azure DevOps Integration**
```bash
# Official Azure DevOps client
dotnet add package Microsoft.TeamFoundationServer.Client --version 19.225.1
dotnet add package Microsoft.VisualStudio.Services.Client --version 19.225.1
```

#### **ServiceNow Integration**
```bash
# HTTP client for REST API calls
dotnet add package RestSharp --version 111.4.1
```

### **3. Configuration Setup**

#### **Create Configuration Files**

**appsettings.json**
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.SemanticKernel": "Debug"
    }
  },
  "AzureOpenAI": {
    "Endpoint": "",
    "ApiKey": "",
    "DeploymentName": "gpt-4"
  },
  "AzureDevOps": {
    "OrganizationUrl": "",
    "ProjectName": "",
    "PersonalAccessToken": ""
  },
  "ServiceNow": {
    "InstanceUrl": "",
    "Username": "admin",
    "Password": ""
  }
}
```

#### **Set Up User Secrets (Recommended for Development)**
```bash
# Initialize user secrets
dotnet user-secrets init

# Add sensitive configuration
dotnet user-secrets set "AzureOpenAI:ApiKey" "your-openai-api-key"
dotnet user-secrets set "AzureDevOps:PersonalAccessToken" "your-devops-pat"
dotnet user-secrets set "ServiceNow:Password" "your-servicenow-password"
```

#### **Create Environment Template**

**.env.example**
```env
# Azure OpenAI Configuration
AZURE_OPENAI_ENDPOINT=https://your-resource.openai.azure.com/
AZURE_OPENAI_API_KEY=your-api-key-here
AZURE_OPENAI_DEPLOYMENT_NAME=gpt-4

# Azure DevOps Configuration
DEVOPS_ORGANIZATION_URL=https://dev.azure.com/your-org
DEVOPS_PROJECT_NAME=ChatBot-Demo
DEVOPS_PAT=your-personal-access-token

# ServiceNow Configuration
SERVICENOW_INSTANCE_URL=https://dev12345.service-now.com
SERVICENOW_USERNAME=admin
SERVICENOW_PASSWORD=your-password

# Optional: Logging Level
LOG_LEVEL=Information
```

---

## 🧪 Create Your First Test Application

### **1. Basic Semantic Kernel Test**

**Program.cs**
```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

// Load configuration
var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .AddUserSecrets<Program>()
    .Build();

// Create kernel
var builder = Kernel.CreateBuilder();

builder.AddAzureOpenAIChatCompletion(
    deploymentName: configuration["AzureOpenAI:DeploymentName"]!,
    endpoint: configuration["AzureOpenAI:Endpoint"]!,
    apiKey: configuration["AzureOpenAI:ApiKey"]!);

builder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Information));

var kernel = builder.Build();

// Test basic functionality
Console.WriteLine("🤖 Testing Semantic Kernel Setup...");
Console.WriteLine("================================");

try
{
    var response = await kernel.InvokePromptAsync(
        "Say hello and confirm you can help with DevOps and ServiceNow questions. Keep it brief.");
    
    Console.WriteLine($"✅ AI Response: {response}");
    Console.WriteLine("✅ Semantic Kernel is working correctly!");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Error: {ex.Message}");
    Console.WriteLine("Check your Azure OpenAI configuration.");
}

Console.WriteLine("\nPress any key to continue...");
Console.ReadKey();
```

### **2. Test Azure DevOps Integration**

**DevOpsTestPlugin.cs** (in GenAIChatBot.Core)
```csharp
using Microsoft.SemanticKernel;
using Microsoft.TeamFoundationServer.Client;
using Microsoft.VisualStudio.Services.Common;
using Microsoft.VisualStudio.Services.WebApi;
using Microsoft.VisualStudio.Services.WorkItemTracking.WebApi;
using System.ComponentModel;

namespace GenAIChatBot.Core;

public class DevOpsTestPlugin
{
    private readonly string _organizationUrl;
    private readonly string _projectName;
    private readonly string _personalAccessToken;

    public DevOpsTestPlugin(string organizationUrl, string projectName, string personalAccessToken)
    {
        _organizationUrl = organizationUrl;
        _projectName = projectName;
        _personalAccessToken = personalAccessToken;
    }

    [KernelFunction]
    [Description("Get count of work items assigned to a specific person")]
    public async Task<string> GetWorkItemCount(
        [Description("Name of the person (assignee)")] string assigneeName)
    {
        try
        {
            var credentials = new VssBasicCredential(string.Empty, _personalAccessToken);
            var connection = new VssConnection(new Uri(_organizationUrl), credentials);
            
            var witClient = connection.GetClient<WorkItemTrackingHttpClient>();
            
            var wiql = $"""
                SELECT [System.Id], [System.Title], [System.WorkItemType], [System.State]
                FROM WorkItems 
                WHERE [System.AssignedTo] CONTAINS '{assigneeName}'
                AND [System.TeamProject] = '{_projectName}'
                """;

            var result = await witClient.QueryByWiqlAsync(new() { Query = wiql });
            var count = result.WorkItems?.Count() ?? 0;
            
            return $"Found {count} work items assigned to {assigneeName}";
        }
        catch (Exception ex)
        {
            return $"Error querying Azure DevOps: {ex.Message}";
        }
    }
}
```

### **3. Test ServiceNow Integration**

**ServiceNowTestPlugin.cs** (in GenAIChatBot.Core)
```csharp
using Microsoft.SemanticKernel;
using RestSharp;
using System.ComponentModel;
using System.Text.Json;

namespace GenAIChatBot.Core;

public class ServiceNowTestPlugin
{
    private readonly string _instanceUrl;
    private readonly string _username;
    private readonly string _password;

    public ServiceNowTestPlugin(string instanceUrl, string username, string password)
    {
        _instanceUrl = instanceUrl;
        _username = username;
        _password = password;
    }

    [KernelFunction]
    [Description("Get count of incidents with specified priority")]
    public async Task<string> GetIncidentCount(
        [Description("Priority level (1=Critical, 2=High, 3=Moderate, 4=Low)")] string priority = "1")
    {
        try
        {
            var client = new RestClient(_instanceUrl);
            var request = new RestRequest($"/api/now/table/incident?sysparm_query=priority={priority}", Method.Get);
            
            // Basic authentication
            request.AddHeader("Authorization", 
                $"Basic {Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{_username}:{_password}"))}");
            request.AddHeader("Accept", "application/json");

            var response = await client.ExecuteAsync(request);
            
            if (response.IsSuccessful && !string.IsNullOrEmpty(response.Content))
            {
                var jsonDoc = JsonDocument.Parse(response.Content);
                var count = jsonDoc.RootElement.GetProperty("result").GetArrayLength();
                
                string priorityName = priority switch
                {
                    "1" => "Critical",
                    "2" => "High", 
                    "3" => "Moderate",
                    "4" => "Low",
                    _ => $"Priority {priority}"
                };
                
                return $"Found {count} {priorityName} incidents in ServiceNow";
            }
            
            return $"Error querying ServiceNow: {response.StatusDescription}";
        }
        catch (Exception ex)
        {
            return $"Error connecting to ServiceNow: {ex.Message}";
        }
    }
}
```

---

## ✅ Verification Tests

### **1. Run Comprehensive Test**

**Update Program.cs**
```csharp
// ... previous code ...

// Test plugins
Console.WriteLine("\n🔧 Testing Azure DevOps Integration...");
var devOpsPlugin = new DevOpsTestPlugin(
    configuration["AzureDevOps:OrganizationUrl"]!,
    configuration["AzureDevOps:ProjectName"]!,
    configuration["AzureDevOps:PersonalAccessToken"]!);

kernel.Plugins.AddFromObject(devOpsPlugin);

Console.WriteLine("\n🎫 Testing ServiceNow Integration...");
var serviceNowPlugin = new ServiceNowTestPlugin(
    configuration["ServiceNow:InstanceUrl"]!,
    configuration["ServiceNow:Username"]!,
    configuration["ServiceNow:Password"]!);

kernel.Plugins.AddFromObject(serviceNowPlugin);

// Test AI with plugins
Console.WriteLine("\n🤖 Testing AI with Integrated Systems...");
var testPrompt = """
You are a helpful assistant that can query Azure DevOps and ServiceNow.
Please check:
1. How many work items are assigned to 'admin' in Azure DevOps
2. How many critical incidents are in ServiceNow

Use the available functions to get this information.
""";

try
{
    var result = await kernel.InvokePromptAsync(testPrompt);
    Console.WriteLine($"✅ Integrated Response: {result}");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Integration Error: {ex.Message}");
}
```

### **2. Expected Output**
When everything is working correctly, you should see:
```
🤖 Testing Semantic Kernel Setup...
================================
✅ AI Response: Hello! I'm ready to help you with DevOps and ServiceNow questions...
✅ Semantic Kernel is working correctly!

🔧 Testing Azure DevOps Integration...

🎫 Testing ServiceNow Integration...

🤖 Testing AI with Integrated Systems...
✅ Integrated Response: I found 3 work items assigned to 'admin' in Azure DevOps and 2 critical incidents in ServiceNow...
```

---

## 🔧 Optional Development Tools

### **1. API Testing Tools**

#### **Brnun**
- Download from [usebruno.com](https://www.usebruno.com)  www.usebruno.com
- Create collections for Azure DevOps and ServiceNow APIs
- Test endpoints before integrating into code

#### **REST Client (VS Code Extension)**
Create `.http` files for API testing:

**test-apis.http**
```http
### Test Azure DevOps API
GET {{devops_url}}/{{project}}/_apis/wit/workitems?ids=1,2,3&api-version=7.0
Authorization: Basic {{pat_token_base64}}

### Test ServiceNow API  
GET {{servicenow_url}}/api/now/table/incident?sysparm_limit=10
Authorization: Basic {{servicenow_auth_base64}}
Accept: application/json
```

### **2. Database Tools (Optional)**

#### **Azure Data Studio**
- Free, cross-platform database tool
- Useful if you add database caching later
- Download from [docs.microsoft.com/sql/azure-data-studio](https://docs.microsoft.com/sql/azure-data-studio)

### **3. Monitoring Tools**

#### **Application Insights (Azure)**
```bash
# Add Application Insights package
dotnet add package Microsoft.ApplicationInsights.AspNetCore --version 2.22.0
```

---

## 🚨 Troubleshooting Common Issues

### **Issue: Azure OpenAI Authentication Failed**
**Symptoms**: 401 Unauthorized errors
**Solutions**:
- Verify endpoint URL format: `https://your-resource.openai.azure.com/`
- Check API key is correct (no extra spaces)
- Ensure deployment name matches exactly
- Verify region supports GPT-4

### **Issue: Azure DevOps PAT Token Error**
**Symptoms**: 203 Non-Authoritative Information
**Solutions**:
- Check token expiration date
- Verify scopes include "Work Items (Read)"
- Test token with REST API directly
- Ensure organization URL is correct

### **Issue: ServiceNow Connection Timeout**
**Symptoms**: Network timeouts or 404 errors
**Solutions**:
- Verify instance URL (should include `https://`)
- Check instance is active (developer instances hibernate)
- Test credentials via web browser
- Ensure basic auth credentials are correct

### **Issue: NuGet Package Conflicts**
**Symptoms**: Build errors about version conflicts
**Solutions**:
```bash
# Clear package cache
dotnet nuget locals all --clear

# Restore packages
dotnet restore

# Update to latest compatible versions
dotnet add package Microsoft.SemanticKernel --version 1.63.0
```

---

## 📚 Next Steps

### **Environment Setup Complete! ✅**
You now have:
- ✅ .NET 8.0 SDK installed and configured
- ✅ Code editor with AI development extensions  
- ✅ Azure OpenAI Service connected and working
- ✅ Azure DevOps API integration functional
- ✅ ServiceNow developer instance connected
- ✅ Basic Semantic Kernel application running
- ✅ All integrations tested and verified

### **Ready for Level 2**
Now that your environment is ready, proceed to:
**[Level 2: Basic ChatBot](../02-basic-chatbot/)** where you'll build your first conversational AI assistant.

### **Keep This Reference Handy**
Bookmark this setup guide - you may need to refer back to it when:
- Setting up additional development machines
- Helping teammates get started
- Troubleshooting configuration issues
- Adding new integrations

---

**🎉 Congratulations! Your GenAI development environment is ready.**

**Next Step**: [Build Your First ChatBot](../02-basic-chatbot/) →
