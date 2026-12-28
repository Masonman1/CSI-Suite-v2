# AGENTS.md

This file is the contract for the C# suite.  
Playground is the minimal host used to prove shared libraries and process.  
Domain rules are added only when a real app needs them.

The approved plan is the contract.  
Do not invent layout.  
Leave unstaged edits alone.

## Plan Mode and execution

Jim may prompt Build to execute a packet directly, or put Build into Plan Mode.  
In Plan Mode, Build scans the current tree and produces a complete plan that applies the architecture rules in this file and in ARCHITECTURE.md.  
The plan is reviewed and approved before execution.  
During execution, if a true lock would be violated, stop and write a report.  
The report’s first line is exactly:  
Failed: <one-sentence reason the plan could not be completed>  
The rest of the report contains only: the exact instruction it cannot satisfy, the file or type it needs that is not allowed, and the one-sentence reason that file is required.  
No suggested fix, no alternative design.

## Source of truth

AGENTS.md and ARCHITECTURE.md are the contract.  
Domain models and persistence details are added only when an app needs them.  
No global surface state. Each method receives the exact target it should read or write.

## Shared libraries

Shared behavior lives in Libs/Common.*.  
An app does not copy a helper that already exists in a library.  
If the helper does not exist, the plan creates it in the library and lists every caller.

## ThemeManager and UIPersistence

ThemeManager and UIPersistence are thin facades.  
Their internal storage and styling mechanism may change.  
Call sites use only the public methods.

## When finished

- For skeleton or designer-only plans, a successful build plus manual STATUS/HANDOFF update is enough.  
- For any plan that adds or changes observable behavior, run the relevant tests before considering it Done.  
- Stage all changes (`git add -A`) and run the deterministic architecture scanner on the diff against the starting base commit:  
  `git diff --unified=0 <base> -- . | dotnet run --project src/Tools/ArchScanner -- --diff -`  
  Fix any reported findings and re-run until it exits 0 with no findings before updating `.ai/STATUS.md` and `.ai/HANDOFF.md`, committing, and pushing.  
- Overwrite .ai/STATUS.md with exactly four lines:  
  Last completed: <one line>  
  Next allowed: <one line>  
  Files: <comma-separated list>  
  Deviation: none | <one sentence>  
- Fully overwrite .ai/HANDOFF.md with this short template (no append, no history):  
  Success: <exact Goal line from the plan>  
  Files: <comma-separated list>  
  Deviation: none | <one sentence>  
  Notes for next session:  
  - <0-3 short bullets of facts that prevent drift>  
- Stage every file that was created or modified, including .ai/STATUS.md and .ai/HANDOFF.md.  
- Commit with a message matching the Goal/Success line, and push to origin (when a remote exists).

## Clean code

- Replace, do not wrap. A fix changes the owning method or file. It does not add a second method that calls the old one, a legacy flag, or a shim.  
- No compatibility layer. No adapter, no fallback that keeps the previous behavior, no dual write, and no feature flag that leaves both implementations live.  
- Dead code leaves with the fix.  
- One owner, one place. Shared helpers live in their own files (normally under Libs/Common.*).  
- One concern per file. A second concern is a new file in that plan.  
- No copied helper. If an owner exists, the plan calls it and lists that file. If none exists, the plan creates it in the appropriate library and lists every caller.  
- One named apply point. A view effect names the single place that applies it.
- Focus and session events must not rebuild navigation chrome or property bars when the focused document, tool, and selection are unchanged.