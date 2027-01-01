namespace PdfViewer;

internal readonly record struct NavigationMenuCommand(string Header, Func<bool> CanRun, Action Run);
