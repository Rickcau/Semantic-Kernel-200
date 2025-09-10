# 💬 Example ChatBot Queries

This guide provides sample queries you can use to test your GenAI Support ChatBot. These examples demonstrate the bot's capabilities and help you understand what types of questions it can answer.

## 🎯 Query Categories

### **Azure DevOps Queries** 🔧

#### **Work Item Counts**
```
• "How many work items are assigned to John?"
• "How many bugs are assigned to Sarah?"
• "Show me the count of active tasks for the development team"
• "How many work items are in 'In Progress' status?"
```

#### **Work Item Details**
```
• "Get details for work item 1234"
• "Show me information about bug 5678"
• "What's the status of work item 999?"
• "Tell me about the recent work items created this week"
```

#### **User-Specific Queries**
```
• "What bugs are assigned to Alice?"
• "Show me recent work items assigned to Bob"
• "List all tasks assigned to the QA team"
• "What work items did Carol complete this month?"
```

#### **Priority and Status Queries**
```
• "Show me all critical priority bugs"
• "What high-priority work items are open?"
• "List all bugs in 'Active' status"
• "Show me work items that are 'Ready for Review'"
```

### **ServiceNow Queries** 🎫

#### **Incident Management**
```
• "Show me critical ServiceNow incidents"
• "How many open incidents are there?"
• "What incidents are assigned to the Network team?"
• "List high-priority incidents from the last week"
```

#### **Ticket Status**
```
• "What's the status of incident INC0012345?"
• "Show me details for ticket REQ0067890"
• "Are there any critical tickets open right now?"
• "What tickets were resolved today?"
```

#### **Team-Based Queries**
```
• "Show incidents assigned to the Security team"
• "What tickets does the Help Desk team have?"
• "List all incidents for the Brand team"
• "Show me tickets assigned to David from IT"
```

### **Cross-Platform Queries** 🔄

#### **Summary Reports**
```
• "Give me a summary of all critical issues across DevOps and ServiceNow"
• "What's the current workload across all teams?"
• "Show me all high-priority items from both systems"
• "What urgent items need attention today?"
```

#### **Comparative Analysis**
```
• "Compare the number of bugs in DevOps vs incidents in ServiceNow"
• "Show me the workload distribution across both platforms"
• "Which team has more critical issues - DevOps or ServiceNow?"
```

## 🚀 Testing Your ChatBot

### **Basic Functionality Test**
Start with these simple queries to verify your bot is working:

1. **Connection Test**
   ```
   "Hello, can you help me with DevOps queries?"
   ```

2. **Simple Count Query**
   ```
   "How many work items are there?"
   ```

3. **Specific User Query**
   ```
   "Show me work items assigned to [YourName]"
   ```

### **Advanced Functionality Test**
Once basic queries work, try these more complex examples:

1. **Multi-Parameter Query**
   ```
   "Show me critical bugs assigned to John that were created this week"
   ```

2. **Status and Priority Filtering**
   ```
   "List all high-priority work items in 'In Progress' status"
   ```

3. **Cross-System Query**
   ```
   "What critical issues do we have across both DevOps and ServiceNow?"
   ```

## 🎨 Expected Response Formats

### **Work Item Count Response**
```
🔧 Azure DevOps Query Results

📊 Work items assigned to John: 5

Breakdown by type:
• 🐛 Bugs: 2
• 📋 Tasks: 2  
• 📖 User Stories: 1

Status summary:
• 🟡 Active: 3
• 🔵 In Progress: 2
```

### **Work Item Details Response**
```
📋 **Bug #1234: Login page not responsive**

📊 **Status**: Active
👤 **Assigned to**: Sarah Johnson
🎯 **Priority**: 🔴 Critical (P1)
📅 **Created**: Dec 15, 2024 by Mike Smith

📝 **Description**:
The login page fails to load properly on mobile devices...

🔗 **Links**:
• [View in DevOps](https://dev.azure.com/project/_workitems/edit/1234)
• [Related Pull Request](https://dev.azure.com/project/_git/repo/pullrequest/567)
```

### **ServiceNow Incident Response**
```
🎫 ServiceNow Critical Incidents (3 found)

🔴 **INC0012345**: Email server down
   • Assigned to: Network Team
   • Priority: P1 - Critical
   • Created: 2 hours ago

🟡 **INC0012346**: VPN connection issues  
   • Assigned to: IT Support
   • Priority: P2 - High
   • Created: 4 hours ago

🔴 **INC0012347**: Database performance degraded
   • Assigned to: DBA Team  
   • Priority: P1 - Critical
   • Created: 6 hours ago
```

## 🛠️ Troubleshooting Query Issues

### **If the bot doesn't understand your query:**
1. **Be more specific** - Instead of "show bugs", try "show me bugs assigned to John"
2. **Use full names** - "John Smith" instead of just "John"
3. **Check spelling** - Ensure user names and work item IDs are correct
4. **Try simpler queries first** - Start with basic counts before complex filters

### **If you get authentication errors:**
1. **Verify API tokens** - Check your Azure DevOps and ServiceNow credentials
2. **Check permissions** - Ensure your tokens have read access to work items
3. **Test connectivity** - Verify you can access the APIs directly

### **If responses are incomplete:**
1. **Check API limits** - Large queries may be truncated
2. **Refine your query** - Use date ranges or specific filters
3. **Try smaller batches** - Query one team or project at a time

## 🎯 Best Practices for Queries

### **✅ Do:**
- Use specific user names and work item IDs when possible
- Include context like "this week", "high priority", or "active status"
- Test simple queries before complex ones
- Be patient - API calls may take a few seconds

### **❌ Don't:**
- Use overly broad queries like "show me everything"
- Expect real-time data - there may be a small delay
- Use abbreviated names that could match multiple users
- Include sensitive information in queries

## 🔗 Related Resources

- **[FAQ](./FAQ.md)** - Common questions and troubleshooting
- **[Sample Code](../samples/)** - Working examples to study
- **[DevOps Integration Guide](./learning-path/03-devops-integration/)** - Deep dive into Azure DevOps
- **[ServiceNow Integration Guide](./learning-path/04-servicenow-integration/)** - ServiceNow API details

---

**Need help?** Check the **[FAQ](./FAQ.md)** or review the **[troubleshooting guides](./learning-path/)** in the learning path documentation.
