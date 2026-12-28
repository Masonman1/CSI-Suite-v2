Success: Make mode buttons update from the focused pane’s actual view mode when a pane is activated.
Files: src/Apps/Playground.App.Tests/ModeButtonHostTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- ModeButtonHighlight still paints from DocumentPaneLayout focus: IsContinuous, IsFitted, and split orientation.
- Opening a split still creates the new pane in single-page mode and moves focus to it.
- Activating a continuous pane lights ScrollingPagesButton; a single-page pane leaves it inactive.
