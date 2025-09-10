# ❓ Frequently Asked Questions (FAQ)

Common questions and answers about the GenAI Support ChatBot repository and implementation.

## 🚀 Getting Started

### **Q: I'm new to AI development. Where should I start?**
**A:** Begin with the **[AI Fundamentals](./learning-path/01-ai-fundamentals/)** module, then follow the learning path sequentially. Allow 2-3 hours for the fundamentals module.

### **Q: Can I skip directly to the code samples?**
**A:** Yes! If you're experienced with AI/ML, jump to **[Sample 01: Basic ChatBot](../samples/01-basic-chatbot/)**. Each sample has setup instructions and prerequisites listed.

### **Q: What programming languages and frameworks are used?**
**A:** 
- **Backend**: C# and .NET with Semantic Kernel framework
- **Frontend**: Next.js (React) with TypeScript and Tailwind CSS  
- **APIs**: Azure DevOps REST API, ServiceNow REST API
- **AI Services**: Azure OpenAI or OpenAI GPT models

### **Q: Do I need Azure services to run this?**
**A:** Not necessarily. You can use:
- **Azure OpenAI** (recommended for enterprise)
- **OpenAI API** directly
- **Local models** with appropriate Semantic Kernel connectors

## 🔧 Technical Setup

### **Q: How do I get the required API keys?**
**A:** You'll need:
1. **Azure DevOps Personal Access Token (PAT)**
   - Go to Azure DevOps → User Settings → Personal Access Tokens
   - Grant "Work Items (Read)" permissions
2. **ServiceNow API credentials**
   - Contact your ServiceNow admin for API user credentials
3. **OpenAI API key** 
   - Get from OpenAI platform or Azure OpenAI service

### **Q: The ChatBot isn't connecting to my DevOps instance. What's wrong?**
**A:** Check these common issues:
- **PAT permissions**: Ensure your token has "Work Items (Read)" access
- **Organization URL**: Use format `https://dev.azure.com/YourOrg`
- **Project name**: Must match exactly (case-sensitive)
- **Token expiration**: PATs expire - check if yours is still valid

### **Q: How do I configure the bot for my organization's data?**
**A:** 
1. Update `.env` file with your API endpoints and credentials
2. Modify the WIQL queries in the DevOps plugin for your work item fields
3. Adjust ServiceNow table names and fields to match your instance
4. Test with simple queries first before complex ones

### **Q: Can I run this locally without deploying to the cloud?**
**A:** Yes! All samples can run locally:
```bash
cd samples/01-basic-chatbot
dotnet restore
dotnet build
dotnet run
```

## 🤖 ChatBot Functionality

### **Q: What types of questions can the ChatBot answer?**
**A:** The bot can handle:
- Work item counts and details from Azure DevOps
- ServiceNow incident and ticket information
- Cross-platform summaries and comparisons
- User-specific assignments and workloads

See **[Example Queries](./example-queries.md)** for specific examples.

### **Q: Why doesn't the bot understand my query?**
**A:** Common issues:
- **Be specific**: "Show bugs for John" vs "Show me bugs assigned to John Smith"
- **Check names**: Ensure user names match exactly as they appear in your system
- **Use simple language**: Avoid complex grammar or abbreviations
- **Test incrementally**: Start with simple queries, then add complexity

### **Q: How do I add support for other systems (like Jira)?**
**A:** 
1. Study the existing plugin architecture in **[Sample 02](../samples/02-devops-integration/)**
2. Create a new plugin class following the DevOps plugin pattern
3. Implement the API calls for your target system
4. Add the plugin to your Semantic Kernel configuration
5. Test with simple queries first

### **Q: The bot responses are too slow. How can I improve performance?**
**A:** Try these optimizations:
- **Cache responses**: Implement response caching for repeated queries
- **Limit result sets**: Use TOP clauses in WIQL queries
- **Async processing**: Use async/await patterns throughout
- **Connection pooling**: Configure HTTP client connection pooling

## 🎯 Learning Path

### **Q: How long does it take to complete the full learning path?**
**A:** Estimated times:
- **Complete beginner**: 20-30 hours total
- **Experienced developer**: 15-20 hours
- **AI-experienced developer**: 8-12 hours

### **Q: Can I skip modules in the learning path?**
**A:** Some modules build on others:
- **Required sequence**: 01 → 02 → 03 or 04
- **Optional**: 05 (Advanced) and 06 (Production) can be taken independently
- **Skip if experienced**: Module 01 can be skipped if you know AI basics

### **Q: Are there practical exercises in each module?**
**A:** Yes! Each module includes:
- **Hands-on exercises** with step-by-step instructions
- **Code samples** to run and modify
- **Knowledge checks** to validate understanding
- **Mini-projects** to apply concepts

## 🏗️ Architecture & Design

### **Q: How does the multi-agent system work?**
**A:** The advanced architecture uses:
- **Orchestrator agent**: Coordinates overall conversation flow
- **DevOps agent**: Specialized for Azure DevOps queries
- **ServiceNow agent**: Handles ServiceNow-specific requests
- **Formatter agent**: Standardizes response formatting

See **[Advanced Systems](./learning-path/05-advanced-systems/)** for details.

### **Q: Is this secure for production use?**
**A:** The samples show security patterns including:
- **API key protection**: Stored in environment variables
- **Input validation**: Sanitizing user queries
- **Rate limiting**: Preventing API abuse
- **Error handling**: Avoiding information leakage

Review **[Production Deployment](./learning-path/06-production-deployment/)** for comprehensive security guidance.

### **Q: How do I scale this for my enterprise?**
**A:** Consider these approaches:
- **Container deployment**: Docker/Kubernetes for scalability
- **Load balancing**: Multiple bot instances behind a load balancer  
- **Caching layer**: Redis for response caching
- **Monitoring**: Application Insights for observability

## 🔄 Integration & APIs

### **Q: My organization uses custom fields in DevOps. How do I handle them?**
**A:** 
1. Identify your custom field names (e.g., "Custom.TeamName")
2. Update the WIQL queries in the DevOps plugin
3. Modify the response formatting to include your fields
4. Test with queries that use your custom fields

### **Q: Can I integrate with multiple Azure DevOps organizations?**
**A:** Yes, but requires code modification:
- Create separate plugin instances for each organization
- Configure different API endpoints and tokens
- Update the orchestrator to route queries to appropriate instances

### **Q: How do I handle authentication errors?**
**A:** Common solutions:
- **Token refresh**: Implement automatic PAT renewal
- **Fallback credentials**: Have backup authentication methods
- **Error messaging**: Provide clear guidance when auth fails
- **Monitoring**: Alert when authentication starts failing

## 🐛 Troubleshooting

### **Q: The build fails with dependency errors. What should I do?**
**A:** 
```bash
# Clean and restore packages
dotnet clean
dotnet restore
dotnet build

# If still failing, check .NET version
dotnet --version  # Should be 6.0 or higher
```

### **Q: I get "Rate limit exceeded" errors. How do I handle this?**
**A:** Implement rate limiting strategies:
- **Retry logic**: Exponential backoff on rate limit errors
- **Request queuing**: Batch requests to avoid hitting limits
- **Caching**: Store results to reduce API calls
- **Monitoring**: Track API usage patterns

### **Q: The UI doesn't load properly. What's wrong?**
**A:** For the Next.js UI:
```bash
cd chat-bot-ui
npm install
npm run build
npm run dev
```
Common issues:
- **Node version**: Requires Node.js 18 or higher
- **Port conflicts**: Try `npm run dev:http` for different port
- **Dependencies**: Run `npm audit fix` for security updates

## 📚 Resources & Community

### **Q: Where can I get more help?**
**A:** 
- **GitHub Issues**: Report bugs or ask technical questions
- **Documentation**: Comprehensive guides in the learning path
- **Sample Code**: Working examples with detailed comments
- **External Links**: Microsoft Semantic Kernel documentation

### **Q: How can I contribute to this repository?**
**A:** 
1. **Fork the repository**
2. **Create a feature branch** with your improvements
3. **Pick an issue** from the GitHub issues list
4. **Submit a pull request** with clear description of changes

### **Q: Is this repository actively maintained?**
**A:** Yes! The repository includes:
- **Regular updates** to sample code and documentation
- **Issue tracking** for bugs and feature requests  
- **Community contributions** welcomed and reviewed
- **Learning path updates** as technologies evolve

## 🚀 Advanced Topics

### **Q: How do I implement custom prompt engineering?**
**A:** Study the prompt engineering patterns in:
- **[Basic ChatBot](./learning-path/02-basic-chatbot/)** - Simple prompts
- **[Advanced Systems](./learning-path/05-advanced-systems/)** - Complex prompt orchestration

### **Q: Can I use this with on-premises systems?**
**A:** Yes, with modifications:
- **VPN connectivity**: Ensure network access to on-premises APIs
- **Authentication**: May need different auth patterns (Windows Auth, certificates)
- **Proxy configuration**: Configure HTTP clients for proxy usage

### **Q: How do I add natural language processing for better query understanding?**
**A:** Advanced techniques:
- **Intent recognition**: Use LUIS or other NLP services
- **Entity extraction**: Identify names, dates, priorities from text
- **Query preprocessing**: Clean and enhance user input before processing
- **Context management**: Remember conversation history for better understanding

---

**Still have questions?** 
- Check the **[Example Queries](./example-queries.md)** for usage examples
- Review the **[Learning Path](./learning-path/)** documentation
- Open an issue on **[GitHub](https://github.com/rickcau-org/GenAI-Support-ChatBot/issues)** for technical support
