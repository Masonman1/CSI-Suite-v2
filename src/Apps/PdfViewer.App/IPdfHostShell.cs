namespace PdfViewer.App;

public interface IPdfHostShell
{
    string? ChooseOpenPath();

    string? ChooseSavePath(string? currentPath);

    string? ChooseExtractPath(string? currentPath);

    void Load(string path);

    byte[] DocumentBytes();

    void BeginCrop();

    void AddBookmark();

    Task BeginLine();

    Task BeginArrow();

    Task BeginRectangle();

    Task BeginHighlight();

    Task BeginCallout();

    Task BeginCloud();

    Task BeginTypewriter();

    Task BeginTextBox();

    Task BeginApprovedStamp();

    Task BeginDraftStamp();

    Task BeginConfidentialStamp();

    Task BeginFinalStamp();

    Task BeginImageStamp();

    string? ChooseStampFile();

    Task BeginPdfStamp(byte[] pdf);

    IReadOnlyList<string> Split();

    void Extract(string path);
}
