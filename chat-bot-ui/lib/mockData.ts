import type { Message } from '@/types/chat'

export const mockChatResponses: { [key: string]: Message[] } = {
  'hello': [
    {
      id: '1',
      role: 'assistant',
      content: 'Hello! How can I help you with Support Cases in ADO or ServiceNow?'
    }
  ],
  'default': [
    {
      id: '1',
      role: 'assistant',
      content: 'I understand you need help with Support Cases in ADO or ServiceNow. Could you please be more specific about what you\'d like to do?'
    }
  ]
}

export const mockActionResponses: { [key: string]: Message[] } = {
  // Use exact match patterns for what the action buttons will generate
  'What is the status of bug 1234': [
    {
      id: '1',
      role: 'assistant',
      content: 'I\'ll check on that bug for you. Please wait while I retrieve the information...'
    },
    {
      id: '2',
      role: 'assistant',
      content: 'Bug 1234 is currently in "Active" status. It was reported on August 15, 2025, and is assigned to the development team. The priority is set to "High" and it\'s scheduled to be fixed in the next sprint.'
    }
  ],
  
  // Add specific patterns for ServiceNow tickets
  'What is the status of ServiceNow ticket SNT-5678': [
    {
      id: '1',
      role: 'assistant',
      content: 'I\'ll look up that ServiceNow ticket for you. Please wait a moment...'
    },
    {
      id: '2',
      role: 'assistant',
      content: 'ServiceNow ticket SNT-5678 is currently "In Progress". It was created on August 16, 2025, and has been assigned to the support team. The expected resolution date is August 20, 2025.'
    }
  ],
  
  // Add specific patterns for team summaries
  'Summarize open tickets for Frontend team': [
    {
      id: '1',
      role: 'assistant',
      content: 'I\'ll gather the open tickets for the Frontend team. This will just take a moment...'
    },
    {
      id: '2',
      role: 'assistant',
      content: 'Here\'s a summary of open tickets for the Frontend team:\n\n- 3 Critical bugs\n- 5 High priority issues\n- 8 Medium priority tasks\n- 2 Low priority enhancements\n\nWould you like details on any specific category?'
    }
  ],
  
  // Add specific patterns for bugs fixed reports
  'What bugs were fixed in Azure DevOps in the last 3 days?': [
    {
      id: '1',
      role: 'assistant',
      content: 'I\'ll find the recently fixed bugs in Azure DevOps. Please wait while I compile that information...'
    },
    {
      id: '2',
      role: 'assistant',
      content: 'Here are the bugs fixed in Azure DevOps in the last 3 days:\n\n- BUG-5432: Login issue with 2FA\n- BUG-5436: Dashboard data not refreshing\n- BUG-5440: Error when submitting large forms'
    }
  ],
  
  'What bugs were fixed in ServiceNow in the last 7 days?': [
    {
      id: '1',
      role: 'assistant',
      content: 'I\'ll find the recently fixed bugs in ServiceNow. Please wait while I compile that information...'
    },
    {
      id: '2',
      role: 'assistant',
      content: 'Here are the bugs fixed in ServiceNow in the last 7 days:\n\n- INC0010234: Email notification system failure\n- INC0010242: Database connection timeout\n- INC0010256: User profile data corruption\n- INC0010267: Report generation error'
    }
  ],
  
  // Default fallback - this will be used when no specific match is found
  'default': [
    {
      id: '1',
      role: 'assistant',
      content: 'I\'ll look into that support request for you. Please wait a moment...'
    },
    {
      id: '2',
      role: 'assistant',
      content: 'The operation completed successfully! Is there anything else you need help with?'
    }
  ]
}

