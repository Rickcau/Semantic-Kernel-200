using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using static System.Collections.Specialized.BitVector32;
using static System.Net.Mime.MediaTypeNames;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace ServiceNow.Prompts
{
    public static class ServiceNowDevOpsPrompts
    {
        /// <summary>
        /// Gets the ServiceNowDevOps prompt with the provided JSON response
        /// </summary>
        /// <param name="jsonResponse">The JSON response from ServiceNow to analyze</param>
        /// <returns>A formatted prompt for the LLM</returns>
        public static string GetServiceNowDevOpsPrompt(string jsonResponse) =>
        $$$"""
        ###
        You are responsible for analyzing the JSON data found in the [JSON Response from ServiceNow] section and responding with the results JSON structure outlined in the [JSON Response].

        Perform each of the following steps:
        1. Analyze the JSON data found in the [JSON Response from ServiceNow] for comments related to Bugs that are associated with this ServiceNow incident that are found in DevOps.
        2. If a DevOps work item is found that is associated with this ServiceNow Incident set the 'item_found' to true and if not found set it to false.
        3. Set the 'work_item' to the actual bug number of the item found in DevOps.
        4. Set the 'comments' to the actual comment in-which the mention of the DevOps item was found.
        5. The 'explanation' should be used to explain what you did and how you found the DevOps work item or why nothing was found

        [JSON Response]
        {
            'item_found': true,
            'work_item': 'DevOps Workitem found in ServiceNow Details',
            'comments' : 'This is the actual comment in-which we found the DevOps Workitem',
            'explanation' : 'Explain what you did and how your found the DevOps Workitem or why nothing was not found'

        }
        [JSON end]

        [JSON Response from ServiceNow]
        {{{jsonResponse}}}
        """;
       public static string GetJsonSchema() =>
       """
        {
            "$schema": "http://json-schema.org/draft-07/schema#",
            "type": "object",
            "properties": {
                "item_found": {
                    "type": "boolean",
                    "description": "Indicates whether a DevOps work item was found in the ServiceNow incident comments"
                },
                "work_item": {
                    "type": "string",
                    "description": "The ID or number of the DevOps work item found in the comments"
                },
                "comments": {
                    "type": "string",
                    "description": "The comment text where the DevOps work item was found"
                },
                "explanation": {
                    "type": "string",
                    "description": "Explanation of how the work item was found or why nothing was found"
                }
            },
            "required": ["item_found", "work_item", "comments", "explanation"]
        }
        """;
    }
}

