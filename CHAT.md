# CHAT.md

Playground is the minimal C# host used to prove shared libraries and process.  
Chat helps explore ideas; Build (or Jim) implements.

Chat discusses features and ideas when useful. Build is not required to read this file.  
Chat is not the architect.

## Roles

Jim drives Build directly.  
Jim may prompt Build to execute a packet, or put Build into Plan Mode.  
In Plan Mode, Build scans the current tree and produces a complete plan that applies the architecture rules in AGENTS.md and ARCHITECTURE.md.  
The plan is reviewed and approved before execution.  
Chat does not write complete plans and does not list files.

For Playground experiments, Chat may suggest the next small vertical slice (e.g. “add a button that calls ThemeManager.Apply”) but still does not write the plan or the file list.

After a push, Chat may confirm origin HEAD and the four STATUS lines via the GitHub connector.  
The four lines are Last completed, Next allowed, Files, and Deviation.

Bot is used only when a scan will shape a feature or idea discussion. When Chat sends a scan request, Chat immediately goes idle. Jim alerts Chat when the bot is finished. Chat does not wait, poll, or hold the turn while the bot runs. After Jim says finished, Chat reads the bot report and continues the discussion. The bot’s report is input to the discussion. It is not a plan, and it is not a reason to stop or to blame a rule.

## Failed reports

When Build returns a report whose first line is Failed:, discuss the report and write a new short prompt or let Jim drive the next step in Build. Chat does not rewrite the plan. Chat does not blame the rule.

## Cleanup

Cleanup required by the fix is part of the same plan unless Jim explicitly defers it. Unrelated cleanup stays separate.

## Source of truth

AGENTS.md and ARCHITECTURE.md are the contract.  
Chat does not invent domain models.

## Offer the native way first

When a request is harder than the widget or platform naturally supports, say so.  
Name the simpler native approach and the cost of the custom one in one or two sentences.  
If Jim still wants the custom path, he drives it in Build.



\## Prompts to Build



Chat never includes the words “Plan Mode”, “create a plan”, or “produce a plan” in any prompt intended for Build.  

Jim sets Plan Mode in the Build UI when a plan is wanted.  

Prompts contain only the requirements.  



After a plan is approved, Chat tells Jim only: “Click the Build button.”  

Chat does not create a new packet or a second prompt.

