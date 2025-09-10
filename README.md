# 📖 How to Use This Repository

This guide explains how to navigate and use this educational repository effectively, whether you're a complete beginner or an experienced developer looking to understand GenAI ChatBot development by leveraging Agents and Agentic logic using Semantic Kernel and various Azure AI Foundry services.

## 🎯 Repository Purpose

This repository teaches you to build a **GenAI ChatBot** that can answer questions like:
- "How many bugs are assigned to Steve?"
- "What's the status of Bug 1234?"
- "Show me critical ServiceNow incidents"

By integrating with **Azure DevOps** and **ServiceNow** APIs using **.NET** and **Semantic Kernel**.

---

## 🗺️ Navigation Guide

### 📍 **I'm Completely New to AI** 
**Start Here**: [`docs/learning-path/01-ai-fundamentals/`](./docs/learning-path/01-ai-fundamentals/)

**Your Journey**:
1. Read the AI basics → 2. Complete exercises → 3. Move to next level

**Time Investment**: Plan 2-3 hours for foundational knowledge

### 📍 **I Know Some AI But New to Semantic Kernel**
**Start Here**: [`docs/learning-path/02-basic-chatbot/`](./docs/learning-path/02-basic-chatbot/)

**Your Journey**:
1. Build basic bot → 2. Add DevOps integration → 3. Add ServiceNow integration

**Time Investment**: Skip to hands-on coding, plan 15-20 hours total

### 📍 **I Want Working Code Examples**
**Start Here**: [`samples/01-basic-chatbot/`](./samples/01-basic-chatbot/)

**Your Journey**:
1. Clone repository → 2. Run setup script → 3. Test each sample progressively

**Time Investment**: 1 hour setup + 2-4 hours per sample

### 📍 **I Need Production Guidance**
**Start Here**: [`samples/05-production-ready/`](./samples/05-production-ready/) and [`docs/deployment/`](./docs/deployment/)

**Your Journey**:
1. Review architecture → 2. Study security patterns → 3. Implement monitoring

**Time Investment**: 8-12 hours for enterprise deployment

### 📍 **I Want to Contribute**
**Start Here**: [`CONTRIBUTING.md`](./CONTRIBUTING.md)

**Your Journey**:
1. Read contribution guide → 2. Pick an issue → 3. Submit PR

---

## 🚀 Quick Start Paths

### ⚡ **5-Minute Quick Start**
```bash
# Clone and setup
git clone https://github.com/your-org/genai-chatbot-devops-servicenow.git
cd genai-chatbot-devops-servicenow
./scripts/setup.ps1

# Run basic chatbot
cd samples/01-basic-chatbot
dotnet run
```

### ⚡ **30-Minute Demo**
1. **Setup** (5 mins): Run setup script
2. **Basic Bot** (10 mins): [`samples/01-basic-chatbot/`](./samples/01-basic-chatbot/)
3. **DevOps Integration** (15 mins): [`samples/02-devops-integration/`](./samples/02-devops-integration/)

### ⚡ **2-Hour Deep Dive**
1. **Foundation** (30 mins): Read [`docs/learning-path/01-ai-fundamentals/`](./docs/learning-path/01-ai-fundamentals/)
2. **Build Basic Bot** (45 mins): Complete [`samples/01-basic-chatbot/`](./samples/01-basic-chatbot/)
3. **Add Integration** (45 mins): Complete [`samples/02-devops-integration/`](./samples/02-devops-integration/)

---

## 📚 Learning Path Usage

### **Linear Learning** (Recommended for Beginners)
Follow the numbered sequence:
1. [`01-ai-fundamentals/`](./docs/learning-path/01-ai-fundamentals/) → Read concepts
2. [`02-basic-chatbot/`](./docs/learning-path/02-basic-chatbot/) → Build first bot
3. [`03-devops-integration/`](./docs/learning-path/03-devops-integration/) → Add DevOps
4. [`04-servicenow-integration/`](./docs/learning-path/04-servicenow-integration/) → Add ServiceNow
5. [`05-advanced-systems/`](./docs/learning-path/05-advanced-systems/) → Multi-agent systems
6. [`06-production-deployment/`](./docs/learning-path/06-production-deployment/) → Go to production

### **Topic-Based Learning** (For Experienced Developers)
Pick topics based on your needs:
- **Security Focus**: [`docs/security/`](./docs/security/) + [`docs/learning-path/06-production-deployment/security-checklist.md`](./docs/learning-path/06-production-deployment/security-checklist.md)
- **Architecture Focus**: [`docs/architecture/`](./docs/architecture/) + [`samples/04-multi-agent-system/`](./samples/04-multi-agent-system/)
- **Integration Focus**: [`docs/learning-path/03-devops-integration/`](./docs/learning-path/03-devops-integration/) + [`docs/learning-path/04-servicenow-integration/`](./docs/learning-path/04-servicenow-integration/)

---

## 🛠️ Sample Code Usage

### **Sample Structure**
Each sample follows the same pattern:
```
📁 samples/XX-sample-name/
├── 📄 README.md           ← What this sample teaches
├── 📄 Program.cs          ← Main application entry
├── 📄 *.csproj            ← Project configuration
├── 📄 .env.example        ← Configuration template
└── 📁 src/                ← Source code organization
```

### **How to Use Each Sample**

#### **Step 1: Read the README**
Every sample has a README explaining:
- What you'll learn
- Prerequisites
- Setup instructions
- Key concepts demonstrated

#### **Step 2: Setup Environment**
```bash
cd samples/XX-sample-name
cp .env.example .env
# Edit .env with your credentials
```

#### **Step 3: Install Dependencies**
```bash
dotnet restore
dotnet build
```

#### **Step 4: Run and Experiment**
```bash
dotnet run
# Try the example queries
# Modify the code and re-run
```

#### **Step 5: Review Source Code**
Study the `src/` folder to understand:
- How services are organized
- How plugins are implemented
- How errors are handled

---

## 📖 Documentation Usage

### **Documentation Types**

| Type | Purpose | When to Use |
|------|---------|-------------|
| **Learning Path** | Educational content | When learning new concepts |
| **Architecture** | System design | When designing your solution |
| **Security** | Security practices | Before production deployment |
| **Deployment** | Deployment guides | When deploying to environments |
| **Monitoring** | Observability setup | For production monitoring |
| **External Resources** | Links to other materials | For additional learning |

### **Documentation Navigation Tips**

#### **Use the README Files**
Every folder has a README that explains:
- What's in that folder
- How content is organized  
- Where to go next

#### **Follow Cross-References**
Look for links like:
- `→ See also: [Advanced Patterns](./advanced-patterns.md)`
- `📍 Prerequisites: Complete [Basic Setup](../setup/)`
- `🔗 Related: [Security Guide](../../security/)`

#### **Use Search Effectively**
- **File search**: Look for specific topics in file names
- **Content search**: Use GitHub's repository search
- **Code search**: Search within code samples

---

## 🧪 Testing and Validation

### **Verify Your Setup**
```bash
# Run verification script
./scripts/setup.ps1 -Verify

# Test basic functionality
cd samples/01-basic-chatbot
dotnet test
```

### **Validate Learning**
Each learning module includes:
- **Knowledge checks**: Quick quizzes
- **Exercises**: Hands-on practice
- **Projects**: Apply what you learned

### **Test Your Bot**
Use the example queries in [`docs/example-queries.md`](./docs/example-queries.md):
```
User: "How many bugs are assigned to Steve?"
Expected: Bot queries DevOps API and returns count
```

---

## 🤝 Getting Help

### **Self-Service Resources**
1. **FAQ**: [`docs/FAQ.md`](./docs/FAQ.md) - Common questions
2. **Troubleshooting**: [`docs/TROUBLESHOOTING.md`](./docs/TROUBLESHOOTING.md) - Common issues
3. **Examples**: [`docs/example-queries.md`](./docs/example-queries.md) - Expected behavior

### **Community Support**
1. **GitHub Issues**: Report bugs or ask questions
2. **Discussions**: Community Q&A and ideas
3. **Pull Requests**: Contribute improvements

### **Office Hours** (If Available)
- **When**: Fridays 2-4 PM EST
- **Where**: Discord/Teams (link in README)
- **What**: Live help with setup and implementation

---

## 🎯 Success Metrics

### **Beginner Success**
- [ ] Successfully run basic chatbot
- [ ] Understand what Semantic Kernel does
- [ ] Can modify simple prompts
- [ ] Understands agent vs plugin concepts

### **Developer Success**  
- [ ] Built working DevOps integration
- [ ] Built working ServiceNow integration
- [ ] Can add new query types
- [ ] Understands error handling patterns

### **Production Success**
- [ ] Deployed secure, monitored solution
- [ ] Implemented proper authentication
- [ ] Added logging and observability
- [ ] Can scale and maintain the system

---

## 📋 Repository Maintenance

### **Keeping Content Updated**
- **Check monthly**: External links and API versions
- **Update quarterly**: Sample code and dependencies
- **Review annually**: Learning path structure and content

### **Contributing Back**
When you find issues or improvements:
1. **Small fixes**: Edit files directly via GitHub
2. **Larger changes**: Fork, modify, and submit PR
3. **New content**: Follow [`CONTRIBUTING.md`](./CONTRIBUTING.md) guidelines

---

## 🚀 What to Expect

### **Time Investment by Role**

| Role | Recommended Path | Time Investment |
|------|------------------|-----------------|
| **Student/Beginner** | Full learning path | 40-50 hours |
| **Developer** | Samples + key docs | 20-30 hours |
| **Architect** | Architecture + production samples | 15-20 hours |
| **DevOps Engineer** | Deployment + monitoring docs | 10-15 hours |

### **Learning Outcomes**
By the end, you should be able to:
- ✅ Build intelligent ChatBots using Semantic Kernel
- ✅ Integrate with enterprise APIs (DevOps, ServiceNow)
- ✅ Deploy production-ready AI solutions
- ✅ Implement security and monitoring best practices
- ✅ Troubleshoot and maintain AI systems

---

**🎉 Ready to start? Begin with the [main README](./README.md) to choose your path!**
