'use client'

import { useState, useEffect } from 'react'
import { nanoid } from 'nanoid'
import { Eraser, Send, User } from 'lucide-react'
import { Button } from "@/components/ui/button"
import { Textarea } from "@/components/ui/textarea"
import { Card, CardContent, CardHeader } from "@/components/ui/card"
import { MessageBubble } from '@/components/message-bubble'
import { ActionButtons } from '@/components/action-buttons'
import { ThemeToggle } from '@/components/theme-switcher'
import { Switch } from "@/components/ui/switch"
import { Label } from "@/components/ui/label"
import { EndpointWarningDialog } from '@/components/endpoint-warning-dialog'
import type { Message, ChatState } from '@/types/chat'
import type { ChatApiRequest } from '@/types/api'
import { mockChatResponses, mockActionResponses } from '@/lib/mockData'
import { config } from '@/lib/config'

export default function ChatInterface() {
  const [chatState, setChatState] = useState<ChatState>({
    messages: [],
    isLoading: false
  })
  const [input, setInput] = useState('')
  const [mockMode, setMockMode] = useState(!config.apiConfigured)
  const [sessionId, setSessionId] = useState('')
  const [showEndpointWarning, setShowEndpointWarning] = useState(false)

  // Initialize session ID on component mount
  useEffect(() => {
    setSessionId(nanoid())
  }, [])

  const handleSend = async () => {
    if (!input.trim()) return

    const userMessage: Message = {
      id: nanoid(),
      content: input,
      role: 'user'
    }

    setChatState(prev => ({
      ...prev,
      messages: [...prev.messages, userMessage],
      isLoading: true
    }))
    setInput('')

    if (mockMode || !config.apiConfigured) {
      if (!mockMode && !config.apiConfigured) {
        setShowEndpointWarning(true)
      }
      await new Promise(resolve => setTimeout(resolve, 1000))
      const mockResponse = mockChatResponses[input.toLowerCase()] || mockChatResponses.default
      setChatState(prev => ({
        isLoading: false,
        messages: [...prev.messages, ...mockResponse]
      }))
    } else {
      try {
        const payload = {
          sessionId,
          userId: config.testUser,
          chatName: "New Chat",
          user_prompt: input
        }

        const apiUrl = '/api/chat'
        console.log('Calling API:', apiUrl)
        console.log('With payload:', payload)

        const response = await fetch(apiUrl, {
          method: 'POST',
          headers: { 
            'Content-Type': 'application/json',
          },
          body: JSON.stringify(payload)
        })

        console.log('Response status:', response.status)
        
        if (!response.ok) {
          const errorText = await response.text()
          console.error('API Error:', {
            status: response.status,
            statusText: response.statusText,
            body: errorText
          })
          throw new Error(`API error: ${response.status} - ${errorText}`)
        }

        const data = await response.text()
        console.log('API Response:', data)
        
        // Convert the API response format to our Message format
        const apiMessage: Message = {
          id: nanoid(),
          role: 'assistant',
          content: data
        }
        
        setChatState(prev => ({
          isLoading: false,
          messages: [...prev.messages, apiMessage]
        }))
      } catch (error) {
        console.error('Error details:', error)
        setShowEndpointWarning(true)
        // Fallback to mock response on error
        const mockResponse = mockChatResponses[input.toLowerCase()] || mockChatResponses.default
        setChatState(prev => ({
          isLoading: false,
          messages: [...prev.messages, ...mockResponse]
        }))
      }
    }
  }

  // Update the handleAction function to use pattern matching for mock responses
  const handleAction = async (prompt: string) => {
    const userMessage: Message = {
      id: nanoid(),
      content: prompt,
      role: 'user'
    }

    setChatState(prev => ({
      ...prev,
      messages: [...prev.messages, userMessage],
      isLoading: true
    }))

    if (mockMode || !config.apiConfigured) {
      if (!mockMode && !config.apiConfigured) {
        setShowEndpointWarning(true)
      }
      await new Promise(resolve => setTimeout(resolve, 1000))
      
      // New pattern matching logic for mock responses
      let mockResponse = mockActionResponses.default || []
      
      // Check for ADO bug status pattern
      if (prompt.match(/^What is the status of bug/i)) {
        mockResponse = [
          {
            id: nanoid(),
            role: 'assistant',
            content: 'I\'ll check on that bug for you. Please wait while I retrieve the information...'
          },
          {
            id: nanoid(),
            role: 'assistant',
            content: `Bug ${prompt.replace('What is the status of bug ', '')} is currently in "Active" status. It was reported on August 15, 2025, and is assigned to the development team. The priority is set to "High" and it\'s scheduled to be fixed in the next sprint.`
          }
        ]
      }
      // Check for ServiceNow ticket pattern
      else if (prompt.match(/^What is the status of ServiceNow ticket/i)) {
        mockResponse = [
          {
            id: nanoid(),
            role: 'assistant',
            content: 'I\'ll look up that ServiceNow ticket for you. Please wait a moment...'
          },
          {
            id: nanoid(),
            role: 'assistant',
            content: `ServiceNow ticket ${prompt.replace('What is the status of ServiceNow ticket ', '')} is currently "In Progress". It was created on August 16, 2025, and has been assigned to the support team. The expected resolution date is August 20, 2025.`
          }
        ]
      }
      // Check for team summary pattern
      else if (prompt.match(/^Summarize open tickets for/i)) {
        const teamName = prompt.replace('Summarize open tickets for ', '').replace(' team', '')
        mockResponse = [
          {
            id: nanoid(),
            role: 'assistant',
            content: `I'll gather the open tickets for the ${teamName} team. This will just take a moment...`
          },
          {
            id: nanoid(),
            role: 'assistant',
            content: `Here's a summary of open tickets for the ${teamName} team:\n\n- 3 Critical bugs\n- 5 High priority issues\n- 8 Medium priority tasks\n- 3 Low priority enhancements\n\nWould you like details on any specific category?`
          }
        ]
      }
      // Check for bugs fixed in DevOps pattern
      else if (prompt.match(/^What bugs were fixed in Azure DevOps/i)) {
        const days = prompt.match(/(\d+) days/)?.[1] || '3'
        mockResponse = [
          {
            id: nanoid(),
            role: 'assistant',
            content: 'I\'ll find the recently fixed bugs in Azure DevOps. Please wait while I compile that information...'
          },
          {
            id: nanoid(),
            role: 'assistant',
            content: `Here are the bugs fixed in Azure DevOps in the last ${days} days:\n\n- BUG-5432: Login issue with 2FA\n- BUG-5436: Dashboard data not refreshing\n- BUG-5440: Error when submitting large forms`
          }
        ]
      }
      // Check for bugs fixed in ServiceNow pattern
      else if (prompt.match(/^What bugs were fixed in ServiceNow/i)) {
        const days = prompt.match(/(\d+) days/)?.[1] || '7'
        mockResponse = [
          {
            id: nanoid(),
            role: 'assistant',
            content: 'I\'ll find the recently fixed bugs in ServiceNow. Please wait while I compile that information...'
          },
          {
            id: nanoid(),
            role: 'assistant',
            content: `Here are the bugs fixed in ServiceNow in the last ${days} days:\n\n- INC0010234: Email notification system failure\n- INC0010242: Database connection timeout\n- INC0010256: User profile data corruption\n- INC0010267: Report generation error`
          }
        ]
      }
      // Default case - use exact match if available, otherwise use default
      else {
        mockResponse = mockActionResponses[prompt] || mockActionResponses.default || []
      }
      
      setChatState(prev => ({
        isLoading: false,
        messages: [...prev.messages, ...mockResponse]
      }))
    } else {
      try {
        const payload = {
          sessionId,
          userId: config.testUser,
          chatName: "New Chat",
          user_prompt: prompt
        }

        const apiUrl = '/api/chat'
        console.log('Calling API:', apiUrl)
        console.log('With payload:', payload)

        const response = await fetch(apiUrl, {
          method: 'POST',
          headers: { 
            'Content-Type': 'application/json',
          },
          body: JSON.stringify(payload)
        })

        console.log('Response status:', response.status)
        
        if (!response.ok) {
          const errorText = await response.text()
          console.error('API Error:', {
            status: response.status,
            statusText: response.statusText,
            body: errorText
          })
          throw new Error(`API error: ${response.status} - ${errorText}`)
        }

        const data = await response.text()
        console.log('API Response:', data)
        
        // Convert the API response format to our Message format
        const apiMessage: Message = {
          id: nanoid(),
          role: 'assistant',
          content: data
        }
        
        setChatState(prev => ({
          isLoading: false,
          messages: [...prev.messages, apiMessage]
        }))
      } catch (error) {
        console.error('Error details:', error)
        setShowEndpointWarning(true)
        // Fallback to mock response on error
        const mockResponse = mockActionResponses.default || []
        setChatState(prev => ({
          isLoading: false,
          messages: [...prev.messages, ...mockResponse]
        }))
      }
    }
  }

  const handleClear = () => {
    setChatState({ messages: [], isLoading: false })
    setSessionId(nanoid())
  }

  return (
    <>
      <div className="flex h-screen w-full overflow-hidden">
        <div className="container mx-auto max-w-4xl p-4 flex flex-col h-full">
          <Card className="flex-1 flex flex-col overflow-hidden">
            <CardHeader className="flex flex-col space-y-3 pb-4">
              <div className="flex justify-between items-center">
                <h1 className="text-2xl font-bold tracking-tight">Support Assistant</h1>
                <div className="flex items-center gap-3">
                  <ThemeToggle />
                  <div className="h-4 w-px bg-border" />
                  <div className="flex items-center text-sm">
                    <User className="h-4 w-4 mr-1.5 text-muted-foreground" />
                    <span className="text-muted-foreground">{config.testUser}</span>
                  </div>
                </div>
              </div>
              <div className="flex items-center space-x-2">
                <Switch
                  id="mock-mode"
                  checked={mockMode}
                  onCheckedChange={setMockMode}
                />
                <Label htmlFor="mock-mode">Mock Mode</Label>
              </div>
            </CardHeader>
            <CardContent className="flex-1 flex flex-col min-h-0">
              <div className="flex-1 overflow-y-auto space-y-4 mb-4 px-2 mr-2">
                {chatState.messages.map((message) => (
                  <MessageBubble
                    key={message.id}
                    content={message.content}
                    role={message.role}
                  />
                ))}
                {chatState.isLoading && (
                  <div className="text-sm text-muted-foreground animate-pulse">
                    Processing...
                  </div>
                )}
              </div>
              
              <div className="mt-auto">
                <ActionButtons onAction={handleAction} />
                
                <div className="relative">
                  <Textarea
                    value={input}
                    onChange={(e) => setInput(e.target.value)}
                    placeholder="Type your question here..."
                    className="pr-24 resize-none"
                    rows={3}
                    onKeyDown={(e) => {
                      if (e.key === 'Enter' && !e.shiftKey) {
                        e.preventDefault()
                        handleSend()
                      }
                    }}
                  />
                  <div className="absolute right-2 bottom-2 flex gap-2">
                    <Button
                      size="icon"
                      variant="ghost"
                      onClick={handleClear}
                      title="Clear chat"
                    >
                      <Eraser className="h-4 w-4" />
                    </Button>
                    <Button
                      size="icon"
                      onClick={handleSend}
                      disabled={!input.trim() || chatState.isLoading}
                    >
                      <Send className="h-4 w-4" />
                    </Button>
                  </div>
                </div>
              </div>
            </CardContent>
          </Card>
        </div>
      </div>
      <EndpointWarningDialog 
        open={showEndpointWarning} 
        onOpenChange={setShowEndpointWarning}
      />
    </>
  )
}

