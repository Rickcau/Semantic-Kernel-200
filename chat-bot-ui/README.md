# Support ChatBot Assistant

A modern web interface for managing Azure DevOps and ServiceNow support tickets through natural language interactions. Built with Next.js 14, TypeScript, and Tailwind CSS. This frontend provides an intuitive chat-based interface for Azure DevOps and ServiceNow operations including checking status of bugs in ADO and Service Now.

For now, we will be using mock data to demo the concept then we will move to leveraging the actual REST Endpoints for both Azure DevOps and ServiceNow.

The following are some examples of user prompts we are targeting for this solution:
🧠 Example Queries:
  • “What’s the status of ticket BUG-123?”
  • “Summarize open critical tickets for Brand team.”
  • “What bugs were fixed in the last 7 days?”


[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

## Features

- 🚢 **Natural Language**: Chat-based interface for Realtime Support Bot operations
- 📦 **Check Status of Bugs**: Check status of bugs in both Azure DevOps and ServiceNow
- 🏷️ **Summarize tickets by team**: Summarize support tickets by team
- 📍 **Outline of bugs fixed in last <X> Days**: Provide an outline of the bug fixed in last <x> days
- 📋 **Support Management**: View and manage existing support cases (out side of scope for now)
- 🎯 **Smart Action Buttons**: Pre-built actions for common operations
- 📱 **Parameter Forms**: Intuitive forms for complex support parameters
- 🌙 **Dark/Light Theme**: Adaptive UI with theme switching
- 💾 **Recent Actions**: History of recent actions
- 🔄 **Mock Mode**: Development mode with sample data
- 🚀 **Responsive Design**: Mobile-friendly interface

## Tech Stack

- **Framework**: Next.js 14 (App Router)
- **Language**: TypeScript
- **Styling**: Tailwind CSS
- **UI Components**: Shadcn UI (Radix UI primitives)
- **State Management**: React Hooks
- **HTTP Client**: Native Fetch API
- **Development Mode**: HTTP/HTTPS options with SSL certificates
- **Backend Integration**: Support Chat API (FastAPI)

## Architecture

The application follows a modern React architecture with:

- **Chat Interface**: Real-time messaging with AI assistant
- **Action System**: Pre-built actions for common support operations
- **Parameter Forms**: Dynamic forms with validation for complex operations
- **Mock Mode**: Development environment with sample sADO and ServiceNow data
- **Theme System**: Dark/light mode with system preference detection

## Getting Started

### Prerequisites

- Node.js 18+ 
- npm or yarn
- SupportBot Chat API backend (.NET)
- Access to Azure DevOps and ServiceNow REST

### Installation

1. Clone the repository:
```bash
git clone https://github.com/your-repo/Ship360-CW.git
cd Ship360-CW/ship360-ui
```

2. Install dependencies:
```bash
npm install
```

3. Create a `.env.local` file:
```env
```

### Development

Start the development server:
```bash
npm run dev
```

You'll be prompted to choose:
1. **HTTP** (Port 3000) - Standard development
2. **HTTPS** (Port 3443) - Secure development with SSL certificates

The application will open at:
- HTTP: `http://localhost:3000`
- HTTPS: `https://localhost:3443`

### Building for Production

```bash
npm run build
npm run start
```

## Environment Variables

Create a `.env.local` file in the root directory with the following variables:

```env
  # Server-side only (not exposed to browser)
  API_BASE_URL=http://localhost:8000
  # Client-side environment variables (must be prefixed with NEXT_PUBLIC_)
  NEXT_PUBLIC_API_CONFIGURED=true
  API_KEY=1234
```

### Environment Variable Descriptions

- `API_BASE_URL`: SupportBot Chat API backend URL (default: http://localhost:8000)
- `NNEXT_PUBLIC_API_CONFIGURED`: Can change to false which enables mock mode.
- `API_KEY`: API authentication key for backend communication (not used)

## Available Support ChatBot Operations

The Support ChatBot Assistant supports the following support operations through natural language chat and action buttons:

### 📋 **Bug Status Operations**
- **Check Status by Bug Number**: That is the current status of a Bug?

### 🏷️ **Summarize Tickets by team**  
- **Summarize by Team**: Generate summary for tickets assigned to a team for last 7 days

### 📍 **Stat Operations**
- **Provide Stats for Bugs in Last <x> days**: Generate summary for bugs fixed in last 3, 5 or 7 days

### 📋 **Support Management**
**Out of Scope** but this is an example of additional features that could be added.
- **Change Status of Bug**: Cancel existing shipments by shipment ID

Each operation supports both natural language prompts and structured parameter forms for complex operations.

## Mock Mode

Enable mock mode to test the interface without a backend connection:
- Toggle available in the UI
- Pre-configured support responses
- Sample rate shopping data
- Mock tracking information
- No API connection required

Perfect for development and testing support workflows without hitting actual Azure DevOps or ServiceNow APIs.

## Deployment

The application is designed for deployment to various platforms:

### Azure App Service
- Builds with `npm run build`
- Runs with `npm run start`
- Environment variables configured in App Service Configuration
- Supports Azure Easy Auth for authentication

### Docker Deployment
- Containerized deployment support
- Environment variables passed via container configuration
- SSL certificate support for HTTPS

### Development Requirements
- Node.js 18+
- Support ChatBot API backend running
- Proper environment variables configured

## Project Structure

```
app/                     # Next.js app router
├── api/                # API routes
│   ├── chat/           # Chat API proxy to backend
│   └── action/         # Action handling
├── globals.css         # Global styles
├── layout.tsx          # Root layout
├── page.tsx            # Main chat interface
└── providers.tsx       # Theme and context providers

components/             # React components
├── ui/                # Shadcn UI components (button, input, etc.)
├── action-buttons.tsx  # Support action buttons
├── action-parameters-dialog.tsx  # Parameter forms
├── form-section.tsx    # Collapsible form sections
├── message-bubble.tsx  # Chat message display
├── recent-actions.tsx  # Recent action history
└── theme-switcher.tsx  # Dark/light theme toggle

lib/                   # Utilities and configuration
├── config.ts          # Environment configuration
├── mockData.ts        # Mock responses for development
└── utils.ts           # Utility functions

types/                 # TypeScript type definitions
├── actions.ts         # Action and parameter types
├── api.ts             # API request/response types
└── chat.ts            # Chat message types

scripts/               # Development scripts
└── dev-prompt.js      # Development server selection

certificates/          # SSL certificates for HTTPS development
├── localhost.pem      # SSL certificate (not tracked in git)
└── localhost-key.pem  # SSL private key (not tracked in git)
```

## Contributing

1. Fork the repository
2. Create your feature branch
3. Commit your changes
4. Push to the branch
5. Create a Pull Request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details. 

## Key Features & Components

### Collapsible Form Sections

The Support ChatBot Assistant includes collapsible form sections to improve user experience for complex support operations with multiple parameters.

#### Features:
- **Organized Form Fields**: Logical grouping of support parameters (BugID, TicketID, AssignedTo, Priority, Status)
- **Expandable Sections**: Better space management for complex operations like TBD
- **Smooth Animations**: Enhanced user experience with section transitions  
- **Mobile Responsive**: Optimized for mobile support operations

#### Support Use Cases:
- **Check Status of Bug Forms**: TicketID, AssignedTo, Status, Priority, Brand (ServiceNow), TicketNumber (ServiceNow)
- **Summarize tickets by team**: User must enter team name
- **What bugs were fixed in the last 7 days?**: User must ask for items in ADO or ServiceNow or Both.

#### Example Usage:

```jsx
import { FormSection } from '@/components/form-section'

function CheckStatusForm() {
  return (
    <form>
      <FormSection title="Bug Status Details" defaultOpen={true}>
        <input placeholder="TicketID (ADO)" />
        <input placeholder="TicketNumber (ServiceNow)" />
        <input placeholder="AssignedTo (ADO)" />
        <input placeholder="Status (ADO)" />
        <input placeholder="Priority (ADO)" />
        <input placeholder="Priority (ServiceNow)" />
        <input placeholder="Brand (ServiceNow)" />
      </FormSection>
    </form>
  )
}
```

### Action System

The application features a comprehensive action system for common support operations:

- **Quick Actions**: Pre-built buttons for bug status, summary by team, bugs fixed in last 3, 5 or 7 days
- **Parameter Forms**: Dynamic forms with validation for complex support parameters  
- **Recent Actions**: History of support operations for quick reuse
- **Smart Templates**: Natural language prompt templates with parameter substitution

### Required Dependencies

All necessary UI dependencies are included in package.json:
- `@radix-ui/react-collapsible` - Collapsible form sections
- `@radix-ui/react-checkbox` - Form checkboxes  
- `@radix-ui/react-select` - Dropdown selections
- `@radix-ui/react-dialog` - Modal dialogs
- `lucide-react` - Icons for support operations

Run `npm install` to ensure all dependencies are installed.

## Test Prompts

Try these example prompts to test the Support Assistant functionality:

### Bug Status
- "What’s the status of ticket BUG-123?"
- "Who is assigned to Bug-123 and what is the description?"
- "What is the priority for Bug-123?"

### Summary for tickets 
- "Summarize open critical tickets for Brand team."
- "Summarize open tickets for Brand team which have a priority of High."
- "Summarize tickets for Brand team with a priority of Planning"

### Bug Stats
- "What bugs were fixed in the last 7 days?"
- "What bugs are marked as critical in last 5 days?"


