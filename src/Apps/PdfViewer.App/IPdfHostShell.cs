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

    void BeginLine();

    void BeginArrow();

    void BeginRectangle();

    void BeginHighlight();

    void BeginCallout();

    void BeginCloud();

    void BeginTypewriter();

    void BeginTextBox();

    void BeginApprovedStamp();

    void BeginDraftStamp();

    void BeginConfidentialStamp();

    void BeginFinalStamp();

    void BeginImageStamp();

    string? ChooseStampFile();

    void BeginPdfStamp(byte[] pdf);

    IReadOnlyList<string> Split();

    void Extract(string path);
}
