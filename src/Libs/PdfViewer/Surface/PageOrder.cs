namespace PdfViewer;

internal sealed class PageOrder
{
    private int[] _identities = [];

    public int Count => _identities.Length;

    public void Reset(int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        _identities = new int[count];
        for (var index = 0; index < count; index++)
        {
            _identities[index] = index + 1;
        }
    }

    public void Clear()
    {
        _identities = [];
    }

    public int IdentityAt(int index)
    {
        if (index < 0 || index >= _identities.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return _identities[index];
    }

    public int IndexOf(int identity)
    {
        for (var index = 0; index < _identities.Length; index++)
        {
            if (_identities[index] == identity)
            {
                return index;
            }
        }

        return -1;
    }

    public bool TryStep(int identity, int delta, out int next)
    {
        next = 0;
        var index = IndexOf(identity);
        if (index < 0)
        {
            return false;
        }

        var target = index + delta;
        if (target < 0 || target >= _identities.Length)
        {
            return false;
        }

        next = _identities[target];
        return true;
    }

    public bool Move(int sourceIndex, int insertionIndex)
    {
        var count = _identities.Length;
        if (count <= 1)
        {
            return false;
        }

        if (sourceIndex < 0 || sourceIndex >= count)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceIndex));
        }

        if (insertionIndex < 0 || insertionIndex > count)
        {
            throw new ArgumentOutOfRangeException(nameof(insertionIndex));
        }

        if (insertionIndex == sourceIndex || insertionIndex == sourceIndex + 1)
        {
            return false;
        }

        var identity = _identities[sourceIndex];
        if (insertionIndex > sourceIndex)
        {
            Array.Copy(_identities, sourceIndex + 1, _identities, sourceIndex, insertionIndex - sourceIndex - 1);
            _identities[insertionIndex - 1] = identity;
            return true;
        }

        Array.Copy(_identities, insertionIndex, _identities, insertionIndex + 1, sourceIndex - insertionIndex);
        _identities[insertionIndex] = identity;
        return true;
    }

    public void Insert(int insertionIndex, int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        if (insertionIndex < 0 || insertionIndex > _identities.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(insertionIndex));
        }

        var grown = new int[_identities.Length + count];
        Array.Copy(_identities, 0, grown, 0, insertionIndex);
        var next = _identities.Length;
        for (var offset = 0; offset < count; offset++)
        {
            grown[insertionIndex + offset] = next + offset + 1;
        }

        Array.Copy(_identities, insertionIndex, grown, insertionIndex + count, _identities.Length - insertionIndex);
        _identities = grown;
    }
}
