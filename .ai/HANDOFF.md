Success: Tighten exception-handling rule and CatchBoundaryRule
Files: .ai/HANDOFF.md, .ai/STATUS.md, ARCHITECTURE.md, src/Tools/ArchScanner/CatchBoundaryRule.cs, src/Tools/ArchScanner.Tests/OtherRuleTests.cs
Deviation: none
Notes for next session:
- Empty catches under src/Libs are empty-catch, including at a host boundary.
- catch (Exception), a qualified Exception, or a bare catch with no throw statement is broad-catch. PersistenceFault in the type or filter stays allowed.
- catch-boundary is unchanged. Reports_a_library_catch_outside_the_boundary expects both catch-boundary and broad-catch.
