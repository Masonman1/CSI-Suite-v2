namespace SlopStatic;

internal sealed class Hit
{
    internal Hit(string section, string path, string member, string note)
    {
        Section = section;
        Path = path;
        Member = member;
        Note = note;
    }

    internal string Section { get; }

    internal string Path { get; }

    internal string Member { get; }

    internal string Note { get; }

    internal static int Compare(Hit left, Hit right)
    {
        var section = string.CompareOrdinal(left.Section, right.Section);
        if (section != 0)
        {
            return section;
        }

        var path = string.CompareOrdinal(left.Path, right.Path);
        if (path != 0)
        {
            return path;
        }

        var member = string.CompareOrdinal(left.Member, right.Member);
        if (member != 0)
        {
            return member;
        }

        return string.CompareOrdinal(left.Note, right.Note);
    }
}
