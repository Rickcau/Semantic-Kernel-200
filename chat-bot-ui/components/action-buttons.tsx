import { useState } from 'react'
import { Button } from "@/components/ui/button"
import { ActionParametersDialog } from "@/components/action-parameters-dialog"
import { RecentActions } from "@/components/recent-actions"
import { cn } from "@/lib/utils"
import {
  PlayCircle,
  ListChecks,
  RefreshCw
} from "lucide-react"
import {
  Tooltip,
  TooltipContent,
  TooltipProvider,
  TooltipTrigger,
} from "@/components/ui/tooltip"
import { Action, ActionData } from "@/types/actions"

interface ActionButtonsProps {
  onAction: (prompt: string) => void
}

export function ActionButtons({ onAction }: ActionButtonsProps) {
  const [selectedAction, setSelectedAction] = useState<Action | null>(null)
  const [dialogOpen, setDialogOpen] = useState(false)
  const [recentActionsKey, setRecentActionsKey] = useState(0)

  const saveToRecents = (action: Action, data?: ActionData) => {
    const recentActions = JSON.parse(localStorage.getItem('recentActions') || '[]')
    const newAction = {
      id: action.id,
      label: action.label,
      timestamp: Date.now(),
      className: action.className,
      promptTemplate: data 
        ? action.promptTemplate
            // Check Status of ADO Bug parameters
            .replace('{ticketId}', data.ticketId || '')
            .replace('{assignedToText}', data.assignedTo ? ` assigned to ${data.assignedTo}` : '')
            
            // Check Status of ServiceNow Bug parameters
            .replace('{ticketNumber}', data.ticketNumber || '')
            
            // Summary Tickets by Team parameters
            .replace('{teamName}', data.teamName || '')
            
            // Bugs Fixed for last <x> Days parameters
            .replace('{platform}', data.platform === 'ado' ? 'Azure DevOps' : 'ServiceNow')
            .replace('{days}', data.days || '')
        : action.promptTemplate,
      ...(data && { 
        // Check Status of ADO Bug parameters
        ticketId: data.ticketId,
        assignedTo: data.assignedTo,
        
        // Check Status of ServiceNow Bug parameters
        ticketNumber: data.ticketNumber,
        
        // Summary Tickets by Team parameters
        teamName: data.teamName,
        
        // Bugs Fixed for last <x> Days parameters
        platform: data.platform,
        days: data.days,
      })
    }

    // Add to start, remove duplicates, keep only last 10
    const updatedActions = [
      newAction,
      ...recentActions.filter((a: typeof newAction) => 
        a.id !== action.id || 
        (data?.ticketId && a.ticketId !== data.ticketId) ||
        (data?.ticketNumber && a.ticketNumber !== data.ticketNumber) ||
        (data?.teamName && a.teamName !== data.teamName) ||
        (data?.platform && a.platform !== data.platform) ||
        (data?.days && a.days !== data.days)
      )
    ].slice(0, 10)

    localStorage.setItem('recentActions', JSON.stringify(updatedActions))
    setRecentActionsKey(prev => prev + 1) // Force RecentActions to re-render
  }

  const actions: Action[] = [
    { 
      id: 'create-label',
      label: "Check Status of ADO Bug", 
      value: "create-label", 
      className: "bg-green-500 hover:bg-green-600 dark:bg-green-600 dark:hover:bg-green-700 text-white",
      requiresParameters: true,
      icon: PlayCircle,
      tooltip: "Check the status of a bug in Azure DevOps",
      parameters: [
        {
          name: 'ticketId',
          label: 'Ticket ID',
          placeholder: 'Enter ticket ID',
          required: true
        },
        {
          name: 'assignedTo',
          label: 'Assigned To',
          placeholder: 'Enter assignee name (optional)',
          required: false
        }
      ],
      promptTemplate: 'What is the status of bug {ticketId}{assignedToText}'
    },
    { 
      id: 'servicenow-bug',
      label: "Check Status of ServiceNow Bug", 
      value: "servicenow-bug", 
      className: "bg-blue-500 hover:bg-blue-600 dark:bg-blue-600 dark:hover:bg-blue-700 text-white",
      requiresParameters: true,
      icon: ListChecks,
      tooltip: "Check the status of a bug in ServiceNow",
      parameters: [
        {
          name: 'ticketNumber',
          label: 'Ticket Number',
          placeholder: 'Enter ticket number',
          required: true
        },
        {
          name: 'assignedTo',
          label: 'Assigned To',
          placeholder: 'Enter assignee name (optional)',
          required: false
        }
      ],
      promptTemplate: 'What is the status of ServiceNow ticket {ticketNumber}{assignedToText}'
    },
    { 
      id: 'summary-by-team',
      label: "Summary Tickets by Team", 
      value: "summary-by-team", 
      className: "bg-orange-500 hover:bg-orange-600 dark:bg-orange-600 dark:hover:bg-orange-700 text-white",
      requiresParameters: true,
      icon: ListChecks,
      tooltip: "Get a summary of tickets for a specific team",
      parameters: [
        {
          name: 'teamName',
          label: 'Team Name',
          placeholder: 'Enter team name',
          required: true
        }
      ],
      promptTemplate: 'Summarize open tickets for {teamName} team'
    },
    { 
      id: 'bugs-fixed-days',
      label: "Bugs Fixed for last <x> Days", 
      value: "bugs-fixed-days", 
      className: "bg-purple-500 hover:bg-purple-600 dark:bg-purple-600 dark:hover:bg-purple-700 text-white",
      requiresParameters: true,
      icon: RefreshCw,
      tooltip: "View bugs fixed in the last few days",
      parameters: [
        {
          name: 'platform',
          label: 'Platform',
          placeholder: 'Select platform',
          required: true,
          type: 'select',
          options: [
            { value: 'ado', label: 'Azure DevOps' },
            { value: 'servicenow', label: 'ServiceNow' }
          ]
        },
        {
          name: 'days',
          label: 'Time Period',
          placeholder: 'Select number of days',
          required: true,
          type: 'select',
          options: [
            { value: '3', label: 'Last 3 days' },
            { value: '5', label: 'Last 5 days' },
            { value: '7', label: 'Last 7 days' }
          ]
        }
      ],
      promptTemplate: 'What bugs were fixed in {platform} in the last {days} days?'
    }
  ]

  const handleActionClick = (action: Action) => {
    if (action.requiresParameters) {
      setSelectedAction(action)
      setDialogOpen(true)
    } else {
      onAction(action.promptTemplate)
      saveToRecents(action)
    }
  }

  const handleParameterSubmit = (action: Action, data: ActionData) => {
    let prompt = action.promptTemplate
    
    // Check Status of ADO Bug parameters
    if (data.ticketId) {
      prompt = prompt.replace('{ticketId}', data.ticketId)
    }
    if (data.assignedTo) {
      prompt = prompt.replace('{assignedToText}', ` assigned to ${data.assignedTo}`)
    } else {
      prompt = prompt.replace('{assignedToText}', '')
    }
    
    // Check Status of ServiceNow Bug parameters
    if (data.ticketNumber) {
      prompt = prompt.replace('{ticketNumber}', data.ticketNumber)
    }
    
    // Summary Tickets by Team parameters
    if (data.teamName) {
      prompt = prompt.replace('{teamName}', data.teamName)
    }
    
    // Bugs Fixed for last <x> Days parameters
    if (data.platform) {
      prompt = prompt.replace('{platform}', data.platform === 'ado' ? 'Azure DevOps' : 'ServiceNow')
    }
    if (data.days) {
      prompt = prompt.replace('{days}', data.days)
    }
    
    onAction(prompt)
    saveToRecents(action, data)
  }

  return (
    <>
      <div className="flex flex-col">
        <div className="flex flex-wrap gap-1.5 justify-center py-3 border-t">
          <TooltipProvider>
            {actions.map((action) => {
              const Icon = action.icon
              return (
                <Tooltip key={action.id}>
                  <TooltipTrigger asChild>
                    <Button
                      onClick={() => handleActionClick(action)}
                      className={cn(
                        "h-7 px-2.5 text-xs font-medium gap-1.5",
                        action.className
                      )}
                    >
                      <Icon size={14} />
                      {action.label}
                    </Button>
                  </TooltipTrigger>
                  <TooltipContent>
                    <p>{action.tooltip}</p>
                  </TooltipContent>
                </Tooltip>
              )
            })}
          </TooltipProvider>
        </div>

        <RecentActions 
          key={recentActionsKey}
          onActionClick={onAction}
          onClear={() => setRecentActionsKey(prev => prev + 1)}
        />
      </div>

      {selectedAction && (
        <ActionParametersDialog
          action={selectedAction}
          open={dialogOpen}
          onOpenChange={setDialogOpen}
          onSubmit={handleParameterSubmit}
        />
      )}
    </>
  )
}

